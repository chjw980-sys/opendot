param([Parameter(Mandatory=$true)][string]$Msi,[Parameter(Mandatory=$true)][string]$IdentityJson,[Parameter(Mandatory=$true)][string]$Lab)
$ErrorActionPreference='Stop'
$meta=Get-Content -Raw -LiteralPath $IdentityJson | ConvertFrom-Json
if(!$meta.TestIdentity -or $meta.Folder -notmatch '^OpenDot QA [0-9a-f]{32}$' -or $meta.ProductCode -notmatch '^\{[0-9a-fA-F-]{36}\}$'){throw 'Use a distinct package built with -TestIdentity.'}
$Msi=(Resolve-Path -LiteralPath $Msi).Path
if($Msi -ne $meta.Output){throw 'MSI path does not match its identity record.'}
$folder=Join-Path $env:LOCALAPPDATA ("Programs/"+$meta.Folder)
$shortcut=Join-Path ([Environment]::GetFolderPath('Programs')) ($meta.Folder+'.lnk')
$null=New-Item -Force -Type Directory -Path $Lab
$Lab=(Resolve-Path $Lab).Path
if(Test-Path -LiteralPath $folder){throw 'Fixture destination already exists.'}
function RunMsi($options,$name){
    $log=Join-Path $Lab ($name+'.log')
    $argsLine="$options /qn /norestart /l*v `"$log`""
    $process=Start-Process msiexec.exe -ArgumentList $argsLine -Wait -PassThru -WindowStyle Hidden
    if($process.ExitCode -ne 0){throw "$name failed with $($process.ExitCode). See $log"}
}
$profile=Join-Path $Lab 'fixture-profile'
$null=New-Item -Force -ItemType Directory $profile
$memory=Join-Path $profile 'journal.xml'
[IO.File]::WriteAllText($memory,'<Journal><Items/><ChatProject>P1</ChatProject></Journal>')
$before=(Get-FileHash $memory).Hash
$installed=$false
try{
    RunMsi "/i `"$Msi`"" 'install'
    $installed=$true
    foreach($required in 'OpenDot.exe','installer-managed.txt','engine/opencode.exe','engine/LICENSE.txt','licenses/OFL.txt'){
        if(!(Test-Path -LiteralPath (Join-Path $folder $required))){throw "Missing installed file: $required"}
    }
    if(!(Test-Path -LiteralPath $shortcut)){throw 'Missing Start Menu shortcut'}
    $expected=(Get-FileHash (Join-Path $folder 'OpenDot.exe')).Hash
    $start=[Diagnostics.ProcessStartInfo]::new((Join-Path $folder 'OpenDot.exe'),'--portable-health')
    $start.UseShellExecute=$false
    $start.EnvironmentVariables['OPENDOT_HEALTH_DATA']=$profile
    $proc=[Diagnostics.Process]::Start($start)
    if(!$proc.WaitForExit(30000)){$proc.Kill();throw 'Installed app health timed out'}
    if($proc.ExitCode -ne 0){throw "Installed app health exited $($proc.ExitCode)"}
    $proc.Dispose()
    Remove-Item -LiteralPath (Join-Path $folder 'OpenDot.exe')
    RunMsi "/fp $($meta.ProductCode)" 'repair'
    if((Get-FileHash (Join-Path $folder 'OpenDot.exe')).Hash -ne $expected){throw 'Repair did not restore the executable'}
}finally{
    if($installed){RunMsi "/x $($meta.ProductCode)" 'uninstall'}
}
if((Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath $folder)){throw 'Installer-owned files remain after uninstall'}
if((Get-FileHash $memory).Hash -ne $before){throw 'Profile changed'}
'PASS per-user install, Start Menu, installed process health, missing EXE repair, uninstall and profile retention'
