param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$propsPath = Join-Path $projectRoot 'LocalBroforcePath.props'
if (-not (Test-Path -LiteralPath $propsPath)) {
    throw '请从 LocalBroforcePath.props.example 创建本机配置。'
}
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath $propsPath
$settings = $props.Project.PropertyGroup
$managedPath = [string]$settings.BroforceManagedPath
$ummPath = [string]$settings.UnityModManagerPath
$references = @(
    (Join-Path $managedPath 'Assembly-CSharp.dll'),
    (Join-Path $ummPath '0Harmony.dll'),
    (Join-Path $ummPath 'UnityModManager.dll'),
    [string]$settings.BroMakerLibPath,
    [string]$settings.RocketLibPath
)
foreach ($module in @('UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.AnimationModule',
    'UnityEngine.AudioModule', 'UnityEngine.IMGUIModule', 'UnityEngine.ParticleSystemModule',
    'UnityEngine.PhysicsModule')) {
    $references += Join-Path $managedPath ($module + '.dll')
}
foreach ($reference in $references) {
    if (-not (Test-Path -LiteralPath $reference -PathType Leaf)) {
        throw ('找不到编译依赖：' + $reference)
    }
}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v3.5\csc.exe'
$contentRoot = Join-Path $projectRoot '_Mod'
$outputPath = Join-Path $contentRoot 'Jotaro.dll'
$arguments = @('/nologo', '/target:library', '/optimize+', '/debug-', "/out:$outputPath")
$arguments += $references | ForEach-Object { '/reference:' + $_ }
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' -File |
    Sort-Object Name | Select-Object -ExpandProperty FullName)
& $compiler $arguments $sourceFiles
if ($LASTEXITCODE -ne 0) { throw ('编译失败，退出码：' + $LASTEXITCODE) }

$manifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $contentRoot 'gz.jotaro.mod.json') | ConvertFrom-Json
$hero = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $contentRoot 'Jotaro.json') | ConvertFrom-Json
if ($manifest.Assemblies[0] -ne 'Jotaro.dll' -or $hero.characterPreset -ne 'Jotaro') {
    throw '角色清单与编译产物不匹配。'
}
$releaseRoot = Join-Path $projectRoot 'Release'
$packageRoot = Join-Path $releaseRoot 'UMM\BroMaker_Storage\GJKen-Jotaro'
New-Item -ItemType Directory -Force -Path $packageRoot | Out-Null
Copy-Item -LiteralPath $outputPath, (Join-Path $contentRoot 'Jotaro.json'),
    (Join-Path $contentRoot 'gz.jotaro.mod.json') -Destination $packageRoot -Force
$archive = Join-Path $releaseRoot 'Jotaro.zip'
Compress-Archive -LiteralPath (Join-Path $releaseRoot 'UMM'), (Join-Path $releaseRoot 'README.md') -DestinationPath $archive -Force
Write-Output ('编译与打包完成：' + $archive)
Write-Output '只更新项目内产物，没有部署或操作游戏。'
