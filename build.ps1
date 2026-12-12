$ErrorActionPreference = "Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
    python ./tools/native_assets.py
    if ($LASTEXITCODE) {throw 'Asset generation failed. Install the Python playwright package and Microsoft Edge.'}
    & ./desktop/build.ps1
    & ./checks/native/verify.exe
    if ($LASTEXITCODE) {throw 'Tests failed.'}
    Write-Host 'Build complete. See release/ for your portable app.'
} finally {Pop-Location}
