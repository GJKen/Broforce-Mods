param([string]$AsepritePath = 'D:\Program\Aseprite\Aseprite.exe')

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputPath = Join-Path $projectRoot '_Mod'
$scriptPath = Join-Path $PSScriptRoot 'export_art.lua'
if (-not (Test-Path -LiteralPath $AsepritePath -PathType Leaf)) {
    throw 'Aseprite.exe was not found. Supply -AsepritePath.'
}
$arguments = @('--batch', '--script-param', ('"root=' + $projectRoot + '"'),
    '--script-param', ('"output=' + $outputPath + '"'), '--script', ('"' + $scriptPath + '"'))
$temporaryRoot = Join-Path $projectRoot 'bin'
New-Item -ItemType Directory -Force -Path $temporaryRoot | Out-Null
$stdout = Join-Path $temporaryRoot 'art-export.log'
$stderr = Join-Path $temporaryRoot 'art-export.err'
$process = Start-Process -FilePath $AsepritePath -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
Get-Content -Encoding UTF8 -LiteralPath $stdout, $stderr | Write-Output
Remove-Item -LiteralPath $stdout, $stderr
if ($process.ExitCode -ne 0) { throw ('Aseprite export failed: ' + $process.ExitCode) }
$obsoleteSlots = Join-Path $outputPath 'sprite-slots.txt'
if (Test-Path -LiteralPath $obsoleteSlots) { Remove-Item -LiteralPath $obsoleteSlots -Force }
$obsoletePickup = Join-Path $outputPath 'mook-pickup.png'
if (Test-Path -LiteralPath $obsoletePickup) { Remove-Item -LiteralPath $obsoletePickup -Force }
Write-Output 'Aseprite source artwork exported.'
