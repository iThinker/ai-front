param([string]$Destination)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dotnetPath = if ($env:AIFRONT_DOTNET) { $env:AIFRONT_DOTNET } else { 'dotnet' }
if (-not $Destination) { $Destination = Join-Path $root '.local/unity-aifront-libraries' }
& $dotnetPath build "$root/src/AIFront.Providers.Cli/AIFront.Providers.Cli.csproj" -c Release -f netstandard2.1 --nologo -v:q
if ($LASTEXITCODE -ne 0) { throw 'Portable library build failed.' }
python "$PSScriptRoot/stage-unity-libraries.py" $root $Destination
if ($LASTEXITCODE -ne 0) { throw 'Portable library staging failed.' }
