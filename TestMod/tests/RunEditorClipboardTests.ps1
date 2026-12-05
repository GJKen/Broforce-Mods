$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputDir = Join-Path $projectRoot 'obj\EditorClipboardTests'
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$outputPath = Join-Path $outputDir 'EditorClipboardStoreTests.exe'
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
try {
    & $compiler /nologo /target:exe "/out:$outputPath" `
        (Join-Path $PSScriptRoot 'EditorClipboardStoreTests.cs') `
        (Join-Path $projectRoot 'src\EditorClipboardStore.cs')
    if ($LASTEXITCODE -ne 0) { throw "Test compilation failed: $LASTEXITCODE" }
    & $outputPath $outputDir
    if ($LASTEXITCODE -ne 0) { throw "Editor clipboard tests failed: $LASTEXITCODE" }
}
finally {
    if (Test-Path -LiteralPath $outputPath) { Remove-Item -LiteralPath $outputPath }
    if (@(Get-ChildItem -LiteralPath $outputDir -Force).Count -eq 0) { Remove-Item -LiteralPath $outputDir }
}
