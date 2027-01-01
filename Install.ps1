[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateRange(1,65535)][int]$Port = 8765,
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'PhoneBoxNowPlaying'),
    [switch]$Transparent,
    [switch]$FastSwipe,
    [switch]$NoStartup,
    [switch]$NoLaunch,
    [switch]$NoDesktopShortcut
)

$ErrorActionPreference = 'Stop'
$base = "http://127.0.0.1:$Port/api"
$pageId = 'pbnp-now-playing'
$InstallDir = [IO.Path]::GetFullPath($InstallDir)
$exe = Join-Path $InstallDir 'PhoneBoxNowPlaying.exe'

try {
    $agent = Invoke-RestMethod "$base/info" -TimeoutSec 8
    $response = Invoke-WebRequest "$base/settings" -UseBasicParsing -TimeoutSec 8
} catch {
    throw "Start the PhoneBox Windows agent and confirm its local port ($Port). $($_.Exception.Message)"
}
if ($agent.os -ne 'windows') {
    throw "This release requires the Windows PhoneBox agent. Detected $($agent.os) $($agent.version)."
}
if ($agent.version -ne '0.13.11') {
    Write-Warning "PhoneBox $($agent.version) has not been tested with this release. Continuing if its settings API is compatible."
}
$config = $response.Content | ConvertFrom-Json
$version = [string](@($response.Headers['X-Config-Version'])[0])
if (!$version) { throw 'PhoneBox did not provide its configuration version.' }
if ($config.pages -isnot [array] -or $config.shortcuts -isnot [array] -or
    @($config.pages | Where-Object { !$_.id -or $_.widgets -isnot [array] }).Count) {
    throw 'The PhoneBox settings API returned an incompatible page or shortcut structure.'
}

# The five IDs form the widget-to-PC interface. Install them under their own
# namespace and refuse collisions with shortcuts owned by another tool.
$defs = @(
    @{ id = 'pbnp-prev';      label = 'Previous'; args = 'prev';      icon = '🎵' },
    @{ id = 'pbnp-playpause'; label = 'Play/pause'; args = 'playpause'; icon = '🎵' },
    @{ id = 'pbnp-next';      label = 'Next'; args = 'next'; icon = '🎵' },
    @{ id = 'pbnp-seek';      label = 'Seek'; args = 'seek {value}'; icon = '🎵'; value = @{ min=0; max=86400000; step=1 } },
    @{ id = 'pbnp-editor';    label = 'Stremio title and cover'; icon = '🎬' }
)
foreach ($def in $defs) {
    $existing = @($config.shortcuts | Where-Object id -eq $def.id)
    if ($existing.Count -gt 1 -or ($existing.Count -eq 1 -and $existing[0].cmd -ne $exe)) {
        throw "Shortcut ID $($def.id) already belongs to another installation."
    }
    $def.cmd = $exe
    $def.color = '#9556f7'
    $def.toggle = $false
    $def.subPageHold = $false
}

$html = '<!-- phonebox-now-playing:widget -->' + (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'widget\now-playing.html') -Raw -Encoding UTF8)
$options = @{ html = $html; swipe = $true; transparent = $false }
if ($Transparent) {
    $options.transparent = $true
    $options.html += '<style>body{background:rgba(6,9,15,.31)}#back,.shade{display:none!important}</style>'
}

$pages = @($config.pages)
$mine = @($pages | Where-Object id -eq $pageId)
if ($mine.Count -gt 1) { throw 'Duplicate Now Playing page IDs.' }
if ($mine.Count -eq 1) {
    $widget = @($mine[0].widgets | Where-Object id -eq 'pbnp-player')
    if ($widget.Count -ne 1 -or $widget[0].type -ne 'html') {
        throw "Page ID $pageId already belongs to a different layout."
    }
    $widget[0].options = $options
    $mine[0].enabled = $true
} else {
    $page = [pscustomobject]@{
        id=$pageId; title='Now Playing'; enabled=$true; icon='🎧'
        widgets=@([pscustomobject]@{
            id='pbnp-player'; type='html'; x=0; y=0; w=12; h=6; options=$options
        })
    }
    $pages += $page
}

