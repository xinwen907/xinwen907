[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$taskProjectDir = [System.IO.Path]::GetFullPath($PSScriptRoot)
$taskSourceDir = Join-Path $taskProjectDir 'src'
$taskSchemaPath = Join-Path $taskProjectDir 'result.schema.json'
$taskDistDir = [System.IO.Path]::GetFullPath((Join-Path $taskProjectDir 'dist'))
$taskCompilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

# Keep every build write in this project's direct dist directory.
if ((Split-Path -Parent $taskDistDir) -ne $taskProjectDir) {
    throw 'The build output directory is outside the project.'
}
if (-not (Test-Path -LiteralPath $taskCompilerPath -PathType Leaf)) {
    throw 'The Framework64 C# compiler was not found. Install .NET Framework 4.8 on 64-bit Windows.'
}
if (-not (Test-Path -LiteralPath $taskSourceDir -PathType Container)) {
    throw 'The src directory is missing.'
}
if (-not (Test-Path -LiteralPath $taskSchemaPath -PathType Leaf)) {
    throw 'The result.schema.json file is missing.'
}

$taskSourceFiles = @(Get-ChildItem -LiteralPath $taskSourceDir -Filter '*.cs' -File | Sort-Object Name)
if ($taskSourceFiles.Count -eq 0) {
    throw 'No C# source files were found in src.'
}

if (Test-Path -LiteralPath $taskDistDir) {
    $taskDistItem = Get-Item -LiteralPath $taskDistDir -Force
    if (-not $taskDistItem.PSIsContainer) {
        throw 'The dist path already exists and is not a directory.'
    }
    if (($taskDistItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw 'The dist directory must not be a junction or symbolic link.'
    }
} else {
    New-Item -ItemType Directory -Path $taskDistDir | Out-Null
}

$taskOutputPath = Join-Path $taskDistDir 'ExpediaShot.exe'
$taskTemporaryOutputPath = Join-Path $taskDistDir 'ExpediaShot.build.exe'
$taskOutputSchemaPath = Join-Path $taskDistDir 'result.schema.json'
$taskCompilerArgs = @(
    '/nologo'
    '/target:winexe'
    '/platform:anycpu'
    '/optimize+'
    '/utf8output'
    '/codepage:65001'
    '/warn:4'
    ('/out:' + $taskTemporaryOutputPath)
    '/reference:System.Windows.Forms.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.Web.Extensions.dll'
    '/reference:System.Core.dll'
)
$taskCompilerArgs += @($taskSourceFiles | ForEach-Object { $_.FullName })

& $taskCompilerPath @taskCompilerArgs
if ($LASTEXITCODE -ne 0) {
    throw ('C# compilation failed with exit code ' + $LASTEXITCODE + '. No new release was produced.')
}
if (-not (Test-Path -LiteralPath $taskTemporaryOutputPath -PathType Leaf)) {
    throw 'The compiler reported success but did not produce an executable.'
}

Move-Item -LiteralPath $taskTemporaryOutputPath -Destination $taskOutputPath -Force
Copy-Item -LiteralPath $taskSchemaPath -Destination $taskOutputSchemaPath -Force
Write-Host ('Built: ' + $taskOutputPath)
Write-Host ('Schema: ' + $taskOutputSchemaPath)
