$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path "$framework\csc.exe")) { $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$references = @('WPF\PresentationFramework.dll','WPF\PresentationCore.dll','WPF\WindowsBase.dll','System.Xaml.dll','System.Windows.Forms.dll','System.Drawing.dll','System.Xml.dll','System.Security.dll','System.Net.Http.dll','System.Web.Extensions.dll') | ForEach-Object { "/reference:$(Join-Path $framework $_)" }
Push-Location (Join-Path $PSScriptRoot 'source')
$fontBundle = [IO.Path]::GetTempFileName()
try {
    $writer = [Resources.ResourceWriter]::new($fontBundle)
    try {
        foreach ($file in Get-ChildItem fonts -File) {
            $writer.AddResource("fonts/" + $file.Name.ToLowerInvariant(), [IO.File]::OpenRead($file.FullName), $true)
        }
    } finally { $writer.Dispose() }
    $artwork = Get-ChildItem art/*.png | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
    & "$framework\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:art/opendot.ico /optimize+ "/out:$PSScriptRoot\OpenDot.exe" @references @artwork "/resource:$fontBundle,OpenDot.g.resources" /resource:Theme.xaml,Theme.xaml /resource:Workspace.xaml,Workspace.xaml /resource:Companion.xaml,Companion.xaml Core.cs ApiProfile.cs Desktop.cs HistoryTools.cs CompanionPanel.cs OpenCode.cs Program.cs Smoke.cs
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $LASTEXITCODE" }
} finally { [IO.File]::Delete($fontBundle); Pop-Location }


