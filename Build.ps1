[CmdletBinding()]
param([switch]$Test)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework 4.x C# compiler was not found. Use Windows with .NET Framework installed.'
}

$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$source = @((Join-Path $PSScriptRoot 'src\Player.cs'), (Join-Path $PSScriptRoot 'src\Editor.cs'))
$options = @('/nologo', '/codepage:65001', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll')
$exe = Join-Path $dist 'PhoneBoxNowPlaying.exe'
& $compiler @options /target:winexe /main:Editor "/out:$exe" @source
if ($LASTEXITCODE -ne 0) { throw 'Could not build PhoneBox Now Playing.' }
Write-Host "Built $exe"

if ($Test) {
    $testData = Join-Path $dist 'test-data'
    New-Item -ItemType Directory -Force -Path $testData | Out-Null
    Push-Location $PSScriptRoot
    try {
        foreach ($testCase in @(
            @{ Type = 'TestCovers'; File = 'TestCovers.cs' },
            @{ Type = 'Test'; File = 'TestEditor.cs' },
            @{ Type = 'CropTest'; File = 'CropTest.cs' }
        )) {
            $testExe = Join-Path $dist ($testCase.Type + '.exe')
            $testSource = Join-Path 'tests' $testCase.File
            & $compiler @options /target:exe "/main:$($testCase.Type)" "/out:$testExe" @source $testSource
            if ($LASTEXITCODE -ne 0) { throw "Could not compile $($testCase.File)" }
            & $testExe
            if ($LASTEXITCODE -ne 0) { throw "$($testCase.File) failed." }
        }
        if (Get-Command node -ErrorAction SilentlyContinue) {
            & node (Join-Path 'tests' 'test-media.cjs')
            if ($LASTEXITCODE -ne 0) { throw 'Widget JavaScript tests failed.' }
        } else {
            Write-Warning 'Node.js is unavailable, skipping JavaScript tests.'
        }
        & (Join-Path $PSScriptRoot 'tests\TestAgentCompatibility.ps1')
    } finally { Pop-Location }
}
