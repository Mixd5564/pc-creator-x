param([string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe',
      [switch]$Release)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$log = Join-Path $PSScriptRoot 'Logs\android-build.log'
New-Item -ItemType Directory -Force -Path Logs | Out-Null
if (Test-Path -LiteralPath 'Temp\UnityLockfile') {throw 'Закройте проект в Unity перед запуском сборки из консоли.'}
$argsUnity = "-batchmode -quit -projectPath `"$PSScriptRoot`" -buildTarget Android -executeMethod Factory.Android -logFile `"$log`""
$proc = Start-Process -FilePath $Editor -ArgumentList $argsUnity -WindowStyle Hidden -PassThru -Wait
if ($proc.ExitCode -ne 0) {
    Select-String -Path $log -Pattern 'error CS|Exception|BuildFailed|FAILURE:|TEST FAILED' | Select-Object -Last 12
    throw "Сборка не завершена. Журнал $log"
}
Select-String -Path $log -Pattern 'PASS rules|APK verified by Unity'
$sdk = Join-Path (Split-Path $Editor) 'Data\PlaybackEngines\AndroidPlayer'
$env:JAVA_HOME = Join-Path $sdk 'OpenJDK'
$tools = Join-Path $sdk 'SDK\build-tools\36.0.0'
$apk = Join-Path $PSScriptRoot 'Builds\PC-Creator-X-0.2.0.apk'
if ($Release) {
    & "$PSScriptRoot\Sign-Android.ps1" -Editor $Editor
    $apk=Join-Path $PSScriptRoot 'Builds\Release\pc-creator-x-0.2.0.apk'
}
& "$tools\apksigner.bat" verify --verbose $apk
if ($LASTEXITCODE) {throw 'Подпись APK не прошла проверку'}
& "$tools\aapt.exe" dump badging $apk | Select-String "^package:|^native-code:|^sdkVersion:|^application-label:"
if ($LASTEXITCODE) {throw 'Ошибка чтения манифеста'}
Get-FileHash -LiteralPath $apk -Algorithm SHA256 | Format-List Path,Hash
