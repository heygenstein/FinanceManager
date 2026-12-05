# Yerel çeviri sunucusunu kurar (bir kez çalıştırılır). Python 3.10+ gerekir.
# 1. tools/translator/.venv altında hafif bir Python ortamı kurar (ctranslate2 + sentencepiece).
# 2. Helsinki-NLP/opus-mt-tc-big-en-tr modelini Hugging Face'ten indirir ve CTranslate2 biçimine çevirir (int8, ~230 MB).
#    Dönüştürme için geçici olarak transformers + torch kurulur; iş bitince geçici ortam ve ham model silinir.
# Kullanım (repo kökünde):  .\tools\translator\setup.ps1
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$venv = Join-Path $here '.venv'
$model = Join-Path $here 'models\opus-mt-tc-big-en-tr'

if (-not (Test-Path (Join-Path $venv 'Scripts\python.exe'))) {
    Write-Host 'Python ortamı kuruluyor...'
    py -3 -m venv $venv
}
& (Join-Path $venv 'Scripts\python.exe') -m pip install --quiet --upgrade pip
& (Join-Path $venv 'Scripts\python.exe') -m pip install --quiet -r (Join-Path $here 'requirements.txt')

if (-not (Test-Path (Join-Path $model 'model.bin'))) {
    Write-Host 'Çeviri modeli indiriliyor ve dönüştürülüyor (bir kez, ~1 GB indirme)...'
    $build = Join-Path $here '.build'
    py -3 -m venv $build
    & (Join-Path $build 'Scripts\python.exe') -m pip install --quiet ctranslate2 'transformers>=4.40,<5' sentencepiece sacremoses torch
    $env:HF_HOME = Join-Path $build 'hf-cache'
    & (Join-Path $build 'Scripts\ct2-transformers-converter.exe') --model Helsinki-NLP/opus-mt-tc-big-en-tr `
        --output_dir $model --quantization int8 --copy_files source.spm target.spm
    if ($LASTEXITCODE -ne 0) { throw 'Model dönüştürülemedi.' }
    Remove-Item -Recurse -Force $build
}

Write-Host 'Hazır. Sunucu start.ps1 ile birlikte başlar.'
