$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testRoot = Join-Path $tempRoot ('pbnp-compat-' + [guid]::NewGuid().ToString('N'))
$package = Join-Path $testRoot 'package'
$installDir = Join-Path $testRoot 'installed'

$fixture = @{
    AgentVersion = '0.13.11'
    OS = 'windows'
    ConfigVersion = 42
    Writes = 0
    Config = @{
        pages = @(@{ id = 'other-page'; widgets = @(@{ id = 'other-widget'; type = 'clock' }) })
        shortcuts = @(@{ id = 'other-shortcut'; cmd = 'other.exe' })
        futureSetting = @{ enabled = $true }
    }
}

# Exercise the real installers against a simulated agent. No live agent,
# existing helper process or user profile is modified.
function Invoke-RestMethod($Uri, $TimeoutSec) {
    if ($Uri -notlike '*/api/info') { throw "Unexpected request: $Uri" }
    return @{ os = $fixture.OS; version = $fixture.AgentVersion }
}
function Invoke-WebRequest($Uri, $TimeoutSec, [switch]$UseBasicParsing, $Method, $Body, $Headers, $ContentType) {
    if ($Uri -notlike '*/api/settings') { throw "Unexpected request: $Uri" }
    if ($Method -eq 'Put') {
        if ($Headers['X-Config-Version'] -ne [string]$fixture.ConfigVersion) { throw 'Stale configuration version.' }
        $fixture.Config = [Text.Encoding]::UTF8.GetString($Body) | ConvertFrom-Json
        $fixture.ConfigVersion++
        $fixture.Writes++
    }
    return @{
        Content = $fixture.Config | ConvertTo-Json -Depth 80 -Compress
        Headers = @{ 'X-Config-Version' = [string]$fixture.ConfigVersion }
    }
}
function Get-CimInstance($ClassName, $Filter) { }

function Assert($condition, [string]$description) {
    if (!$condition) { throw "FAIL: $description" }
    Write-Host "PASS: $description"
}

try {
    New-Item -ItemType Directory -Path $package | Out-Null
    Copy-Item -LiteralPath (Join-Path $repo 'Install.ps1'), (Join-Path $repo 'Uninstall.ps1'),
        (Join-Path $repo 'dist\PhoneBoxNowPlaying.exe') -Destination $package
    Copy-Item -LiteralPath (Join-Path $repo 'widget') -Destination $package -Recurse
    $install = Join-Path $package 'Install.ps1'
    $uninstall = Join-Path $package 'Uninstall.ps1'
    $options = @{ InstallDir = $installDir; NoLaunch = $true; NoStartup = $true; NoDesktopShortcut = $true }

    $warnings = @(& $install @options 3>&1 | Where-Object { $_ -is [System.Management.Automation.WarningRecord] })
    Assert ($warnings.Count -eq 0) 'Tested agent installs without a compatibility warning'
    Assert ($fixture.Config.pages.Count -eq 2 -and $fixture.Config.shortcuts.Count -eq 6) 'Installs the dedicated page and five shortcuts'

    # Simulate PhoneBox auto-updating before the user removes the add-on.
    $fixture.AgentVersion = '0.14.0'
    $warnings = @(& $uninstall -InstallDir $installDir 3>&1 | Where-Object { $_ -is [System.Management.Automation.WarningRecord] })
    Assert ($warnings.Count -eq 1 -and $warnings[0].Message -match '0\.14\.0') 'Uninstall on a newer agent warns and proceeds'
    Assert ($fixture.Config.pages.Count -eq 1 -and $fixture.Config.pages[0].id -eq 'other-page' -and
        $fixture.Config.shortcuts.Count -eq 1 -and $fixture.Config.shortcuts[0].id -eq 'other-shortcut' -and
        $fixture.Config.futureSetting.enabled) 'Uninstall preserves unrelated data and unknown settings'
    Assert (!(Test-Path -LiteralPath (Join-Path $installDir 'PhoneBoxNowPlaying.exe'))) 'Uninstall removes the helper after an upgrade'

    $warnings = @(& $install @options 3>&1 | Where-Object { $_ -is [System.Management.Automation.WarningRecord] })
    Assert ($warnings.Count -eq 1 -and $warnings[0].Message -match '0\.14\.0') 'Newer agent installs with a warning'

    $validConfig = $fixture.Config
    $fixture.Config = @{ pages = @() }
    $before = $fixture.Writes
    foreach ($operation in @($install, $uninstall)) {
        $rejected = $false
        try {
            if ($operation -eq $install) { & $operation @options -WarningAction SilentlyContinue }
            else { & $operation -InstallDir $installDir -WarningAction SilentlyContinue }
        } catch {
            $rejected = $_.Exception.Message -match 'incompatible'
        }
        Assert ($rejected -and $fixture.Writes -eq $before) 'Incompatible settings are refused before writing'
    }
    $fixture.Config = $validConfig
    $fixture.OS = 'linux'
    $rejected = $false
    try { & $uninstall -InstallDir $installDir } catch { $rejected = $_.Exception.Message -match 'requires the Windows' }
    Assert ($rejected -and $fixture.Writes -eq $before) 'Non-Windows agent is refused'
} finally {
    # Only remove the unique test directory created under the system temp root.
    if (Test-Path -LiteralPath $testRoot) {
        $resolved = (Resolve-Path -LiteralPath $testRoot).Path
        if ([IO.Path]::GetDirectoryName($resolved).TrimEnd('\') -ne $tempRoot.TrimEnd('\') -or
            [IO.Path]::GetFileName($resolved) -notmatch '^pbnp-compat-[0-9a-f]{32}$') {
            throw "Unexpected test directory: $resolved"
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