if ($FastSwipe) {
    # Match the configured page order. Re-run the installer if that order changes.
    $enabled = @($pages | Where-Object { $_.enabled -ne $false -and !$_.subPage } | ForEach-Object { $_.id })
    $index = [Array]::IndexOf($enabled, $pageId)
    if ($index -lt 0) { throw 'The Now Playing page must be enabled.' }
    $prev = $enabled[($index + $enabled.Count - 1) % $enabled.Count] | ConvertTo-Json -Compress
    $next = $enabled[($index + 1) % $enabled.Count] | ConvertTo-Json -Compress
    $gesture = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'widget\fast-swipe.html') -Raw -Encoding UTF8
    $options.html += $gesture.Replace('PREV_ID', $prev).Replace('NEXT_ID', $next)
    $options.swipe = $false
}

$ids = @($defs | ForEach-Object { $_.id })
$config.shortcuts = @($config.shortcuts | Where-Object { $_.id -notin $ids }) + $defs
$config.pages = $pages

if (!$PSCmdlet.ShouldProcess("PhoneBox agent on port $Port and $InstallDir", 'Install Now Playing widget and helper')) {
    return
}
$legacy = @(Get-CimInstance Win32_Process -Filter "name='Stremio-PhoneBox.exe'" |
    Where-Object { $_.CommandLine -match '\s--watch(?:\s|$)' })
if ($legacy.Count -and (!$NoLaunch -or !$NoStartup)) {
    throw 'An older Stremio-PhoneBox artwork relay is running. Stop it before installing another relay.'
}
$shell = New-Object -ComObject WScript.Shell
$desktopPath = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'PhoneBox Now Playing - Stremio.lnk'
$startupPath = Join-Path ([Environment]::GetFolderPath('Startup')) 'PhoneBox Now Playing.lnk'
$links = @()
if (!$NoDesktopShortcut) { $links += @{ Path=$desktopPath; Arguments='' } }
if (!$NoStartup) { $links += @{ Path=$startupPath; Arguments='--watch' } }
foreach ($spec in $links) {
    if ((Test-Path -LiteralPath $spec.Path) -and $shell.CreateShortcut($spec.Path).TargetPath -ne $exe) {
        throw "Existing unrelated shortcut: $($spec.Path)"
    }
}
$built = Join-Path $PSScriptRoot 'PhoneBoxNowPlaying.exe'
if (!(Test-Path -LiteralPath $built -PathType Leaf)) {
    & (Join-Path $PSScriptRoot 'Build.ps1')
    $built = Join-Path $PSScriptRoot 'dist\PhoneBoxNowPlaying.exe'
}
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
$watchers = @(Get-CimInstance Win32_Process -Filter "name='PhoneBoxNowPlaying.exe'" |
    Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -match '\s--watch(?:\s|$)' })
$editors = @(Get-CimInstance Win32_Process -Filter "name='PhoneBoxNowPlaying.exe'" |
    Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -notmatch '\s--watch(?:\s|$)' })
if ($editors.Count) { throw 'Close the Stremio editor before updating the helper.' }
foreach ($watcher in $watchers) {
    $running = Get-Process -Id $watcher.ProcessId -ErrorAction Stop
    Stop-Process -InputObject $running
    if (!$running.WaitForExit(6000)) { throw 'The previous artwork relay did not stop.' }
}

try {
    Copy-Item -LiteralPath $built -Destination $exe -Force
    Set-Content -LiteralPath (Join-Path $InstallDir 'agent-port.txt') -Value $Port -Encoding Ascii
    $body = [Text.Encoding]::UTF8.GetBytes(($config | ConvertTo-Json -Depth 80 -Compress))
    Invoke-WebRequest "$base/settings" -Method Put -UseBasicParsing -Body $body `
        -Headers @{ 'X-Config-Version' = $version } -ContentType 'application/json; charset=utf-8' -TimeoutSec 12 | Out-Null
} finally {
    if (!$NoLaunch -and (Test-Path -LiteralPath $exe)) {
        Start-Process -FilePath $exe -ArgumentList '--watch' -WorkingDirectory $InstallDir -WindowStyle Hidden
    }
}

function Write-Shortcut([string]$path, [string]$arguments) {
    $link = $shell.CreateShortcut($path)
    if ((Test-Path -LiteralPath $path) -and $link.TargetPath -ne $exe) {
        throw "Existing unrelated shortcut: $path"
    }
    $link.TargetPath = $exe
    $link.Arguments = $arguments
    $link.WorkingDirectory = $InstallDir
    $link.Description = 'PhoneBox Now Playing'
    $link.Save()
}
foreach ($spec in $links) {
    Write-Shortcut $spec.Path $spec.Arguments
}
Write-Host 'Installed. Refresh PhoneBox and navigate to the Now Playing page.'
