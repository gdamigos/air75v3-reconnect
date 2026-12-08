# Builds Air75Reconnect.exe into .\dist
#   .\build.ps1                  # needs the .NET 8 Desktop Runtime on the target PC
#   .\build.ps1 -SelfContained   # bundles the runtime (bigger, runs anywhere)
param([switch]$SelfContained)
$ErrorActionPreference = 'Stop'
$sc = if ($SelfContained) { 'true' } else { 'false' }
dotnet publish (Join-Path $PSScriptRoot 'Air75Reconnect\Air75Reconnect.csproj') `
  -c Release --self-contained $sc -p:IncludeNativeLibrariesForSelfExtract=true `
  -o (Join-Path $PSScriptRoot 'dist')
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Write-Host "Built dist\Air75Reconnect.exe" -ForegroundColor Green
