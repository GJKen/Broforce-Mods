param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$SkipDeploy,
    [switch]$DeployOnly,
    [System.Management.Automation.PSCredential]$TestDeployCredential
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Definition
$propsPath = Join-Path $repoRoot 'LocalBroforcePath.props'

if (-not (Test-Path -LiteralPath $propsPath)) {
    throw "Missing LocalBroforcePath.props. Copy LocalBroforcePath.props.example first."
}

[xml]$propsXml = Get-Content -Encoding UTF8 -LiteralPath $propsPath
$propertyGroup = @($propsXml.Project.PropertyGroup) |
    Where-Object { $_.BroforceManagedPath -or $_.UnityModManagerPath } |
    Select-Object -First 1

$broforceManagedPath = [string]$propertyGroup.BroforceManagedPath
$unityModManagerPath = [string]$propertyGroup.UnityModManagerPath
$rocketLibPath = [string]$propertyGroup.RocketLibPath
$testDeployModPath = [string]$propertyGroup.TestDeployModPath
if (-not [string]::IsNullOrWhiteSpace($testDeployModPath) -and
    (Split-Path -Leaf $testDeployModPath) -eq 'CustomMapMultiplayer' -and
    (Split-Path -Leaf (Split-Path -Parent $testDeployModPath)) -eq 'GJKen-CustomMapMultiplayer') {
    $testDeployModPath = Split-Path -Parent $testDeployModPath
}
$releasePath = Join-Path $repoRoot 'Release'
$packageModPath = Join-Path $releasePath 'UMM\Mods\CustomMapMultiplayer'
$packageInfoPath = Join-Path $packageModPath 'Info.json'
if ([string]::IsNullOrWhiteSpace($broforceManagedPath) -or
    [string]::IsNullOrWhiteSpace($unityModManagerPath) -or
    [string]::IsNullOrWhiteSpace($rocketLibPath)) {
    throw 'LocalBroforcePath.props must define BroforceManagedPath, UnityModManagerPath and RocketLibPath.'
}
if (-not (Test-Path -LiteralPath $packageInfoPath)) {
    throw "Missing UMM metadata: $packageInfoPath"
}
$infoMetadata = Get-Content -Encoding UTF8 -Raw -LiteralPath $packageInfoPath | ConvertFrom-Json
$modVersion = [string]$infoMetadata.Version
if ($modVersion -notmatch '^\d+\.\d+\.\d+$') {
    throw "Info.json Version must use major.minor.patch format: $modVersion"
}
$assemblyVersion = $modVersion + '.0'

$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
$mscorlib = Join-Path $env:windir 'Microsoft.NET\Framework64\v2.0.50727\mscorlib.dll'
$system = Join-Path $env:windir 'Microsoft.NET\Framework64\v2.0.50727\System.dll'
$systemCoreCandidates = @(
    (Join-Path $env:windir 'assembly\GAC_MSIL\System.Core\3.5.0.0__b77a5c561934e089\System.Core.dll'),
    (Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\System.Core.dll')
)
$systemCore = $systemCoreCandidates |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1

$requiredPaths = @(
    $compiler,
    $mscorlib,
    $system,
    $systemCore,
    (Join-Path $broforceManagedPath 'UnityEngine.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.CoreModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.IMGUIModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.TextRenderingModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.UI.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.PhysicsModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.AudioModule.dll'),
    (Join-Path $unityModManagerPath 'UnityModManager.dll'),
    (Join-Path $unityModManagerPath '0Harmony.dll'),
    $rocketLibPath,
    (Join-Path $broforceManagedPath 'Assembly-CSharp.dll'),
    (Join-Path $broforceManagedPath 'Assembly-CSharp-firstpass.dll')
)
foreach ($requiredPath in $requiredPaths) {
    if ($DeployOnly -and $requiredPath -eq $compiler) {
        continue
    }
    if ([string]::IsNullOrWhiteSpace([string]$requiredPath) -or
        -not (Test-Path -LiteralPath $requiredPath)) {
        throw "Required build path does not exist: $requiredPath"
    }
}

New-Item -ItemType Directory -Force -Path $packageModPath | Out-Null

$outputPath = Join-Path $packageModPath 'CustomMapMultiplayer.dll'
$packageZipPath = Join-Path $releasePath 'CustomMapMultiplayer.zip'
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot 'src') -Filter '*.cs' -File |
    Sort-Object Name |
    Select-Object -ExpandProperty FullName)
