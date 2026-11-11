param(
    [string]$Url = 'http://127.0.0.1:5192'
)

$ErrorActionPreference = 'Stop'
$env:AIFRONT_ENTRY_PROVIDER = 'poe'
& (Join-Path $PSScriptRoot 'run-aifront.ps1') -Url $Url
exit $LASTEXITCODE
