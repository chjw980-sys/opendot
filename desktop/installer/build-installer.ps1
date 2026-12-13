param(
    [Parameter(Mandatory=$true)][string]$WixBin,
    [Parameter(Mandatory=$true)][string]$Output,
    [switch]$TestIdentity
)
$ErrorActionPreference='Stop'
$desktop=(Resolve-Path "$PSScriptRoot/..").Path
$version=[Reflection.AssemblyName]::GetAssemblyName("$desktop/OpenDot.exe").Version.ToString(3)
$outPath=[IO.Path]::GetFullPath($Output)
$build=Join-Path ([IO.Path]::GetTempPath()) ("OpenDot-msi-"+[guid]::NewGuid().ToString("N"))
$null=New-Item -ItemType Directory -Path $build
$null=New-Item -Force -ItemType Directory -Path ([IO.Path]::GetDirectoryName($outPath))
$ids=@('80B8E9AC-758E-41FF-B0AC-551A749CC31C','027726FF-74E1-4691-B9EF-1BA717580D0A','43EA3CCA-3204-4427-8F28-6A402A47DFB2','7247E2FE-50C8-4AC2-9A3D-386DE69D6D1B','4E2644BC-EA01-47AA-85EB-D82B123A99BE')
$folder='OpenDot White'
$name='OpenDot White'
if($TestIdentity){
    $ids=1..5 | ForEach-Object {[guid]::NewGuid().ToString()}
    $folder='OpenDot QA '+[guid]::NewGuid().ToString('N')
    $name=$folder
}
# A package rebuilt at the same product version retains its product identity.
$hash=[Security.Cryptography.SHA256]::Create()
try{$digest=$hash.ComputeHash([Text.Encoding]::UTF8.GetBytes("OpenDot "+$ids[0]+" "+$version))}
finally{$hash.Dispose()}
$product=[guid]::new([byte[]]$digest[0..15]).ToString('B')
& "$WixBin/candle.exe" -nologo -arch x64 "-dDesktop=$desktop" "-dVersion=$version" "-dProductCode=$product" "-dUpgradeCode=$($ids[0])" "-dName=$name" "-dFolder=$folder" "-dAppGuid=$($ids[1])" "-dEngineGuid=$($ids[2])" "-dLicenseGuid=$($ids[3])" "-dShortcutGuid=$($ids[4])" -out "$build/OpenDot.wixobj" "$PSScriptRoot/OpenDot.wxs"
if($LASTEXITCODE -ne 0){throw "WiX compilation failed: $LASTEXITCODE"}
& "$WixBin/light.exe" -nologo -sval -spdb -out "$build/OpenDot.msi" "$build/OpenDot.wixobj"
if($LASTEXITCODE -ne 0){throw "WiX linking failed: $LASTEXITCODE"}
Copy-Item -LiteralPath "$build/OpenDot.msi" -Destination $outPath
[pscustomobject]@{Output=$outPath;ProductCode=$product;Folder=$folder;Version=$version;TestIdentity=[bool]$TestIdentity}
