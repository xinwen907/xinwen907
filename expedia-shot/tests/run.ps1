[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$taskTestDir = [System.IO.Path]::GetFullPath($PSScriptRoot)
$taskProjectDir = Split-Path -Parent $taskTestDir
$taskDistDir = [System.IO.Path]::GetFullPath((Join-Path $taskProjectDir 'dist'))
$taskOutputDir = [System.IO.Path]::GetFullPath((Join-Path $taskDistDir 'tests'))
$taskCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$taskBridgeSource = Join-Path $taskProjectDir 'src\QuoteBridge.cs'
$taskOptionsSource = Join-Path $taskProjectDir 'src\SearchOptions.cs'
$taskTestSource = Join-Path $taskTestDir 'BridgeTests.cs'
$taskTestExe = Join-Path $taskOutputDir 'BridgeTests.exe'

if ((Split-Path -Parent $taskDistDir) -ne $taskProjectDir -or (Split-Path -Parent $taskOutputDir) -ne $taskDistDir) {
    throw 'The test build output must remain inside the project dist directory.'
}
foreach ($taskRequiredFile in @($taskCompiler, $taskBridgeSource, $taskOptionsSource, $taskTestSource)) {
    if (-not (Test-Path -LiteralPath $taskRequiredFile -PathType Leaf)) {
        throw ('Required file is missing: ' + $taskRequiredFile)
    }
}
foreach ($taskDir in @($taskDistDir, $taskOutputDir)) {
    if (Test-Path -LiteralPath $taskDir) {
        $taskItem = Get-Item -LiteralPath $taskDir -Force
        if (-not $taskItem.PSIsContainer -or (($taskItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0)) {
            throw ('Test output path must be a normal directory: ' + $taskDir)
        }
    } else {
        New-Item -ItemType Directory -Path $taskDir | Out-Null
    }
}

$taskCompilerArgs = @(
    '/nologo'
    '/target:exe'
    '/platform:anycpu'
    '/optimize+'
    '/utf8output'
    '/codepage:65001'
    '/warn:4'
    ('/out:' + $taskTestExe)
    '/reference:System.Drawing.dll'
    '/reference:System.Web.Extensions.dll'
    '/reference:System.Core.dll'
    $taskBridgeSource
    $taskOptionsSource
    $taskTestSource
)
& $taskCompiler @taskCompilerArgs
if ($LASTEXITCODE -ne 0) {
    throw ('Test compilation failed with exit code ' + $LASTEXITCODE)
}
& $taskTestExe
if ($LASTEXITCODE -ne 0) {
    throw ('Bridge tests failed with exit code ' + $LASTEXITCODE)
}
