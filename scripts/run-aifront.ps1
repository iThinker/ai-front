param(
    [string]$Url = 'http://127.0.0.1:5187'
)

$ErrorActionPreference = 'Stop'
$repoDirectory = Split-Path -Parent $PSScriptRoot
$dotnet = $env:AIFRONT_DOTNET
if (-not $dotnet) {
    $command = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue
    if ($command) {
        $dotnet = $command.Source
    }
}
if (-not $dotnet) {
    throw 'A .NET 8 SDK is required. Install it or set AIFRONT_DOTNET.'
}

& $dotnet run --project (Join-Path $repoDirectory 'apps/AIFront.TestApp') -- --urls $Url
exit $LASTEXITCODE
