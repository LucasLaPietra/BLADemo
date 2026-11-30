$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$publishDirectory = Join-Path $projectRoot 'artifacts/publish'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:SeedDemo = 'true'
$server = $null
$frontend = $null
function Start-Api {
    Start-Process dotnet -ArgumentList 'RecipeBook.Api.dll --urls http://localhost:5080' -WorkingDirectory $publishDirectory -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $projectRoot 'artifacts/smoke-api.log') -RedirectStandardError (Join-Path $projectRoot 'artifacts/smoke-api-error.log')
}
function Wait-Url([string] $url) {
    for ($attempt = 0; $attempt -lt 80; $attempt++) {
        try { return Invoke-WebRequest $url -UseBasicParsing } catch { Start-Sleep -Milliseconds 250 }
    }
    throw "Server did not respond: $url"
}
try {
    $server = Start-Api
    $null = Wait-Url 'http://localhost:5080/api/recipes'
    $page = Invoke-WebRequest 'http://localhost:5080/' -UseBasicParsing
    if ($page.Content -notmatch '<app-root>') { throw 'Published Angular page missing' }
    $about = Invoke-WebRequest 'http://localhost:5080/about' -UseBasicParsing
    if ($about.Content -notmatch 'server-rendered') { throw 'MVC page missing' }
    $csrf = Invoke-RestMethod 'http://localhost:5080/api/auth/csrf' -SessionVariable session
    $headers = @{ 'X-XSRF-TOKEN' = $csrf.token }
    $account = @{ name = 'Smoke Test Cook'; email = "smoke-$([Guid]::NewGuid().ToString('N'))@example.com"; password = 'SmokePassword123!' }
    $user = Invoke-RestMethod 'http://localhost:5080/api/auth/register' -Method Post -Body ($account | ConvertTo-Json) -ContentType 'application/json' -WebSession $session -Headers $headers
    $login = Invoke-RestMethod 'http://localhost:5080/api/auth/login' -Method Post -Body ($account | ConvertTo-Json) -ContentType 'application/json' -WebSession $session -Headers $headers
    if ($user.id -ne $login.id) { throw 'Registered user could not log in' }
    Stop-Process -Id $server.Id
    $server.WaitForExit()
    $server = Start-Api
    $null = Wait-Url 'http://localhost:5080/api/recipes'
    $me = Invoke-RestMethod 'http://localhost:5080/api/auth/me' -WebSession $session
    if ($me.id -ne $user.id) { throw 'User or authenticated session did not survive restart' }
    $frontend = Start-Process node -ArgumentList 'node_modules/@angular/cli/bin/ng.js serve --proxy-config proxy.conf.json --host localhost --port 4200' -WorkingDirectory (Join-Path $projectRoot 'frontend') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $projectRoot 'artifacts/smoke-frontend.log') -RedirectStandardError (Join-Path $projectRoot 'artifacts/smoke-frontend-error.log')
    $null = Wait-Url 'http://localhost:4200'
    $recipes = Invoke-RestMethod 'http://localhost:4200/api/recipes'
    if ($recipes.Count -lt 6 -or -not $recipes[0].title) { throw 'Angular development proxy did not return API data' }
    Write-Host 'PASS: published Angular, MVC view, persisted registration/login across restart, and Angular development proxy.'
} finally {
    if ($frontend -and -not $frontend.HasExited) { Stop-Process -Id $frontend.Id }
    if ($server -and -not $server.HasExited) { Stop-Process -Id $server.Id }
}
