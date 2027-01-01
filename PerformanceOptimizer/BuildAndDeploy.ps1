param([switch]$SkipDeploy)

$ErrorActionPreference = 'Stop'
[xml]$paths = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '..\CustomMapMultiplayer\LocalBroforcePath.props')
$managed = $paths.Project.PropertyGroup.BroforceManagedPath
$core = $paths.Project.PropertyGroup.UnityModManagerPath
$local = Join-Path (Split-Path -Parent $core) 'Mods\PerformanceOptimizer'
if (-not $SkipDeploy -and (Get-Process -Name 'Broforce*' -ErrorAction SilentlyContinue)) {
    throw 'Close Broforce before deploying.'
}

$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v2.0.50727'
$references = @(
    (Join-Path $framework 'mscorlib.dll'),
    (Join-Path $framework 'System.dll'),
    (Join-Path $env:windir 'assembly\GAC_MSIL\System.Core\3.5.0.0__b77a5c561934e089\System.Core.dll'),
    (Join-Path $core 'UnityModManager.dll'),
    (Join-Path $core '0Harmony.dll')
)
foreach ($assembly in 'UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.ParticlesLegacyModule','UnityEngine.PhysicsModule','Assembly-CSharp') {
    $references += Join-Path $managed "$assembly.dll"
}
$release = Join-Path $PSScriptRoot 'Release'
$package = Join-Path $release 'UMM\Mods\PerformanceOptimizer'
New-Item -ItemType Directory -Force -Path $package | Out-Null
$dll = Join-Path $package 'PerformanceOptimizer.dll'
$referenceArgs = $references | ForEach-Object { "/reference:$_" }
$sources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | Select-Object -ExpandProperty FullName
& $compiler /nologo /codepage:65001 /utf8output /noconfig /nostdlib+ /target:library /optimize+ "/out:$dll" $referenceArgs $sources
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)" }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Info.json') -Destination $package -Force
Compress-Archive -LiteralPath (Join-Path $release 'UMM'), (Join-Path $PSScriptRoot 'README.md'), (Join-Path $PSScriptRoot 'README.en.md') -DestinationPath (Join-Path $release 'PerformanceOptimizer.zip') -Force
if (-not $SkipDeploy) {
    New-Item -ItemType Directory -Force -Path $local | Out-Null
    Copy-Item -LiteralPath $dll, (Join-Path $package 'Info.json') -Destination $local -Force
    Get-Item -LiteralPath (Join-Path $local 'PerformanceOptimizer.dll') | Select-Object FullName,Length,LastWriteTime
}
