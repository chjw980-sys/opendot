[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$AppExe,
    [Parameter(Mandatory)][string]$OutputParent,
    [Parameter(Mandatory,ParameterSetName="CertificateStore")][string]$SignerThumbprint,
    [Parameter(Mandatory,ParameterSetName="CertificateObject")][Security.Cryptography.X509Certificates.X509Certificate2]$SigningCertificate,
    [Parameter(Mandatory)][ValidateLength(1,2048)][string]$Notes
)

$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $AppExe).Path
$identity = [Reflection.AssemblyName]::GetAssemblyName($exe)
if ($identity.Name -ne 'OpenDot') { throw 'Select the built OpenDot.exe.' }
if ($PSCmdlet.ParameterSetName -eq "CertificateStore") {
if ($SignerThumbprint -notmatch '^[0-9a-fA-F]{40}$') { throw 'Supply the exact certificate thumbprint.' }
$cert = Get-Item -LiteralPath "Cert:\CurrentUser\My\$SignerThumbprint"
} else { $cert = $SigningCertificate }
if (!$cert.HasPrivateKey -or (Get-Date) -lt $cert.NotBefore -or (Get-Date) -gt $cert.NotAfter) { throw 'A valid signing certificate with an accessible RSA private key is required.' }
$key = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
if (!$key -or $key.KeySize -lt 2048) { throw 'RSA 2048 bits or stronger is required.' }
$stage = $null
try {
    $parent = (New-Item -ItemType Directory -Force -Path $OutputParent).FullName
    $version = $identity.Version.ToString()
    $dest = Join-Path $parent $version
    if (Test-Path -LiteralPath $dest) { throw 'This version already exists. No files were changed.' }
    $stage = [IO.Directory]::CreateDirectory((Join-Path $parent ([Guid]::NewGuid().ToString('N')))).FullName
    $payload = Join-Path $stage 'OpenDot.exe'
    Copy-Item -LiteralPath $exe -Destination $payload
    $manifest = [ordered]@{ Product='OpenDot'; Platform='windows-x64-portable'; File='OpenDot.exe'; Version=$version; Sha256=(Get-FileHash -LiteralPath $payload).Hash; Notes=$Notes }
    $bytes = [Text.Encoding]::UTF8.GetBytes(($manifest | ConvertTo-Json -Compress))
    $signature = $key.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    if (!$key.VerifyData($bytes,$signature,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)) { throw 'Manifest signature verification failed.' }
    [IO.File]::WriteAllBytes((Join-Path $stage 'manifest.json'),$bytes)
    [IO.File]::WriteAllBytes((Join-Path $stage 'manifest.sig'),$signature)
    $public = $key.ExportParameters($false)
    $xml = '<RSAKeyValue><Modulus>'+[Convert]::ToBase64String($public.Modulus)+'</Modulus><Exponent>'+[Convert]::ToBase64String($public.Exponent)+'</Exponent></RSAKeyValue>'
    [IO.File]::WriteAllText((Join-Path $stage 'public-key.xml'),$xml)
    [IO.Directory]::Move($stage,$dest)
    Write-Output $dest
} finally {
    $key.Dispose()
    if ($stage -and (Test-Path -LiteralPath $stage)) {
        foreach ($name in 'OpenDot.exe','manifest.json','manifest.sig','public-key.xml') {
            $temporary = Join-Path $stage $name
            if (Test-Path -LiteralPath $temporary) { [IO.File]::Delete($temporary) }
        }
        [IO.Directory]::Delete($stage)
    }
}

