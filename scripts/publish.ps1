$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$publishDirectory = Join-Path $projectRoot 'artifacts/publish'
$npm = if ($IsLinux -or $IsMacOS) { 'npm' } else { 'npm.cmd' }
Push-Location (Join-Path $projectRoot 'frontend')
try {
    & $npm ci --no-audit --no-fund
    if ($LASTEXITCODE -ne 0) { throw 'npm ci failed' }
    & $npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Angular build failed' }
} finally { Pop-Location }
dotnet publish (Join-Path $projectRoot 'src/RecipeBook.Api') -c Release -o $publishDirectory
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
$webRoot = Join-Path $publishDirectory 'wwwroot'
New-Item -ItemType Directory -Path $webRoot -Force | Out-Null
Copy-Item -Path (Join-Path $projectRoot 'frontend/dist/recipe-book/browser/*') -Destination $webRoot -Recurse -Force
Write-Host "Published to $publishDirectory. See README.md for demo and production launch settings."
