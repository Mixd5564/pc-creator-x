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
$apk = Join-Path $PSScriptRoot 'Builds\PC-Creator-X-0.8.0.apk'
if ($Release) {
    & "$PSScriptRoot\Sign-Android.ps1" -Editor $Editor
    $apk=Join-Path $PSScriptRoot 'Builds\Release\pc-creator-x-0.8.0.apk'
}
function Get-VerifiedApkSigner([string]$Path) {
    $result = & "$tools\apksigner.bat" verify --verbose --print-certs $Path
    if ($LASTEXITCODE -or !($result -match '^Verified using v2 scheme .*: true$')) {throw "APK v2 verification failed for $Path"}
    $signer = $result -match '^Signer #1 certificate SHA-256 digest: '
    if (!$signer) {throw "Missing signing certificate for $Path"}
    Write-Host "APK v2 verified. $signer"
    return $signer[0]
}
$signer = Get-VerifiedApkSigner $apk
$previous = Join-Path $PSScriptRoot 'Builds\PC-Creator-X-0.7.0.apk'
if (!(Test-Path -LiteralPath $previous)) { $previous = Join-Path $PSScriptRoot 'Builds\PC-Creator-X-0.6.0.apk' }
if (!$Release -and (Test-Path -LiteralPath $previous)) {
    if ($signer -ne (Get-VerifiedApkSigner $previous)) {throw "Signing certificate changed since $previous"}
}
$manifest = & "$tools\aapt.exe" dump badging $apk
if ($LASTEXITCODE -or !($manifest -match "^package: name='com\.pccreatormobile\.pccreatorx' versionCode='8' versionName='0\.8\.0'")) {
    throw 'Unexpected Android package name or version'
}
$manifest | Select-String "^package:|^native-code:|^sdkVersion:|^application-label:"
Get-FileHash -LiteralPath $apk -Algorithm SHA256 | Format-List Path,Hash
