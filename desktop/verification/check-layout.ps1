param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$app=[Windows.Application]::new()
$app.ShutdownMode='OnExplicitShutdown'
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../OpenDot.exe"))
$flags=[Reflection.BindingFlags]'Public,NonPublic,Instance'
$type=$assembly.GetType('OpenDot.Desktop')
$capture=$assembly.GetType('OpenDot.Smoke').GetMethod('Capture',[Reflection.BindingFlags]'Static,NonPublic')
$null=New-Item -ItemType Directory -Force -Path $Output
$root=(Resolve-Path $Output).Path
[IO.File]::WriteAllText([IO.Path]::Combine($root,'language.txt'),'en')
$env:OPENDOT_OPENCODE_EXE=[IO.Path]::GetFullPath([IO.Path]::Combine($PSScriptRoot,"../engine/opencode.exe"))
$d=$type.GetConstructors($flags)[0].Invoke(@($app,[IO.Path]::Combine($root,'journal.xml')))
$ws=$type.GetField('Workspace',$flags).GetValue($d)
function Click($button){$button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))}
try{
 $type.GetMethod('Start',$flags).Invoke($d,@($false))
 foreach($size in @(780,530)){
   $ws.Width=$size;$ws.UpdateLayout()
   foreach($name in 'Quiet','MoreTools','HistoryTools','ApiSettings','ShowOrb','Quit','ChatButton'){
     $control=$ws.FindName($name);if($size -lt 680 -and $name -in @("Quiet","Quit")){if($control.IsVisible){throw "Expected overflow"};continue};$point=$control.TranslatePoint([Windows.Point]::new(0,0),$ws)
     if($point.X -lt 0 -or $point.X+$control.ActualWidth -gt $ws.ActualWidth -or $control.ActualWidth -lt 10){throw "Control clipped: $name at $size"}
     if($control.Content -match '[가-힣]'){throw "Untranslated action $name"}
   }
   $capture.Invoke($null,@($ws,[IO.Path]::Combine($root,"home-en-$size.png")))
 }
 $inspect=[action]{
    $dialog=@($app.Windows | Where-Object Title -eq 'Agent designer')[0]
    if(!$dialog){return}
    try{
      $dialog.UpdateLayout()
      $capture.Invoke($null,@($dialog.psobject.BaseObject,[IO.Path]::Combine($root,'agent-designer-en.png')))
      $content=$dialog.Content.Content.Children
      $buttons=@($content | Where-Object {$_ -is [Windows.Controls.Button]})
      if($buttons[0].IsEnabled -or $buttons[-1].IsEnabled){$script:designFailure='Empty form allows submission'}
    }finally{$dialog.Close()}
 }
 [void]$ws.Dispatcher.BeginInvoke($inspect)
 $type.GetMethod('FactoryEditor',$flags).Invoke($d,@($ws,$null,[action]{}))
 if($script:designFailure){throw $script:designFailure}
 Click $ws.FindName('ChatButton')
 $ws.FindName('ChatInput').Text='사용자가 입력한 한글'
 if($ws.FindName('ChatInput').Text -ne '사용자가 입력한 한글'){throw 'Input changed'}
 $orb=$type.GetField('Orb',$flags).GetValue($d)
 Click $orb.FindName('Planet')
 $panel=$type.GetField('Panel',$flags).GetValue($d)
 $capture.Invoke($null,@($panel,[IO.Path]::Combine($root,'companion-en.png')))
 'PASS English actions, window widths 530 and 780, unchanged user input, companion layout'
}finally{$type.GetMethod('Exit',$flags).Invoke($d,@())}





