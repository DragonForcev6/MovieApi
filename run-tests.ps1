<#
  Kör alla tester för MovieApi:
    1. Enhetstester (xUnit)  - behöver ingen databas
    2. Postman-tester (Newman) mot ett riktigt körande API - behöver MySQL

  Användning (från mappen MovieApiHa):
    .\run-tests.ps1                 # kör allt
    .\run-tests.ps1 -SkipPostman    # bara enhetstester

  Postman-testerna kräver Node.js (för "npx newman"): https://nodejs.org
#>
param(
    [switch]$SkipPostman
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$BaseUrl = 'http://localhost:5224'
$failed = $false

# ---------------------------------------------------------------
# 1. Enhetstester
# ---------------------------------------------------------------
Write-Host "`n=== 1/2 Enhetstester ===" -ForegroundColor Cyan

dotnet test MovieApi.slnx --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "Enhetstesterna misslyckades." -ForegroundColor Red
    $failed = $true
}

if ($SkipPostman) {
    if ($failed) { exit 1 } else { exit 0 }
}

# ---------------------------------------------------------------
# 2. Postman-tester (Newman)
# ---------------------------------------------------------------
Write-Host "`n=== 2/2 Postman-tester ===" -ForegroundColor Cyan

if (-not (Get-Command npx -ErrorAction SilentlyContinue)) {
    Write-Host "Hittar inte 'npx'. Installera Node.js (https://nodejs.org) för att köra Postman-testerna." -ForegroundColor Yellow
    Write-Host "Postman-testerna hoppades över." -ForegroundColor Yellow
    if ($failed) { exit 1 } else { exit 0 }
}

function Test-ApiRunning {
    try {
        Invoke-WebRequest "$BaseUrl/" -UseBasicParsing -TimeoutSec 2 | Out-Null
        return $true
    } catch {
        return $false
    }
}

$apiProcess = $null

if (Test-ApiRunning) {
    Write-Host "API:et kör redan på $BaseUrl - använder det."
} else {
    Write-Host "Startar API:et..."

    dotnet build MovieApi --nologo -v q
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Kunde inte bygga API:et." -ForegroundColor Red
        exit 1
    }

    $binDir = Join-Path $PSScriptRoot 'MovieApi\bin\Debug\net10.0'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'

    $apiProcess = Start-Process dotnet `
        -ArgumentList 'MovieApi.dll', '--urls', $BaseUrl `
        -WorkingDirectory $binDir `
        -PassThru -NoNewWindow `
        -RedirectStandardOutput (Join-Path $env:TEMP 'movieapi-test.log') `
        -RedirectStandardError (Join-Path $env:TEMP 'movieapi-test-err.log')

    # Vänta tills API:et svarar (max 30 sekunder)
    $started = $false
    for ($i = 0; $i -lt 30; $i++) {
        if (Test-ApiRunning) { $started = $true; break }
        Start-Sleep -Seconds 1
    }

    if (-not $started) {
        Write-Host "API:et startade inte. Logg: $env:TEMP\movieapi-test.log" -ForegroundColor Red
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
        exit 1
    }
}

try {
    # Kolla att databasen går att nå innan vi kör testerna
    try {
        Invoke-WebRequest "$BaseUrl/api/health/db" -UseBasicParsing | Out-Null
    } catch {
        Write-Host "API:et når inte databasen. Är MySQL (Docker) igång?" -ForegroundColor Red
        exit 1
    }

    # Bara mappen "Senarios" körs. "Base Request" använder fasta ID:n
    # och skulle kunna ändra/radera riktiga filmer i din databas.
    # testPassword är tomt i den exporterade miljöfilen, så vi sätter det här.
    npx --yes newman run MovieApi/Postman/MovieApi.postman_collection.json `
        -e MovieApi/Postman/MovieApiEnv.postman_environment.json `
        --env-var "Base_URL=$BaseUrl" `
        --env-var "testPassword=TestLosenord123!" `
        --folder "Senarios" `
        --timeout-request 10000

    if ($LASTEXITCODE -ne 0) {
        Write-Host "Postman-testerna misslyckades." -ForegroundColor Red
        $failed = $true
    }
}
finally {
    if ($apiProcess) {
        Write-Host "Stänger av API:et..."
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
    }
}

if ($failed) {
    Write-Host "`nNågra tester misslyckades." -ForegroundColor Red
    exit 1
}

Write-Host "`nAlla tester gick igenom!" -ForegroundColor Green
exit 0
