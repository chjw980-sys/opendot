$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$applicationPath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../OpenDot.exe'))
$assembly=[Reflection.Assembly]::LoadFrom($applicationPath)
$type=$assembly.GetType('OpenDot.Desktop')
$flags=[Reflection.BindingFlags]'Instance,NonPublic,Public'
$app=[Windows.Application]::new()
$app.ShutdownMode='OnExplicitShutdown'
$env:OPENDOT_OPENCODE_EXE=[IO.Path]::Combine([IO.Path]::GetDirectoryName($applicationPath),'engine','opencode.exe')
$d=$type.GetConstructors($flags)[0].Invoke(@($app,[IO.Path]::Combine($env:OPENDOT_TEST_DIR,'journal.xml')))
function Field($name){$type.GetField($name,$flags).GetValue($d)}
function Click($button){$button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))}
function Pump($ms){
 $frame=[Windows.Threading.DispatcherFrame]::new();$timer=[Windows.Threading.DispatcherTimer]::new()
 $timer.Interval=[TimeSpan]::FromMilliseconds($ms);$timer.add_Tick({$timer.Stop();$frame.Continue=$false});$timer.Start();[Windows.Threading.Dispatcher]::PushFrame($frame)
}
$ws=Field Workspace
$data=Field Data
$data.ChatProject=$env:OPENDOT_TEST_PROJECT
try{
 $type.GetMethod('Start',$flags).Invoke($d,@($false))
 $settingsCheck=[action]{
   $dialog=@($app.Windows | Where-Object Title -eq 'OpenDot 설정')[0]
   try {
     $fields=@($dialog.Content.Children | Where-Object {$_ -is [Windows.Controls.TextBox]})
     $key=@($dialog.Content.Children | Where-Object {$_ -is [Windows.Controls.PasswordBox]})[0]
     $button=@($dialog.Content.Children | Where-Object {$_ -is [Windows.Controls.Button]})[0]
     $status=@($dialog.Content.Children | Where-Object {$_ -is [Windows.Controls.TextBlock]})[-1]
     if($fields[0].Text -ne $env:OPENAI_BASE_URL -or $fields[1].Text -ne 'local' -or $key.Password -ne 'fixture'){throw 'Detection failed'}
     $file=Join-Path $env:OPENDOT_TEST_DIR 'api-profile.bin'
     foreach($candidate in @('wrong','fixture','wrong')){
       $key.Password=$candidate
       Click $button
       $timer=[Diagnostics.Stopwatch]::StartNew()
       while(!$button.IsEnabled -and $timer.Elapsed.TotalSeconds -lt 30){Pump 40}
       if($candidate -eq 'wrong' -and $status.Text -notmatch '401'){throw "Expected 401: $($status.Text)"}
       if($candidate -eq 'fixture' -and (!(Test-Path $file) -or $status.Text -notmatch '연결됐어요')){throw "Save failed: $($status.Text)"}
     }
     $key.Password='fixture'
     $testLink=@($dialog.Content.Children | Where-Object {$_ -is [Windows.Controls.Button] -and $_.Content -eq 'OpenCode 연결 점검'})[0]
     Click $testLink
     $timer.Restart()
     while(!$testLink.IsEnabled -and $timer.Elapsed.TotalSeconds -lt 93){Pump 60}
     if($status.Text -notmatch '같은 세션'){throw "Engine site check failed: $($status.Text)"}
     if($data.EngineSession -or $data.Items.Count){throw 'Site check modified the user conversation'}
     if([Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($file)).Contains('fixture')){throw 'Key stored in plaintext'}
   }catch{$script:settingsFailure=$_}finally{$dialog.Close()}
 }
 [void]$ws.Dispatcher.BeginInvoke($settingsCheck)
 Click $ws.FindName('ApiSettings')
 if($script:settingsFailure){throw $script:settingsFailure}
 Write-Output 'PASS settings engine preflight with two turns and no change to user chat'
 Write-Output 'PASS API settings detection, authentication failure, encrypted save and retained valid profile'
 foreach($turn in 1,2){
 $ws.FindName('ChatInput').Text=if($turn -eq 1){'연결을 확인해 줘.'}else{'같은 대화인지 한 번 더 확인해 줘.'}
 [void]$ws.Dispatcher.BeginInvoke([action]{Click $ws.FindName('SendChat')})
 Pump 50
 $clock=[Diagnostics.Stopwatch]::StartNew()
 while((Field sending) -and $clock.Elapsed.TotalSeconds -lt 50){Pump 80}
 $row=$data.Items[0]
 if($row.State -ne 'done'){throw "Unexpected state $($row.State) $($row.Body)"}
 $expect=if($turn -eq 1){'첫 번째 확인'}else{'두 번째 확인'}
 if($row.Body -ne $expect){throw "Unexpected response $($row.Body)"}
 if(!$data.EngineSession){throw 'No real OpenCode session id'}
 if($turn -eq 1){$first=$data.EngineSession}else{if($first -ne $data.EngineSession){throw 'Session changed'}}
 Write-Output "PASS OpenCode UI turn $turn"
 }
 $image=[IO.Path]::Combine($env:OPENDOT_TEST_DIR,'opencode-chat.png')
 $assembly.GetType('OpenDot.Smoke').GetMethod('Capture',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@($ws,$image))
 $ws.Close()
 $orb=Field Orb
 Click $orb.FindName('Planet')
 $panel=Field Panel
 $smoke=$assembly.GetType('OpenDot.Smoke')
 $miniAction=$smoke.GetMethod('Mini',[Reflection.BindingFlags]'Static,NonPublic')
 $miniAction.Invoke($null,@($d,'메시지 쓰기'))
 $entry=Field miniInput;$entry.Text='컴패니언에서 이어 쓰기'
 [void]$ws.Dispatcher.BeginInvoke([action]{Click (Field miniSend)});Pump 50
 $clock=[Diagnostics.Stopwatch]::StartNew();while((Field sending) -and $clock.Elapsed.TotalSeconds -lt 45){Pump 80}
 if($ws.IsVisible -or !$panel.IsVisible -or $panel.ActualWidth -ne 464 -or $data.Items[0].Body -ne '두 번째 확인' -or $data.EngineSession -ne $first){throw 'Quick reply failed'}
 $smoke.GetMethod('Capture',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@($panel,[IO.Path]::Combine($env:OPENDOT_TEST_DIR,'mini-chat.png')))
 Write-Output 'PASS floating companion sends and receives with workspace hidden'
 $entry.Text='LOCAL_FAILURE'
 [void]$ws.Dispatcher.BeginInvoke([action]{Click (Field miniSend)});Pump 50
 $clock.Restart();while((Field sending) -and $clock.Elapsed.TotalSeconds -lt 45){Pump 80}
 if($data.Items[0].State -ne 'failed'){throw 'Provider error did not reach error UI'}
 Write-Output 'PASS provider failure shown separately from completion'
 $ws.Show()
 $ws.FindName('ChatInput').Text='LOCAL_WAIT'
 [void]$ws.Dispatcher.BeginInvoke([action]{Click $ws.FindName('SendChat')});Pump 500
 if(!(Field sending)){throw 'Missing active request'}
 Click $ws.FindName('CancelChat')
 $clock.Restart();while((Field sending) -and $clock.Elapsed.TotalSeconds -lt 12){Pump 80}
 if((Field sending) -or $data.Items[0].State -ne 'interrupted'){throw 'Cancellation failed'}
 Write-Output 'PASS in-flight request cancellation'
 $external=@()
 foreach($i in 1,2,3){
   $data.EngineSession=$null;$data.ChatThread=$null
   $ws.FindName('ChatInput').Text="Synthetic monitor $i"
   [void]$ws.Dispatcher.BeginInvoke([action]{Click $ws.FindName('SendChat')});Pump 100
   $clock.Restart();while((Field sending) -and $clock.Elapsed.TotalSeconds -lt 25){Pump 80}
   if($data.Items[0].State -ne 'done'){throw 'Monitor fixture session failed'}
   $external+=$data.EngineSession
 }
 $reader=$assembly.GetType('OpenDot.MonitorReader')
 $static=[Reflection.BindingFlags]'Static,NonPublic'
 function QueryMonitor($sql){
   $task=$reader.GetMethod('Query',$static).Invoke($null,@($env:OPENDOT_OPENCODE_EXE,$sql,[Threading.CancellationToken]::None))
   $task.GetAwaiter().GetResult()
 }
 $sql=$reader.GetMethod('Discover',$static).Invoke($null,@($env:OPENDOT_TEST_PROJECT))
 $ids=@(QueryMonitor $sql | ForEach-Object {$_['session']})
 foreach($id in $external){
   if($id -notin $ids){throw 'Real session discovery failed'}
   $grant=[Activator]::CreateInstance($assembly.GetType('OpenDot.MonitorSubscription'),$true)
   $grant.Folder=$env:OPENDOT_TEST_PROJECT;$grant.Session=$id
   $sql=$reader.GetMethod('Observe',$static).Invoke($null,@($grant))
   $accepted=0
   foreach($record in (QueryMonitor $sql)){
     if($reader.GetMethod('Accept',$static).Invoke($null,@($grant,$record))){$accepted++}
     if($reader.GetMethod('Accept',$static).Invoke($null,@($grant,$record))){throw 'Duplicate monitor notification'}
   }
   if($accepted -ne 1){throw "Unexpected final response count $accepted"}
 }
 $factory=$assembly.GetType('OpenDot.FactoryTests')
 $profile=$assembly.GetType('OpenDot.ApiProfile').GetMethod('Load',$static).Invoke($null,@([IO.Path]::Combine($env:OPENDOT_TEST_DIR,'api-profile.bin')))
 $task=$factory.GetMethod('VerifyEngine',$static).Invoke($null,@($env:OPENDOT_OPENCODE_EXE,[IO.Path]::Combine($env:OPENDOT_TEST_DIR,'agent-project'),$profile))
 while(!$task.IsCompleted){Pump 40}
 $task.GetAwaiter().GetResult()
 Write-Output 'PASS generated agent runs approved definition in a dedicated two-turn OpenCode session'
 Write-Output 'PASS real engine database discovery and one completion per each of three sessions'
 $env:OPENDOT_TEST_DIR
}finally{$type.GetMethod('Exit',$flags).Invoke($d,@())}





