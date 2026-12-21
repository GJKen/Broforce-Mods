$ErrorActionPreference = 'Stop'
$tokens = $null; $parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile(
    (Join-Path $PSScriptRoot '..\BuildAndDeploy.ps1'), [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw $parseErrors[0].Message }
$functions = $ast.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)
foreach ($definition in $functions) { . ([scriptblock]::Create($definition.Extent.Text)) }
$deployment = $ast.Find({ param($n)
    $n -is [Management.Automation.Language.IfStatementAst] -and
    $n.Clauses[0].Item1.Extent.Text -eq '$SkipDeploy'
}, $true).ElseClause
$body = [scriptblock]::Create($deployment.Extent.Text.Trim().TrimStart('{').TrimEnd('}'))
$TestDeployCredential = New-Object Management.Automation.PSCredential(
    'test\deployer', (ConvertTo-SecureString 'test-only' -AsPlainText -Force))
$localModPath = 'C:\test\mod'; $testDeployModPath = '\\test-remote\share\mod'
$outputPath = 'unused.dll'; $packageInfoPath = 'unused.json'
function Test-NetConnection { param($ComputerName, $Port, $InformationLevel, [switch]$WarningAction) $true }
function New-Item { param($ItemType, [switch]$Force, $Path) }
function Copy-Item { param($LiteralPath, $Destination, [switch]$Force) $script:events.Add('copy') }
function Start-Sleep { param($Seconds, $Milliseconds)
    if ($Seconds -eq 4) { $script:events.Add('wait4') }
}
function Get-Process { [pscustomobject]@{ ProcessName='unrelated'; Id=1 } }
function Invoke-DeploymentTask { param($command, $computerName, $taskArguments)
    if ($computerName -ne 'test-remote') { throw 'Wrong remote target.' }
    if ($command -eq 'taskkill') {
        if (($taskArguments -join ' ') -ne '/PID 123 /F /T') { throw 'Wrong termination arguments.' }
        $script:events.Add('terminate')
        if ($script:scenario -eq 'termination-failed') { throw 'termination-denied' }
        return
    }
    if ($command -ne 'tasklist' -or ($taskArguments -join ' ') -ne '/FO CSV /NH') {
        throw 'Wrong query command or arguments.'
    }
    $script:remoteQueries++; $script:events.Add('remote-query')
    if ($script:scenario -eq 'query-failed') { throw 'query-denied' }
    if ($script:scenario -eq 'recheck-failed' -and $script:remoteQueries -gt 1) { throw 'recheck-denied' }
    if ($script:scenario -eq 'invalid') { return 'INFO: query did not produce CSV' }
    if ($script:scenario -eq 'empty-response') { return '' }
    if ($script:scenario -eq 'no-tasks') { return 'INFO: No tasks are running which match the specified criteria.' }
    '"System","4","Services","0","100 K"'
    if ($script:scenario -in @('running', 'termination-failed', 'recheck-failed') -and $script:remoteQueries -eq 1) {
        '"Broforce.exe","123","Console","1","100 K"'
    }
}
foreach ($scenario in @('empty', 'no-tasks', 'running', 'query-failed', 'termination-failed', 'invalid', 'empty-response', 'recheck-failed')) {
    $script:scenario = $scenario; $script:remoteQueries = 0
    $script:events = New-Object 'Collections.Generic.List[string]'
    $failure = $null
    try { . $body } catch { $failure = $_ }
    $copies = @($events | Where-Object { $_ -eq 'copy' }).Count
    if ($scenario -in @('empty', 'no-tasks', 'running')) {
        if ($failure) { throw $failure }
        if ($copies -ne 4 -or $events.IndexOf('wait4') -ge $events.IndexOf('copy') -or
            $events.IndexOf('wait4') -lt $events.LastIndexOf('remote-query')) { throw "Bad deployment order: $scenario" }
        if ($scenario -eq 'running' -and ($remoteQueries -ne 2 -or -not $events.Contains('terminate'))) {
            throw 'Running process was not terminated and rechecked on the remote target.'
        }
    } elseif (-not $failure -or $copies -ne 0 -or $events.Contains('wait4')) {
        throw "Deployment continued after failure: $scenario"
    }
}
Write-Output 'PASS: 8 deployment scenarios (no process, exact tasklist no-match, termination/recheck, and failure responses).'
