# Google Play uchun imzolangan .aab yasaydi.
#
# Ishga tushirish (Unity yopiq bo'lishi kerak):
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\build_play.ps1
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\build_play.ps1 -VersionCode 2 -VersionName 1.1
#
# Birinchi marta upload keystore yaratiladi (Documents\NuriKeys). Uni va parolini yo'qotmang,
# zaxira nusxa saqlang: har bir yangi versiya shu kalit bilan imzolanadi.
# Parol faqat shu oynada so'raladi, hech qayerga yozilmaydi.

param(
    [int]$VersionCode = 1,
    [string]$VersionName = "1.0",
    [string]$Keystore = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) "NuriKeys\nuri-upload.keystore"),
    [string]$UnityEditor = "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor"
)

$ErrorActionPreference = 'Stop'
$env:PATH = "$env:SystemRoot\System32;$env:SystemRoot;" + $env:PATH
$project = Split-Path $PSScriptRoot -Parent
$unity = Join-Path $UnityEditor "Unity.exe"
$keytool = Join-Path $UnityEditor "Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
$alias = "nuri-upload"

if (Get-Process Unity -ErrorAction SilentlyContinue) {
    Write-Host "Unity ochiq. Avval Unity'ni yoping (File > Exit), keyin qayta ishga tushiring." -ForegroundColor Yellow
    exit 1
}

function Read-Secret([string]$prompt) {
    $sec = Read-Host $prompt -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
}

try {
    if (-not (Test-Path $Keystore)) {
        Write-Host "Upload keystore yo'q, yangisini yaratamiz: $Keystore" -ForegroundColor Cyan
        $p1 = Read-Secret "Yangi keystore paroli (kamida 6 belgi)"
        $p2 = Read-Secret "Parolni qayta kiriting"
        if ($p1 -ne $p2) { throw "Parollar mos kelmadi." }
        if ($p1.Length -lt 6) { throw "Parol kamida 6 belgi bo'lishi kerak." }
        New-Item -ItemType Directory -Force (Split-Path $Keystore) | Out-Null
        $env:NURI_KEYSTORE_PASS = $p1
        & $keytool -genkeypair -keystore $Keystore -storetype PKCS12 -alias $alias -keyalg RSA -keysize 2048 `
            -validity 10000 -dname "CN=IndieUz, O=IndieUz, C=UZ" `
            -storepass:env NURI_KEYSTORE_PASS -keypass:env NURI_KEYSTORE_PASS
        if ($LASTEXITCODE -ne 0) { throw "Keystore yaratilmadi." }
        Write-Host "Keystore yaratildi. Uni va parolini xavfsiz joyda zaxiralang!" -ForegroundColor Green
    } else {
        $env:NURI_KEYSTORE_PASS = Read-Secret "Keystore paroli"
        & $keytool -list -keystore $Keystore -storepass:env NURI_KEYSTORE_PASS -alias $alias *> $null
        if ($LASTEXITCODE -ne 0) { throw "Parol noto'g'ri yoki keystore'da '$alias' kaliti yo'q." }
    }

    $env:NURI_KEYSTORE = $Keystore
    $env:NURI_KEY_ALIAS = $alias
    $env:NURI_VERSION_CODE = "$VersionCode"
    $env:NURI_VERSION_NAME = $VersionName

    $log = Join-Path $project "Logs\play_batch.log"
    $resultLog = Join-Path $project "Logs\build_android.log"
    Remove-Item $resultLog -ErrorAction SilentlyContinue
    Write-Host "AAB build boshlandi (versiya $VersionName, kod $VersionCode). Bu 20-40 daqiqa olishi mumkin..." -ForegroundColor Cyan
    $unityArgs = "-batchmode -quit -projectPath `"$project`" -buildTarget Android " +
            "-executeMethod Platformer.EditorTools.AndroidBuild.BuildPlayBundle -logFile `"$log`""
    $proc = Start-Process $unity -ArgumentList $unityArgs -PassThru -WindowStyle Hidden
    $proc.WaitForExit()

    if (Test-Path $resultLog) { Get-Content $resultLog | Select-Object -First 15 }
    else { Write-Host "Natija logi yo'q, batafsil: $log" -ForegroundColor Yellow }
    Get-ChildItem (Join-Path $project "Build\Play") -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 3 Name, @{n='MB';e={[math]::Round($_.Length/1MB,1)}}, LastWriteTime
}
finally {
    Remove-Item Env:NURI_KEYSTORE_PASS -ErrorAction SilentlyContinue
}