$references = @(
    $mscorlib,
    $system,
    $systemCore,
    (Join-Path $broforceManagedPath 'UnityEngine.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.CoreModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.IMGUIModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.TextRenderingModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.UI.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.PhysicsModule.dll'),
    (Join-Path $broforceManagedPath 'UnityEngine.AudioModule.dll'),
    (Join-Path $unityModManagerPath 'UnityModManager.dll'),
    (Join-Path $unityModManagerPath '0Harmony.dll'),
    $rocketLibPath,
    (Join-Path $broforceManagedPath 'Assembly-CSharp.dll'),
    (Join-Path $broforceManagedPath 'Assembly-CSharp-firstpass.dll')
)

function Get-Sha256Hex([string]$path) {
    return (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToUpperInvariant()
}

function Test-RemoteDeploymentTarget([string]$path) {
    if ($path -notmatch '^\\\\(?<computerName>[^\\]+)\\') {
        return $true
    }

    $computerName = $Matches['computerName']
    $smbReachable = Test-NetConnection -ComputerName $computerName -Port 445 `
        -InformationLevel Quiet -WarningAction SilentlyContinue
    if (-not $smbReachable) {
        Write-Warning "Skipping remote deployment because $computerName is not reachable over SMB (TCP 445)."
        return $false
    }

    Write-Host "Remote deployment target $computerName is reachable over SMB."
    return $true
}

function Invoke-DeploymentTask([string]$command, [string]$computerName, [string[]]$taskArguments) {
    $arguments = @()
    if ($computerName) {
        $arguments += @('/S', $computerName)
        if ($TestDeployCredential) {
            $arguments += @('/U', $TestDeployCredential.UserName,
                '/P', $TestDeployCredential.GetNetworkCredential().Password)
        }
    }
    $arguments += $taskArguments
    # ProcessStartInfo preserves an empty password argument on Windows PowerShell.
    $quoted = foreach ($argument in $arguments) {
        '"' + ([string]$argument -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
    }
    $start = New-Object Diagnostics.ProcessStartInfo
    $start.FileName = Join-Path $env:windir "System32\$command.exe"
    $start.Arguments = $quoted -join ' '
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.WindowStyle = 'Hidden'
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $process = [Diagnostics.Process]::Start($start)
    try {
        $output = $process.StandardOutput.ReadToEnd()
        $null = $process.StandardError.ReadToEnd()
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) {
            # Do not echo arguments: they may contain configured credentials.
            throw "$command failed on $($computerName) (exit $($process.ExitCode)); deployment stopped."
        }
        return $output
    }
    finally { $process.Dispose() }
}

function Get-DeploymentGameProcesses([string]$computerName) {
    if (-not $computerName) {
        return @(Get-Process | Where-Object { $_.ProcessName -in @('Broforce', 'Broforce_beta') } |
            Select-Object @{Name='Name'; Expression={$_.ProcessName + '.exe'}},
                @{Name='ProcessId'; Expression={$_.Id}})
    }
    $output = Invoke-DeploymentTask 'tasklist' $computerName @('/FO', 'CSV', '/NH')
    if ([string]::IsNullOrWhiteSpace($output)) {
        throw "Invalid tasklist response on $($computerName); deployment stopped."
    }
    if ($output.Trim() -eq 'INFO: No tasks are running which match the specified criteria.') {
        return @()
    }
    $rows = @($output | ConvertFrom-Csv -Header Image, ProcessId, Session, SessionNumber, Memory)
    if ($rows.Count -eq 0 -or @($rows | Where-Object {
        $_.ProcessId -notmatch '^\d+$' -or [string]::IsNullOrWhiteSpace($_.Image)
    }).Count -gt 0) {
        throw "Invalid tasklist response on $($computerName); deployment stopped."
    }
    return @($rows | Where-Object { $_.Image -in @('Broforce.exe', 'Broforce_beta.exe') } |
        Select-Object @{Name='Name'; Expression={$_.Image}}, ProcessId)
}

function Stop-BroforceForDeployment([string]$path) {
    $computerName = $null
    if ($path -match '^\\\\(?<computerName>[^\\]+)\\') {
        $computerName = $Matches['computerName']
    }
    $displayName = if ($computerName) { $computerName } else { $env:COMPUTERNAME }
    $gameProcesses = @(Get-DeploymentGameProcesses $computerName)
    if ($gameProcesses.Count -eq 0) {
        Write-Host "No Broforce process is running on $displayName."
        return
    }

    foreach ($gameProcess in $gameProcesses) {
        Write-Host "Stopping $($gameProcess.Name) (PID $($gameProcess.ProcessId)) on $displayName."
        if ($computerName) {
            $null = Invoke-DeploymentTask 'taskkill' $computerName @('/PID', [string]$gameProcess.ProcessId, '/F', '/T')
        }
        else { Stop-Process -Id $gameProcess.ProcessId -Force }
    }

    $exitDeadline = [DateTime]::UtcNow.AddSeconds(10)
    while (@(Get-DeploymentGameProcesses $computerName).Count -gt 0) {
        if ([DateTime]::UtcNow -ge $exitDeadline) {
            throw "Broforce is still running on $displayName; deployment stopped."
        }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "Broforce has exited on $displayName."
}

$manifestLines = New-Object System.Collections.Generic.List[string]
foreach ($sourceFile in $sourceFiles) {
    $sourceItem = Get-Item -LiteralPath $sourceFile
    $manifestLines.Add(
        ('source|{0}|{1}|{2}' -f $sourceItem.Name, $sourceItem.Length, (Get-Sha256Hex $sourceFile)))
}

$buildMetadataPath = Join-Path ([IO.Path]::GetTempPath()) (
    'CustomMapMultiplayer.BuildMetadata.' + [Guid]::NewGuid().ToString('N') + '.cs')

try {
    $referencePaths = @($references)
    foreach ($referencePath in $referencePaths) {
        $referenceItem = Get-Item -LiteralPath $referencePath
        $manifestLines.Add(
            ('reference|{0}|{1}|{2}' -f $referenceItem.Name, $referenceItem.Length, (Get-Sha256Hex $referencePath)))
    }

    $manifestLines.Add('compiler|.NET Framework 3.5 csc|')
    $manifestLines.Add('configuration|' + $Configuration + '|')
    $manifest = $manifestLines -join "`n"
    $buildHashBytes = [Text.Encoding]::UTF8.GetBytes($manifest)
    $buildHash = -join ([Security.Cryptography.SHA256]::Create().ComputeHash($buildHashBytes) |
        ForEach-Object { $_.ToString('x2') })
    Write-Host "Build hash: $buildHash"

if ($DeployOnly) {
    $existingAssembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($outputPath))
    $existingBuildHash = $existingAssembly.GetType('CustomMapMultiplayer.BuildMetadata', $true).
        GetProperty('BuildHash', [Reflection.BindingFlags]'Static,NonPublic').GetValue($null, $null)
    if ($existingBuildHash -ne $buildHash -or
        $existingAssembly.GetName().Version.ToString() -ne $assemblyVersion) {
        throw 'Existing DLL does not match the current sources, references, configuration or version; build it first.'
    }
    Write-Host 'Reusing the existing DLL and package; compilation and packaging were skipped.'
}
else {
$metadataSource = @"
[assembly: System.Reflection.AssemblyVersion("$assemblyVersion")]
[assembly: System.Reflection.AssemblyFileVersion("$assemblyVersion")]
[assembly: System.Reflection.AssemblyInformationalVersion("$modVersion")]

namespace CustomMapMultiplayer
{
    internal static partial class BuildMetadata
    {
        static partial void SetBuildHash(ref string value)
        {
            value = "$buildHash";
        }
    }
}
"@
    [IO.File]::WriteAllText(
        $buildMetadataPath,
        $metadataSource,
        (New-Object System.Text.UTF8Encoding($false)))
    $sourceFiles += $buildMetadataPath

$compilerArguments = @(
    '/noconfig',
    '/nostdlib+',
    '/target:library',
    "/out:$outputPath",
    '/debug-',
    '/optimize+',
    '/filealign:512'
)
$compilerArguments += $references | ForEach-Object { "/reference:$_" }

Write-Host "Building $outputPath"
& $compiler $compilerArguments $sourceFiles
if ($LASTEXITCODE -ne 0) {
    throw "C# compilation failed with exit code $LASTEXITCODE."
}

$packageFiles = @(
    (Join-Path $releasePath 'manifest.json'),
    (Join-Path $releasePath 'README.md'),
    (Join-Path $releasePath 'icon.png'),
    (Join-Path $packageModPath 'CustomMapMultiplayer.dll'),
    (Join-Path $packageModPath 'Info.json')
)
foreach ($packageFile in $packageFiles) {
    if (-not (Test-Path -LiteralPath $packageFile)) {
        throw "Missing package file: $packageFile"
    }
}
$archivePaths = @(
    (Join-Path $releasePath 'manifest.json'),
    (Join-Path $releasePath 'README.md'),
    (Join-Path $releasePath 'icon.png'),
    (Join-Path $releasePath 'UMM')
)
$packageZipTempPath = Join-Path $releasePath (
    'CustomMapMultiplayer.' + [Guid]::NewGuid().ToString('N') + '.tmp.zip')
Compress-Archive -Path $archivePaths -DestinationPath $packageZipTempPath
Move-Item -LiteralPath $packageZipTempPath -Destination $packageZipPath -Force
Write-Host "Created package $packageZipPath"
}

$localModPath = Join-Path (Split-Path -Parent $unityModManagerPath) 'Mods\GJKen-CustomMapMultiplayer'
Write-Host "Updated copyable package $outputPath"

if ($SkipDeploy) {
    Write-Host 'Skipping UMM deployment because -SkipDeploy was specified.'
}
else {
    $deploymentPaths = @($localModPath)
    if (-not [string]::IsNullOrWhiteSpace($testDeployModPath)) {
        $deploymentPaths += $testDeployModPath.Trim()
    }
    $deploymentPaths = @($deploymentPaths | Select-Object -Unique |
        Where-Object { Test-RemoteDeploymentTarget $_ })
    foreach ($deploymentPath in $deploymentPaths) {
        Stop-BroforceForDeployment $deploymentPath
    }

    Start-Sleep -Seconds 4

    foreach ($deploymentPath in $deploymentPaths) {
        New-Item -ItemType Directory -Force -Path $deploymentPath | Out-Null
        $destinationPath = Join-Path $deploymentPath 'CustomMapMultiplayer.dll'
        Copy-Item -LiteralPath $outputPath -Destination $destinationPath -Force
        Write-Host "Deployed $destinationPath"

        $infoDestinationPath = Join-Path $deploymentPath 'Info.json'
        Copy-Item -LiteralPath $packageInfoPath -Destination $infoDestinationPath -Force
        Write-Host "Updated $infoDestinationPath from package Info.json"
    }
}

Write-Host 'Build and deployment completed.'
}
finally {
    if (Test-Path -LiteralPath $buildMetadataPath) {
        Remove-Item -LiteralPath $buildMetadataPath -Force -ErrorAction SilentlyContinue
    }
    if ($packageZipTempPath -and (Test-Path -LiteralPath $packageZipTempPath)) {
        Remove-Item -LiteralPath $packageZipTempPath -Force -ErrorAction SilentlyContinue
    }
}
