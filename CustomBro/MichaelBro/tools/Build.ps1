param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'Update-AssemblyInfo.ps1')
& (Join-Path $PSScriptRoot 'Export-Art.ps1')
$propsPath = Join-Path $projectRoot 'LocalBroforcePath.props'
if (-not (Test-Path -LiteralPath $propsPath)) { throw '请从 LocalBroforcePath.props.example 创建本机配置。' }
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath $propsPath
$settings = $props.Project.PropertyGroup
$managedPath = [string]$settings.BroforceManagedPath
$ummPath = [string]$settings.UnityModManagerPath
$references = @(
    (Join-Path $managedPath 'Assembly-CSharp.dll'),
    (Join-Path $ummPath 'UnityModManager.dll'),
    (Join-Path $ummPath '0Harmony.dll'),
    [string]$settings.BroMakerLibPath,
    [string]$settings.RocketLibPath
)
foreach ($module in @('UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.AudioModule',
    'UnityEngine.PhysicsModule', 'UnityEngine.AnimationModule', 'UnityEngine.ParticlesLegacyModule', 'UnityEngine.ParticleSystemModule')) {
    $references += Join-Path $managedPath ($module + '.dll')
}
foreach ($reference in $references) {
    if (-not (Test-Path -LiteralPath $reference -PathType Leaf)) { throw ('找不到编译依赖：' + $reference) }
}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v3.5\csc.exe'
$contentRoot = Join-Path $projectRoot '_Mod'
$arguments = @('/nologo', '/target:library', '/optimize+', '/debug-', '/filealign:512', '/codepage:65001',
    ('/out:' + (Join-Path $contentRoot 'MichaelBro.dll')))
$arguments += $references | ForEach-Object { '/reference:' + $_ }
[xml]$project = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'MichaelBro.csproj')
$sourceFiles = @($project.Project.ItemGroup.Compile | Where-Object { $null -ne $_ } |
    ForEach-Object { Join-Path $projectRoot $_.Include })
& $compiler $arguments $sourceFiles
if ($LASTEXITCODE -ne 0) { throw ('编译失败，退出码：' + $LASTEXITCODE) }

$manifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $contentRoot 'gz.michaelbro.mod.json') | ConvertFrom-Json
$hero = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $contentRoot 'MichaelBro.json') | ConvertFrom-Json
if ($manifest.Assemblies[0] -ne 'MichaelBro.dll' -or $hero.characterPreset -ne 'MichaelBro') { throw '角色清单与编译产物不匹配。' }
$releaseRoot = Join-Path $projectRoot 'Release'
$packageRoot = Join-Path $releaseRoot 'UMM\BroMaker_Storage\GJKen-MichaelBro'
New-Item -ItemType Directory -Force -Path $packageRoot | Out-Null
Get-ChildItem -LiteralPath $contentRoot | Copy-Item -Destination $packageRoot -Recurse -Force
$archive = Join-Path $releaseRoot 'MichaelBro.zip'
Compress-Archive -LiteralPath (Join-Path $releaseRoot 'UMM'), (Join-Path $releaseRoot 'README.md'),
    (Join-Path $releaseRoot 'README.en.md') -DestinationPath $archive -Force
Write-Output ('编译与打包完成：' + $archive)
