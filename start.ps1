# FinanceManager'ı başlatır: arayüzü derler, API'yi çalıştırır ve tarayıcıyı açar.
# Kullanım (repo kökünde):  .\start.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$client = Join-Path $root 'src\FinanceManager.Client'

if (-not (Test-Path (Join-Path $client 'node_modules'))) {
    Write-Host 'Arayüz bağımlılıkları kuruluyor (ilk çalıştırma)...'
    npm ci --prefix $client
}

Write-Host 'Arayüz derleniyor...'
npm run build --prefix $client
if ($LASTEXITCODE -ne 0) { throw 'Arayüz derlenemedi.' }

# API hazır olunca tarayıcıyı aç (arka planda bekler).
Start-Job -ScriptBlock {
    for ($i = 0; $i -lt 60; $i++) {
        try { Invoke-WebRequest -UseBasicParsing 'http://localhost:5104/api/categories' -TimeoutSec 2 | Out-Null; break }
        catch { Start-Sleep -Seconds 1 }
    }
    Start-Process 'http://localhost:5104'
} | Out-Null

Write-Host 'API başlatılıyor: http://localhost:5104  (durdurmak için Ctrl+C)'
dotnet run --project (Join-Path $root 'src\FinanceManager.Api') --launch-profile http
