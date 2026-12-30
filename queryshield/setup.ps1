# Restore and verify this candidate. No database connection.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed: $args" } }
Run-Dotnet restore QueryShield.sln
Run-Dotnet build QueryShield.sln --no-restore
Run-Dotnet test QueryShield.sln --no-build
Write-Host 'Backend checks completed. See README for frontend setup.'
