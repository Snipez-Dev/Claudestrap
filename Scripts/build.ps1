param(
    [ValidateSet('Test','Publish')][string]$Mode = 'Publish',
    [string]$Dependencies,
    [string]$OutputDirectory,
    [switch]$ExtractAll
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
if ($Dependencies) {
    $env:DOTNET_ROOT = Join-Path $Dependencies 'dotnet-10'
    $env:NUGET_PACKAGES = Join-Path $Dependencies 'nuget-packages'
    $dotnet = Join-Path $env:DOTNET_ROOT 'dotnet.exe'
    if (-not (Test-Path -LiteralPath $dotnet)) { throw "dotnet.exe not found at $dotnet" }
} else {
    $dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
    if (-not $dotnet) { throw 'dotnet not found in PATH' }
}
Push-Location $projectRoot
try {
    if ($Mode -eq 'Test') {
        & $dotnet test Claudestrap.Tests/Claudestrap.Tests.csproj -c Release --nologo
    } else {
        if (-not $OutputDirectory) { $OutputDirectory=Join-Path $projectRoot 'artifacts\publish-local' }
        $extract=[bool]$ExtractAll
        & $dotnet publish Bloxstrap/Claudestrap.csproj -c Release -r win-x64 --self-contained true `
            -p:PublishSingleFile=true -p:IncludeSourceRevisionInInformationalVersion=false `
            "-p:IncludeAllContentForSelfExtract=$extract" -o $OutputDirectory --nologo
    }
    if ($LASTEXITCODE -ne 0) { throw "Build command failed with exit code $LASTEXITCODE" }
} finally { Pop-Location }
