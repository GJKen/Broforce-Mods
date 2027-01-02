param([string]$AsepritePath = 'D:\Program\Aseprite\Aseprite.exe')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root '_Mod'
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $root 'LocalBroforcePath.props')
[xml]$project = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $root 'Pantybro.csproj')
$settings = $props.Project.PropertyGroup
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v3.5\csc.exe'
$arguments = @('/nologo','/target:library','/optimize+','/debug-','/codepage:65001',('/out:' + (Join-Path $output 'Pantybro.dll')))
foreach ($ref in $project.Project.ItemGroup.Reference) {
    if (!$ref.HintPath) { continue }
    $path = $ref.HintPath -replace '\$\((\w+)\)', '{$1}'
    foreach ($prop in $settings.ChildNodes) { $path = $path.Replace(('{' + $prop.Name + '}'), $prop.InnerText) }
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing reference $path" }
    $arguments += '/reference:' + $path
}
$sources = $project.Project.ItemGroup.Compile | Where-Object { $_ } | ForEach-Object { Join-Path $root $_.Include }
& $compiler $arguments $sources
if ($LASTEXITCODE -ne 0) { throw 'Pantybro compilation failed.' }

$work = Join-Path $root 'materials\art-build'
New-Item -ItemType Directory -Path $work -Force | Out-Null
$log = Join-Path $work ("export-$PID.log")
$err = Join-Path $work ("export-$PID.err")
try {
    $params = @('--batch', '--script-param', ('"root=' + $root + '"'),
        '--script', ('"' + (Join-Path $PSScriptRoot 'export_art.lua') + '"'))
    $result = Start-Process -FilePath $AsepritePath -ArgumentList $params -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput $log -RedirectStandardError $err
    Get-Content -Encoding UTF8 -LiteralPath $log, $err | Write-Output
    if ($result.ExitCode -ne 0 -or !(Select-String -Encoding UTF8 -LiteralPath $log -SimpleMatch 'Pantybro export complete')) { throw 'Aseprite export failed.' }
} finally {
    Remove-Item -LiteralPath $log,$err -ErrorAction SilentlyContinue
}
Remove-Item -LiteralPath (Join-Path $output 'sprite.png'),(Join-Path $output 'gun-visible-patch.png') -ErrorAction SilentlyContinue

$package = Join-Path $root 'Release\UMM\BroMaker_Storage\GJKen-Pantybro'
New-Item -ItemType Directory -Path $package -Force | Out-Null
Remove-Item -LiteralPath (Join-Path $package 'sprite.png'),(Join-Path $package 'gun-visible-patch.png') -ErrorAction SilentlyContinue
Get-ChildItem -LiteralPath $output -File | Copy-Item -Destination $package -Force
Compress-Archive -LiteralPath (Join-Path $root 'Release\UMM') -DestinationPath (Join-Path $root 'Release\Pantybro.zip') -Force
Write-Output "Built $package"
