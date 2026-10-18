$ErrorActionPreference = "Stop"
$ErrorActionPreference = "Stop"
$KeySize = 3072
$OutputDirectory = Join-Path $PSScriptRoot "..\secrets"

if ($KeySize -notin 2048, 3072) {
    throw "KeySize must be 2048 or 3072."
}

$projectPath = Join-Path $PSScriptRoot "..\tools\AuthKeyGen\AuthKeyGen.csproj"
& dotnet run --project $projectPath -- $KeySize $OutputDirectory
if ($LASTEXITCODE -ne 0) {
    throw "RSA key generation failed with exit code $LASTEXITCODE."
}
