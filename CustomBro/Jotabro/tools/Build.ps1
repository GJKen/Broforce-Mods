param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'Update-AssemblyInfo.ps1')
& (Join-Path $PSScriptRoot 'Export-Art.ps1')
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
foreach ($module in @('UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.ImageConversionModule', 'UnityEngine.AssetBundleModule', 'UnityEngine.AnimationModule',
    'UnityEngine.AudioModule', 'UnityEngine.IMGUIModule', 'UnityEngine.ParticleSystemModule',
    'UnityEngine.ParticlesLegacyModule', 'UnityEngine.PhysicsModule', 'UnityEngine.TextRenderingModule')) {
    $references += Join-Path $managedPath ($module + '.dll')
}
foreach ($reference in $references) {
    if (-not (Test-Path -LiteralPath $reference -PathType Leaf)) {
        throw ('找不到编译依赖：' + $reference)
    }
}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v3.5\csc.exe'
$contentRoot = Join-Path $projectRoot '_Mod'
$outputPath = Join-Path $contentRoot 'Jotabro.dll'
$arguments = @('/nologo', '/target:library', '/optimize+', '/debug-', '/filealign:512', "/out:$outputPath")
$arguments += $references | ForEach-Object { '/reference:' + $_ }
[xml]$project = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'Jotabro.csproj')
$sourceFiles = @($project.Project.ItemGroup.Compile | Where-Object { $null -ne $_ } |
    ForEach-Object { Join-Path $projectRoot $_.Include })
& $compiler $arguments $sourceFiles
if ($LASTEXITCODE -ne 0) { throw ('编译失败，退出码：' + $LASTEXITCODE) }

$manifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $contentRoot 'gz.jotabro.mod.json') | ConvertFrom-Json
$hero = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $contentRoot 'Jotabro.json') | ConvertFrom-Json
if ($manifest.Assemblies[0] -ne 'Jotabro.dll' -or $hero.characterPreset -ne 'Jotabro') {
    throw '角色清单与编译产物不匹配。'
}
$releaseRoot = Join-Path $projectRoot 'Release'
$packageRoot = Join-Path $releaseRoot 'UMM\BroMaker_Storage\GJKen-Jotabro'
New-Item -ItemType Directory -Force -Path $packageRoot | Out-Null
$obsoleteSlots = Join-Path $packageRoot 'sprite-slots.txt'
if (Test-Path -LiteralPath $obsoleteSlots) { Remove-Item -LiteralPath $obsoleteSlots -Force }
$packageSounds = Join-Path $packageRoot 'sounds'
New-Item -ItemType Directory -Force -Path $packageSounds | Out-Null
Copy-Item -LiteralPath $outputPath, (Join-Path $contentRoot 'Jotabro.json'),
    (Join-Path $contentRoot "Jotabro's Vengeance.bfc"),
    (Join-Path $contentRoot 'gz.jotabro.mod.json'),
    (Join-Path $contentRoot 'avatar.png'),
    (Join-Path $contentRoot 'stand-avatar.png'),
    (Join-Path $contentRoot 'intro-portrait.png'),
    (Join-Path $contentRoot 'intro-stand.png'),
    (Join-Path $contentRoot 'sprite-patch.png'),
    (Join-Path $contentRoot 'sprite-parts.txt'),
    (Join-Path $contentRoot 'gun-patch.png'),
    (Join-Path $contentRoot 'gun-parts.txt'),
    (Join-Path $contentRoot 'mook-pickup.txt'),
    (Join-Path $contentRoot 'special-time-stop.png'),
    (Join-Path $contentRoot 'star-platinum.png') -Destination $packageRoot -Force
Copy-Item -LiteralPath (Join-Path $contentRoot 'sounds\time-stop.wav'),
    (Join-Path $contentRoot 'sounds\time-resume.wav'),
    (Join-Path $contentRoot 'sounds\time-stop-cancel.wav'),
    (Join-Path $contentRoot 'sounds\time-stop-cast-1.wav'),
    (Join-Path $contentRoot 'sounds\time-stop-cast-2.wav'),
    (Join-Path $contentRoot 'sounds\ora-hit-1.wav'),
    (Join-Path $contentRoot 'sounds\ora-barrage.wav'),
    (Join-Path $contentRoot 'sounds\spawn-1.wav'),
    (Join-Path $contentRoot 'sounds\spawn-2.wav'),
    (Join-Path $contentRoot 'sounds\spawn-3.wav') -Destination $packageSounds -Force
$packageShaders = Join-Path $packageRoot 'shaders'
New-Item -ItemType Directory -Force -Path $packageShaders | Out-Null
foreach ($shader in @('ScrollingTendrils2', 'CloudTendrils', 'Laserbeam', 'PixelExplosion')) {
    Copy-Item -LiteralPath (Join-Path $contentRoot ('shaders\' + $shader + '.assetbundle')) -Destination $packageShaders -Force
}
foreach ($legacySound in @('time-stop.wav', 'time-resume.wav')) {
    $legacyPath = Join-Path $packageRoot $legacySound
    if (Test-Path -LiteralPath $legacyPath) { Remove-Item -LiteralPath $legacyPath -Force }
}
foreach ($legacyRoot in @($contentRoot, $packageRoot)) {
    $legacyMenuPortrait = Join-Path $legacyRoot 'intro-menu.png'
    if (Test-Path -LiteralPath $legacyMenuPortrait) { Remove-Item -LiteralPath $legacyMenuPortrait -Force }
    $legacyPickup = Join-Path $legacyRoot 'mook-pickup.png'
    if (Test-Path -LiteralPath $legacyPickup) { Remove-Item -LiteralPath $legacyPickup -Force }
    $legacyPunch = Join-Path $legacyRoot 'sprite-punch-patch.png'
    if (Test-Path -LiteralPath $legacyPunch) { Remove-Item -LiteralPath $legacyPunch -Force }
}
$archive = Join-Path $releaseRoot 'Jotabro.zip'
Compress-Archive -LiteralPath (Join-Path $releaseRoot 'UMM'), (Join-Path $releaseRoot 'README.md'),
    (Join-Path $releaseRoot 'README.en.md') -DestinationPath $archive -Force
Write-Output ('编译与打包完成：' + $archive)
Write-Output '只更新项目内产物，没有部署或操作游戏。'
