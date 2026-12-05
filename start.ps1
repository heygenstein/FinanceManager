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

# Yerel çeviri sunucusu (yabancı haberler için). Kurulu değilse uygulama yine çalışır; haberler İngilizce kalır.
$translatorDir = Join-Path $root 'tools\translator'
$translatorPython = Join-Path $translatorDir '.venv\Scripts\python.exe'
$translator = $null
$translatorRunning = $false
try { Invoke-WebRequest -UseBasicParsing 'http://127.0.0.1:5057/health' -TimeoutSec 1 | Out-Null; $translatorRunning = $true } catch { }
if ($translatorRunning) {
    Write-Host 'Çeviri sunucusu zaten çalışıyor.'
} elseif ((Test-Path $translatorPython) -and (Test-Path (Join-Path $translatorDir 'models\opus-mt-tc-big-en-tr\model.bin'))) {
    Write-Host 'Çeviri sunucusu başlatılıyor...'
    $translator = Start-Process -FilePath $translatorPython -ArgumentList 'server.py' -WorkingDirectory $translatorDir -WindowStyle Hidden -PassThru
} else {
    Write-Host 'Çeviri sunucusu kurulu değil; yabancı haberler İngilizce görünecek. Kurmak için: .\tools\translator\setup.ps1'
}

Write-Host 'API başlatılıyor: http://localhost:5104  (durdurmak için Ctrl+C)'
try {
    dotnet run --project (Join-Path $root 'src\FinanceManager.Api') --launch-profile http
} finally {
    # Bu betiğin başlattığı çeviri sunucusunu alt süreçleriyle birlikte kapat (venv python'u gerçek python'u alt süreç olarak başlatır).
    if ($translator) { taskkill /PID $translator.Id /T /F | Out-Null }
}
