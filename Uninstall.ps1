[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateRange(1,65535)][int]$Port = 8765,
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'PhoneBoxNowPlaying')
)

$ErrorActionPreference = 'Stop'
$InstallDir = [IO.Path]::GetFullPath($InstallDir)
$exe = Join-Path $InstallDir 'PhoneBoxNowPlaying.exe'
$base = "http://127.0.0.1:$Port/api"
$pageId = 'pbnp-now-playing'
$shortcutIds = @('pbnp-prev','pbnp-playpause','pbnp-next','pbnp-seek','pbnp-editor')

# Read the current configuration rather than restoring an old whole-file backup.
# Settings and unrelated changes made since installation must be retained.
try {
    $agent = Invoke-RestMethod "$base/info" -TimeoutSec 8
    $response = Invoke-WebRequest "$base/settings" -UseBasicParsing -TimeoutSec 8
} catch {
    throw "Start the PhoneBox agent on port $Port before uninstalling. $($_.Exception.Message)"
}
if ($agent.os -ne 'windows') {
    throw "This uninstaller requires the Windows PhoneBox agent. Detected $($agent.os) $($agent.version)."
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

function Test-OwnWidget($widget) {
    if ($widget.type -ne 'html') { return $false }
    $markup = [string]$widget.options.html
    return ($markup.Contains('<!-- phonebox-now-playing:widget -->') -or
        ($widget.id -eq 'pbnp-player' -and $markup.Contains("phonebox.run('pbnp-editor')")))
}

$removedWidgets = 0
$removedPages = 0
$keptPages = @()
foreach ($page in @($config.pages)) {
    $widgets = @($page.widgets | Where-Object { !(Test-OwnWidget $_) })
    $removedWidgets += @($page.widgets).Count - $widgets.Count
    if ($page.id -eq $pageId -and @($page.widgets | Where-Object {Test-OwnWidget $_}).Count -gt 0 -and $widgets.Count -eq 0) {
        $removedPages++
        continue
    }
    $page.widgets = $widgets
    $keptPages += $page
}
$ownedKeys = @($config.shortcuts | Where-Object {
    $_.id -in $shortcutIds -and [string]::Equals([string]$_.cmd, $exe, [StringComparison]::OrdinalIgnoreCase)
})
$config.shortcuts = @($config.shortcuts | Where-Object { $_ -notin $ownedKeys })
$config.pages = $keptPages
$editors = @(Get-CimInstance Win32_Process -Filter "name='PhoneBoxNowPlaying.exe'" |
    Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -notmatch '\s--watch(?:\s|$)' })
if ($editors.Count) { throw 'Save or close the Stremio editor before uninstalling.' }

if (!$PSCmdlet.ShouldProcess("PhoneBox agent on port $Port and $InstallDir",
    "Remove $removedWidgets Now Playing widget(s), $removedPages dedicated page(s), $($ownedKeys.Count) shortcut(s) and the local helper")) {
    return
}

# Make the configuration change first. If it conflicts with newer settings,
# the request fails and the user can rerun safely before any files are removed.
if ($removedWidgets -gt 0 -or $ownedKeys.Count -gt 0) {
    $body = [Text.Encoding]::UTF8.GetBytes(($config | ConvertTo-Json -Depth 80 -Compress))
    Invoke-WebRequest "$base/settings" -Method Put -UseBasicParsing -Body $body `
        -Headers @{ 'X-Config-Version' = $version } -ContentType 'application/json; charset=utf-8' -TimeoutSec 12 | Out-Null
}

$watchers = @(Get-CimInstance Win32_Process -Filter "name='PhoneBoxNowPlaying.exe'" |
    Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -match '\s--watch(?:\s|$)' })
foreach ($watcher in $watchers) {
    $running = Get-Process -Id $watcher.ProcessId -ErrorAction Stop
    Stop-Process -InputObject $running
    if (!$running.WaitForExit(6000)) { throw 'The artwork relay did not stop.' }
}

$shell = New-Object -ComObject WScript.Shell
$ownedLinkRemoved = $false
foreach ($path in @(
    (Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'PhoneBox Now Playing - Stremio.lnk'),
    (Join-Path ([Environment]::GetFolderPath('Startup')) 'PhoneBox Now Playing.lnk')
)) {
    if ((Test-Path -LiteralPath $path) -and $shell.CreateShortcut($path).TargetPath -eq $exe) {
        Remove-Item -LiteralPath $path
        $ownedLinkRemoved = $true
    }
}

# Only the two installed files belong to this package. The shared movie
# title, original image and crop are in a different folder and are retained.
if ($ownedKeys.Count -gt 0 -or $watchers.Count -gt 0 -or $ownedLinkRemoved) {
    foreach ($path in @($exe, (Join-Path $InstallDir 'agent-port.txt'))) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path }
    }
}
Write-Host 'Now Playing removed. Saved Stremio details and unrelated PhoneBox settings are preserved.'
