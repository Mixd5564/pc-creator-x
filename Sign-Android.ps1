param([string]$Editor='C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe')
$ErrorActionPreference='Stop'
$sdk=Join-Path (Split-Path $Editor) 'Data\PlaybackEngines\AndroidPlayer'
$env:JAVA_HOME=Join-Path $sdk 'OpenJDK'
$tools=Join-Path $sdk 'SDK\build-tools\36.0.0'
$key=Join-Path $PSScriptRoot 'Signing\pc-creator-x.p12'
$secret=Join-Path $PSScriptRoot 'Signing\release.dpapi'
$inputApk=Join-Path $PSScriptRoot 'Builds\PC-Creator-X-0.2.0.apk'
$outDir=Join-Path $PSScriptRoot 'Builds\Release'
$out=Join-Path $outDir 'pc-creator-x-0.2.0.apk'
if (!(Test-Path -LiteralPath $key) -or !(Test-Path -LiteralPath $secret)) {
    throw 'Missing original local release key. Do not generate a replacement for updates.'
}
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$password=Get-Content -LiteralPath $secret | ConvertTo-SecureString
try {
    $env:PCX_STORE_PASS=[System.Net.NetworkCredential]::new('', $password).Password
    & "$tools\apksigner.bat" sign --ks $key --ks-key-alias pcx --ks-pass env:PCX_STORE_PASS --out $out $inputApk
    if ($LASTEXITCODE) {throw 'Signing failed'}
} finally {
    Remove-Item Env:PCX_STORE_PASS -ErrorAction SilentlyContinue
    $password.Dispose()
}
& "$tools\apksigner.bat" verify --verbose --print-certs $out
if ($LASTEXITCODE) {throw 'APK verification failed'}
& "$tools\zipalign.exe" -c -P 16 4 $out
if ($LASTEXITCODE) {throw 'Alignment check failed'}
