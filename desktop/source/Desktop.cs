using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace OpenDot {
    internal sealed partial class Desktop {
        internal readonly Window Workspace, Orb, Panel;
        internal readonly Journal Data;
        readonly Application app;
        readonly string path;
        readonly StackPanel panelRows = new StackPanel();
        readonly TextBox miniInput=new TextBox{Padding=new Thickness(8),MaxHeight=72,MinHeight=36,MaxLength=24000,AcceptsReturn=true,ToolTip="OpenDot에게 메시지 · Enter로 보내기"};
        readonly Button miniSend=new Button{Content="↑",FontSize=17,Padding=new Thickness(10,3,10,3),Margin=new Thickness(6,0,0,0),VerticalAlignment=VerticalAlignment.Center};
        readonly DispatcherTimer bubbleTimer = new DispatcherTimer();
        readonly DispatcherTimer completionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        internal Func<Window,string> ExportDestination;
        Forms.NotifyIcon tray;
        System.Drawing.Icon trayIcon;
        string page = "today", selected = "";
        bool closing, dragged;
        readonly CancellationTokenSource shutdown=new CancellationTokenSource();
        readonly string engine=OpenCode.Locate();
        bool sending, cancelledByUser;
        CancellationTokenSource request;
        string ChatDirectory { get {return Data.ChatProject??Path.Combine(Path.GetDirectoryName(path),"workspace");} }
        Point pressed, start;
        readonly Dictionary<string,BitmapImage> art = new Dictionary<string,BitmapImage>();
        static BitmapImage Artwork(string name){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){
                var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
                image.StreamSource=stream;image.EndInit();image.Freeze();return image;
            }
        }
        static Window WindowFrom(string resource) {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                return (Window)XamlReader.Load(stream);
        }
        internal Desktop(Application app, string file) {
            this.app = app; path = file; Localization.Load(path); miniInput.ToolTip=Localization.Text("OpenDot에게 메시지 · Enter로 보내기"); monitorMessage=Localization.Text("폴더를 선택하고 관제할 세션을 허용하세요."); Data = Journal.Load(path);
            foreach(var row in Data.Items.Where(x=>x.Prompt!=null && (x.State=="thinking" || x.State=="working"))){
                row.State="failed";row.Body=Localization.Text("이전 실행이 종료되어 답변 수신이 중단됐습니다.");
            }
            foreach(var row in Data.Items.Where(x=>x.Demo && (x.State=="thinking" || x.State=="working"))) {
                row.State="interrupted";row.Body=Localization.Text("앱이 종료되어 시연이 중단됐습니다. 합성 시연을 다시 시작할 수 있습니다.");
            }
            using(var theme=Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
                app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(theme));
            ApplySavedTheme();
            Workspace = WindowFrom("Workspace.xaml"); Orb = WindowFrom("Companion.xaml");
            Localization.ApplyMarkup(Workspace);Localization.ApplyMarkup(Orb);
            var uiFont=new FontFamily(new Uri("pack://application:,,,/OpenDot;component/"),"./fonts/#SUIT");
            Workspace.FontFamily=Orb.FontFamily=uiFont;
            foreach(string name in new[]{"idle","thinking","working","completed"})art.Add(name,Artwork(name));
            var logo=Artwork("logo");Find<Image>("Mark").Source=logo;Workspace.Icon=logo;Orb.Icon=logo;
            ExportDestination=ChooseExport;
            completionTimer.Tick+=delegate{completionTimer.Stop();Refresh();};
            Panel=CreatePanel();
            Workspace.Closing += delegate(object s,System.ComponentModel.CancelEventArgs e){ if(!closing){ e.Cancel=true; Workspace.Hide(); } };
            Bind("TodayButton", delegate{ ShowPage("today"); });
            Bind("ProjectButton",delegate{ ShowPage("projects"); });
            Bind("NewButton",delegate{ ShowPage("editor"); });
            Bind("DemoButton",Demo);
            Bind("ChatButton",OpenChat);
            Bind("ChatFolder",ChooseProject);
            Bind("HistoryTools",ShowHistoryTools); Bind("MoreTools",OpenTools);
            Bind("CancelChat",delegate{if(request!=null){cancelledByUser=true;request.Cancel();}});
            Bind("EngineTerminal",OpenTerminal); Bind("ApiSettings",OpenSettings);
            Bind("SendChat",delegate{SendFrom(Find<TextBox>("ChatInput"),false);});
            var input=Find<TextBox>("ChatInput");
            input.TextChanged+=delegate{Find<Button>("SendChat").IsEnabled=!sending && !String.IsNullOrWhiteSpace(input.Text);};
            input.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Enter && Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;SendFrom(input,false);}
            };
            Bind("HeroAction",delegate{
                var next=Ordered().FirstOrDefault(e=>Order(e)<3);
                if(next!=null)Open(next);else ShowPage("editor");
            });
            Bind("Compare",Compare);
            Bind("Quit",Exit);
            Bind("ShowOrb",delegate{ PlaceOrb();Orb.Show();TogglePanel(); });
            var quiet = Find<CheckBox>("Quiet");
            quiet.IsChecked = Data.Quiet;
            quiet.Click += delegate{Data.Quiet=quiet.IsChecked==true;if(Data.Quiet) HideBubble();Commit();};
            Workspace.SizeChanged+=delegate{
                var visibility=Workspace.ActualWidth<680?Visibility.Collapsed:Visibility.Visible;
                quiet.Visibility=Find<Button>("Quit").Visibility=visibility;
            };
            var planet=(Button)Orb.FindName("Planet");
            planet.PreviewMouseLeftButtonDown += delegate(object s,MouseButtonEventArgs e){
                var mouse=Forms.Cursor.Position; pressed=new Point(mouse.X,mouse.Y);
                start=new Point(Orb.Left,Orb.Top);dragged=false;
            };
            planet.PreviewMouseMove += delegate(object s,MouseEventArgs e){
                if(e.LeftButton!=MouseButtonState.Pressed || !planet.IsMouseCaptured) return;
                var mouse=Forms.Cursor.Position;
                var delta=new Vector(mouse.X-pressed.X,mouse.Y-pressed.Y);
                if(!dragged && delta.Length<5) return;
                var source=PresentationSource.FromVisual(Orb);
                if(source!=null) delta=source.CompositionTarget.TransformFromDevice.Transform(delta);
                dragged=true; Panel.Hide(); Orb.Left=start.X+delta.X; Orb.Top=start.Y+delta.Y;
            };
            planet.PreviewMouseLeftButtonUp += delegate(object s,MouseButtonEventArgs e){
                if(dragged){Data.X=Orb.Left;Data.Y=Orb.Top;Commit();}
            };
            planet.Click += delegate{if(!dragged) TogglePanel();dragged=false;};
            bubbleTimer.Interval=TimeSpan.FromSeconds(4);
            bubbleTimer.Tick+=delegate{HideBubble();};
            PlaceOrb(); Refresh();
        }
        internal void Start(bool showTray) {
            if(showTray) {
                trayIcon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                tray=new Forms.NotifyIcon {Text=Localization.Text("OpenDot · 로컬 모드"),Icon=trayIcon};
                var menu=new Forms.ContextMenuStrip();
                menu.Items.Add(Localization.Text("전체 창 열기"),null,delegate{OpenChat();});
                menu.Items.Add(Localization.Text("설정"),null,delegate{OpenChat();OpenSettings();});
                menu.Items.Add(Localization.Text("종료"),null,delegate{Exit();});
                tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{OpenChat();};tray.Visible=true;
            }
            if(!showTray)Workspace.Show(); Orb.Show();
            if(showTray)InstallCompanionShortcut();
        }
        internal T Find<T>(string name) where T:class {return (T)Workspace.FindName(name);}
        void Bind(string name,Action action){Find<Button>(name).Click+=delegate{action();};}
        static Brush Color(string name){return (Brush)Application.Current.FindResource(name);}
        static TextBlock Label(string text,double size,string color){
            return new TextBlock {Text=text, FontSize=size, Foreground=Color(color), TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,3,0,6)};
        }
        static Button ActionButton(string caption,Action action) {
            var b=new Button{Content=caption,HorizontalAlignment=HorizontalAlignment.Left, Padding=new Thickness(12,6,12,6)};
            b.Click+=delegate{action();};return b;
        }
        static string State(Entry e) {
            switch(e.State){case "failed":return Localization.Text("요청 실패");case "interrupted":return e.Demo?Localization.Text("시연 중단"):Localization.Text("요청 중단");case "working":return Localization.Text("작업 중");case "thinking":return Localization.Text("응답 준비 중");case "review":return Localization.Text("검토 필요");case "rejected":return Localization.Text("거절됨");default:return e.Unread?Localization.Text("새 답변"):Localization.Text("완료");}
        }
        static int Order(Entry e){return e.State=="review"?0:e.Unread?1:e.State=="working"||e.State=="thinking"?2:3;}
        IEnumerable<Entry> Ordered(){return Data.Items.OrderBy(Order).ThenByDescending(x=>x.Created);}
        void PlaceOrb(){
            var r=SystemParameters.WorkArea;
            Orb.Left=Data.X<0?r.Right-Orb.Width-16:Math.Max(r.Left,Math.Min(r.Right-Orb.Width,Data.X));
            Orb.Top=Data.Y<0?r.Bottom-Orb.Height-16:Math.Max(r.Top,Math.Min(r.Bottom-Orb.Height,Data.Y));
        }
        void Commit(){
            Data.Save(path); Refresh();
        }
        void HideBubble(){bubbleTimer.Stop();((Border)Orb.FindName("Bubble")).Visibility=Visibility.Collapsed;}
        void Notify(string message,Entry item){
            lastBubbleSession=null; if(Data.Quiet)return;
            bubbleItem=item;
            ((TextBlock)Orb.FindName("News")).Text=message;((Border)Orb.FindName("Bubble")).Visibility=Visibility.Visible;
            bubbleTimer.Stop();bubbleTimer.Start();
        }
        void ShowPage(string name){page=name;Refresh();Find<ScrollViewer>("PageScroll").ScrollToTop();Workspace.Show();if(Workspace.WindowState==WindowState.Minimized)Workspace.WindowState=WindowState.Normal;Workspace.Activate();}
        internal void Open(Entry e){selected=e.Id;e.Unread=false;Panel.Hide();Commit();if(e.Prompt!=null && e.Thread==Data.ChatThread){OpenChat();return;}ShowPage("detail");}
        void OpenChat(){
            foreach(var row in Data.Items.Where(x=>x.Prompt!=null && x.Thread==Data.ChatThread && x.Unread))row.Unread=false;
            Data.Save(path);ShowPage("chat");Find<TextBox>("ChatInput").Focus();ScrollConversation();
        }
        void ScrollConversation(){Workspace.Dispatcher.BeginInvoke(new Action(delegate{if(page=="chat")Find<ScrollViewer>("PageScroll").ScrollToEnd();}),DispatcherPriority.Loaded);}
        void ChooseProject(){
            if(sending)return;
            using(var picker=new Forms.FolderBrowserDialog{Description=Localization.Text("OpenCode에 사용할 작업 폴더를 선택하세요.")}){
                if(picker.ShowDialog()!=Forms.DialogResult.OK || String.Equals(picker.SelectedPath,ChatDirectory,StringComparison.OrdinalIgnoreCase))return;
                Data.ChatProject=picker.SelectedPath;Data.ChatThread=null;Data.EngineSession=null;Commit();
            }
        }
        void OpenTerminal(){
            if(engine==null || sending)return;
            try{
                if(Data.ChatProject==null)Directory.CreateDirectory(ChatDirectory);
                var args=OpenCode.ValidSession(Data.EngineSession)?"--session "+Data.EngineSession:"";
                using(System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(engine,args){
                    WorkingDirectory=ChatDirectory,UseShellExecute=true})){ }
            }catch(Exception){MessageBox.Show(Workspace,Localization.Text("실행 파일과 선택한 폴더를 확인하세요."),Localization.Text("OpenCode 터미널 열기 실패"));}
        }
        async void SendFrom(TextBox input,bool mini){
            Window owner=mini?Panel:Workspace;
            string prompt=input.Text.Trim();
            if(sending || prompt.Length==0)return;
            if(engine==null){MessageBox.Show(owner,Localization.Text("전체 ZIP을 압축 해제하거나 OPENDOT_OPENCODE_EXE에 실행 파일 경로를 지정하세요."),Localization.Text("OpenCode 실행 파일 필요"));return;}
            if(Data.ChatProject==null){
                try{Directory.CreateDirectory(ChatDirectory);}
                catch(IOException){MessageBox.Show(owner,Localization.Text("기본 작업 폴더를 열 수 없습니다. 다른 폴더를 선택하세요."),"OpenCode");return;}
                catch(UnauthorizedAccessException){MessageBox.Show(owner,Localization.Text("사용 권한이 있는 작업 폴더를 선택하세요."),"OpenCode");return;}
            }
            if(!Directory.Exists(ChatDirectory)){MessageBox.Show(owner,Localization.Text("작업 폴더를 다시 선택하세요."),"OpenCode");return;}
            if(Data.ChatThread==null)Data.ChatThread=Guid.NewGuid().ToString("N");
            var row=Data.Add(Guid.NewGuid().ToString("N"),prompt.Length<=46?prompt:prompt.Substring(0,46)+"…","thinking",Localization.Text("응답을 기다리고 있어요."),false);
            request=CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token);
            request.CancelAfter(TimeSpan.FromMinutes(5));cancelledByUser=false;
            row.Prompt=prompt;row.Thread=Data.ChatThread;sending=true;input.Clear();if(mini)Commit();else OpenChat();
            try{
                row.Body=await OpenCode.Send(engine,ChatDirectory,Data.EngineSession,prompt,
                    delegate(string id){Data.EngineSession=id;Data.Save(path);},
                    delegate(bool working){string state=working?"working":"thinking";if(row.State!=state){row.State=state;Refresh();}},request.Token,ApiProfile.Load(ProfileFile),delegate(string partial){row.Body=partial;Refresh();});
                if(closing)return;
                row.State="done";row.Unread=!ReadingChat(row);FlashCompletion();Notify(Localization.Text("새 답변이 도착했어요"),row);
            }catch(Exception ex){
                if(closing)return;
                if(request.IsCancellationRequested){row.State="interrupted";row.Body=cancelledByUser?Localization.Text("사용자가 요청을 중단했습니다."):Localization.Text("응답 제한 시간 5분이 지났습니다.");row.Unread=!ReadingChat(row);return;}
                row.State="failed";row.Body=ex is InvalidOperationException?ex.Message:Localization.Text("OpenCode 요청을 마치지 못했습니다. 실행 파일과 작업 폴더를 확인하세요.");row.Unread=!ReadingChat(row);Notify(Localization.Text("요청을 확인해 주세요"),row);
            }finally{request.Dispose();request=null;sending=false;if(!closing){Commit();if(page=="chat")ScrollConversation();}}
        }
        void Conversation(StackPanel area){
            var turns=Data.Items.Where(x=>x.Prompt!=null && x.Thread==Data.ChatThread).Reverse().ToList();
            if(turns.Count==0){var welcome=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(8,18,8,16)};
                welcome.Children.Add(new Image{Source=art["idle"],Height=70,Stretch=Stretch.Uniform});
                welcome.Children.Add(Label(Localization.Text("무엇을 함께할까요?"),21,"Text"));area.Children.Add(welcome);return;}
            foreach(var turn in turns){
                area.Children.Add(new Border{HorizontalAlignment=HorizontalAlignment.Right,MaxWidth=500,CornerRadius=new CornerRadius(15),Background=Color("Surface"),
                    Padding=new Thickness(14,6,14,4),Margin=new Thickness(32,12,0,10),Child=Label(turn.Prompt,15,"Text")});
                var byline=new StackPanel{Orientation=Orientation.Horizontal};
                byline.Children.Add(new Image{Source=Workspace.Icon,Width=19,Height=19,Margin=new Thickness(0,0,6,0)});byline.Children.Add(Label("OpenDot",13,"Body"));area.Children.Add(byline);
                var response=Label(turn.Body,16,turn.State=="failed"?"Error":"Body");response.LineHeight=26;response.Margin=new Thickness(0,4,12,14);area.Children.Add(response);
            }
        }
        void AddRow(StackPanel owner,Entry e,Action<Entry> navigate=null){
            var b=ActionButton("",delegate{(navigate??Open)(e);});
            b.HorizontalAlignment=HorizontalAlignment.Stretch;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            b.Margin=new Thickness(0,0,0,1);b.Background=Brushes.Transparent;b.Padding=new Thickness(3,8,3,8);
            System.Windows.Automation.AutomationProperties.SetName(b,e.Title+" · "+State(e));
            var box=new DockPanel();
            string ink="Body",glyph="\uE8B7";
            switch(e.State){
                case "review":ink="Accent";glyph="\uE70F";break;
                case "working":ink="Progress";glyph="\uE916";break;
                case "thinking":ink="Thinking";glyph="\uE8BD";break;
                case "done":ink="Done";glyph="\uE73E";break;
            }
            var pill=new TextBlock{Text=State(e),Foreground=Color("Muted"),FontSize=12,FontWeight=FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,0,0)};
            DockPanel.SetDock(pill,Dock.Right);box.Children.Add(pill);
            var icon=new Border{Width=24,Height=28,Background=Brushes.Transparent,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,11,0),
                Child=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=16,Foreground=Color(ink),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center}};
            DockPanel.SetDock(icon,Dock.Left);box.Children.Add(icon);
            var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,5,0)};
            lines.Children.Add(new TextBlock{Text=e.Title,FontWeight=FontWeights.Medium,FontSize=16,Foreground=Color("Text"),TextTrimming=TextTrimming.CharacterEllipsis});
            lines.Children.Add(new TextBlock{Text=(e.Demo?Localization.Text("시연"):e.Prompt!=null?"OpenCode":Localization.Text("내 목록"))+"  ·  "+e.Created.ToString("MM.dd HH:mm"),Foreground=Color("Muted"),FontSize=12,FontWeight=FontWeights.Normal,Margin=new Thickness(0,2,0,0)});
            box.Children.Add(lines);b.Content=box;owner.Children.Add(b);
        }
        void Refresh(){
            string ring=Data.Ring;
            if(ring=="idle" || ring=="done")ring=completionTimer.IsEnabled?"done":"idle";
            var colors=new Dictionary<string,string>{{"working","Progress"},{"thinking","Thinking"},{"done","Done"},{"idle","Accent"}};
            var ringBrush=Color(colors[ring]);
            var sprite=art[ring=="done"?"completed":ring];
            ((Image)Orb.FindName("OrbArt")).Source=sprite;
            Find<Image>("HomePlanet").Source=sprite;
            Find<System.Windows.Shapes.Ellipse>("StateDot").Fill=ringBrush;
            ((System.Windows.Shapes.Ellipse)Orb.FindName("BadgeDot")).Fill=ringBrush;
            var reviews=Data.Items.Count(x=>x.State=="review");var unread=Data.Items.Count(x=>x.Unread);
            var ringLabel=ring=="working"?Localization.Text("작업 중"):ring=="thinking"?Localization.Text("응답 중"):ring=="done"?Localization.Text("완료"):Localization.Text("대기 중");
            ((TextBlock)Orb.FindName("Badge")).Text=ringLabel+(reviews>0?Localization.Text(" · 검토 ")+reviews:"")+(unread>0?Localization.Text(" · 답변 ")+unread:"");
            if(Panel.IsVisible)DrawPanel();
            Find<TextBlock>("Status").Text=engine==null?Localization.Text("OpenCode 실행 파일 필요"):sending?Localization.Text("OpenCode 응답 수신 중"):Localization.Text("OpenCode 사용 가능");
            bool home=page=="today";
            Find<Border>("Composer").Visibility=home||page=="chat"?Visibility.Visible:Visibility.Collapsed;
            Find<Button>("ChatFolder").Content=Localization.Text("작업 폴더  ·  ")+new DirectoryInfo(ChatDirectory).Name;
            Find<Button>("ChatFolder").IsEnabled=!sending;
            Find<Button>("CancelChat").Visibility=sending?Visibility.Visible:Visibility.Collapsed;
            Find<Button>("ApiSettings").IsEnabled=!sending;
            Find<Button>("EngineTerminal").Content=Localization.Text("터미널에서 이어가기 ↗");
            Find<Button>("EngineTerminal").Visibility=OpenCode.ValidSession(Data.EngineSession) && !File.Exists(ProfileFile)?Visibility.Visible:Visibility.Collapsed;
            Find<Button>("EngineTerminal").IsEnabled=engine!=null && !sending;
            miniSend.IsEnabled=!sending && !String.IsNullOrWhiteSpace(miniInput.Text);
            Find<Button>("SendChat").IsEnabled=!sending && !String.IsNullOrWhiteSpace(Find<TextBox>("ChatInput").Text);
            Find<Border>("HomeHero").Visibility=home?Visibility.Visible:Visibility.Collapsed;
            Find<TextBlock>("StateText").Text=ringLabel;
            Find<Button>("DemoButton").Visibility=home?Visibility.Visible:Visibility.Collapsed;
            int hour=DateTime.Now.Hour;
            Find<TextBlock>("Greeting").Text=ring=="working"?Localization.Text("작업 중이에요."):ring=="thinking"?Localization.Text("잠시 생각 중이에요."):ring=="done"?Localization.Text("작업을 마쳤어요."):hour<6?Localization.Text("늦은 밤이에요."):hour<12?Localization.Text("좋은 아침이에요."):hour<18?Localization.Text("좋은 오후예요."):Localization.Text("좋은 저녁이에요.");
            var focus=Ordered().FirstOrDefault(e=>Order(e)<3);
            Find<TextBlock>("FocusTitle").Text=focus==null?Localization.Text("두 목록 비교"):focus.Title;
            Find<TextBlock>("FocusDescription").Text=focus==null?Localization.Text("이전 목록과 현재 목록에서 달라진 항목을 확인합니다."):State(focus)+(focus.Demo?Localization.Text("  ·  합성 시연"):Localization.Text("  ·  내 목록"));
            Find<Button>("HeroAction").Content=focus==null?Localization.Text("비교 시작"):focus.State=="review"?Localization.Text("검토하기"):focus.Unread?Localization.Text("답변 읽기"):Localization.Text("진행 상황");
            foreach(var nav in new[]{"TodayButton","ChatButton","ProjectButton","NewButton"}){
                bool active=nav==(home?"TodayButton":page=="chat"?"ChatButton":page=="editor"?"NewButton":"ProjectButton");
                var tab=Find<Button>(nav);tab.Background=active?Color("Control"):Brushes.Transparent;
                tab.Foreground=active?Color("Text"):Color("Muted");
            }
            var area=Find<StackPanel>("ContentArea");area.Children.Clear();
            Find<StackPanel>("Editor").Visibility=page=="editor"?Visibility.Visible:Visibility.Collapsed;
            var title=Find<TextBlock>("Heading");
            title.Visibility=home&&!Data.Items.Any()?Visibility.Collapsed:Visibility.Visible;
            if(page=="chat"){title.Text=Localization.Text("대화");Conversation(area);return;}
            if(page=="editor"){title.Text=Localization.Text("두 목록 비교");return;}
            if(page=="detail"){
                var e=Data.Items.Find(x=>x.Id==selected);
                if(e==null){page="projects";Refresh();return;}
                title.Text=e.Title;area.Children.Add(Label((e.Demo?Localization.Text("합성 시연"):e.Prompt!=null?"OpenCode":Localization.Text("이 PC에서 실행"))+"   ·   "+State(e)+"   ·   "+e.Created.ToString("MM.dd HH:mm"),13,"Muted"));
                if(e.Prompt!=null)area.Children.Add(Label(e.Prompt,15,"Body"));
                area.Children.Add(new Border{Background=Color("Surface"),CornerRadius=new CornerRadius(16),BorderBrush=Color("Line"),BorderThickness=new Thickness(1),Padding=new Thickness(18),Margin=new Thickness(0,8,0,0),Child=Label(e.Body,16,"Body")});
                var controls=new WrapPanel{Margin=new Thickness(0,16,0,12)};area.Children.Add(controls);
                if(e.State=="review"){
                    var accept=ActionButton(e.Demo?Localization.Text("시연 승인"):Localization.Text("승인 후 파일 저장…"),delegate{Approve(e,Workspace);});accept.Background=Color("Accent");accept.Foreground=Color("OnAccent");controls.Children.Add(accept);
                    controls.Children.Add(ActionButton(Localization.Text("거절"),delegate{Decide(e,false);}));
                }
                controls.Children.Add(ActionButton(Localization.Text("목록으로"),delegate{ShowPage("projects");}));return;
            }
            title.Text=home?Localization.Text("내 작업"):Localization.Text("프로젝트");
            if(!Data.Items.Any()){
                if(home)return;
                var empty=new StackPanel();
                empty.Children.Add(Label(Localization.Text("첫 작업을 만들어 볼까요?"),17,"Text"));
                empty.Children.Add(Label(Localization.Text("두 목록을 넣으면 추가되거나 빠진 항목을 모아 볼 수 있어요."),14,"Muted"));
                empty.Children.Add(ActionButton(Localization.Text("목록 비교 열기  ›"),delegate{ShowPage("editor");}));
                area.Children.Add(new Border{Background=Color("Surface"),CornerRadius=new CornerRadius(17),Padding=new Thickness(19),Child=empty});return;
            }
            var ordered=Ordered();
            foreach(var e in home?ordered.Take(5):ordered)AddRow(area,e);
            if(home && Data.Items.Count>5)area.Children.Add(ActionButton(Localization.Text("모든 프로젝트 보기  ›"),delegate{ShowPage("projects");}));
        }
        void Compare(){
            string before=Find<TextBox>("Before").Text,after=Find<TextBox>("After").Text;
            if(String.IsNullOrWhiteSpace(before)&&String.IsNullOrWhiteSpace(after)){Find<TextBlock>("Status").Text=Localization.Text("비교할 항목을 한 줄 이상 입력하세요.");return;}
            var row=Data.Add(Guid.NewGuid().ToString("N"),Localization.Text("목록 비교 · ")+DateTime.Now.ToString("HH:mm:ss"),"review",Journal.Compare(before,after),false);
            Open(row);Notify(Localization.Text("검토할 결과가 있어요"),row);
        }
        string ChooseExport(Window owner){
            var dialog=new Microsoft.Win32.SaveFileDialog{FileName=Localization.Text("목록 비교 결과.txt"),Filter=Localization.Text("텍스트 파일|*.txt"),DefaultExt=".txt"};
            return dialog.ShowDialog(owner)==true ? dialog.FileName : null;
        }
        void FlashCompletion(){completionTimer.Stop();completionTimer.Start();}
        void Approve(Entry row,Window owner){
            if(row.State!="review")return;
            if(!row.Demo){
                string dest=ExportDestination(owner);
                if(dest==null)return;
                if(String.Equals(Path.GetFullPath(dest),Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase)){MessageBox.Show(owner,Localization.Text("다른 파일 이름을 선택하세요."),Localization.Text("기록 파일 보호"));return;}
                try {WriteResult(dest,row);}
                catch(IOException ex){MessageBox.Show(owner,ex.Message,Localization.Text("저장 실패"));return;}
                catch(UnauthorizedAccessException ex){MessageBox.Show(owner,ex.Message,Localization.Text("저장 실패"));return;}
            }
            Decide(row,true);
        }
        internal static void WriteResult(string dest,Entry row){
            if(row.State!="review" || row.Demo)throw new InvalidOperationException(Localization.Text("저장할 로컬 검토 결과가 없습니다."));
            var temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dest)),Guid.NewGuid().ToString("N")+".tmp");
            try{File.WriteAllText(temp,row.Body,new UTF8Encoding(true));
                if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);}
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
        internal void Decide(Entry row,bool approve){
            if(row.State!="review")return;
            row.State=approve?"done":"rejected";if(approve)FlashCompletion();Commit();Notify(approve?Localization.Text("검토가 완료됐어요"):Localization.Text("검토를 마쳤어요"),row);
        }
        void Demo(){
            Data.Items.RemoveAll(x=>x.Demo);
            demoSession=new SessionEvents();
            Data.Add("demo-a",Localization.Text("프로젝트 A"),demoSession.State,Localization.Text("합성 이벤트를 준비하고 있어요."),true);
            page="today";Commit(); DemoTick(1);
        }
        DispatcherTimer demoTimer;
        SessionEvents demoSession;
        void DemoTick(int step){
            if(demoTimer!=null)demoTimer.Stop();
            demoTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(step==3?12000:900)};
            demoTimer.Tick+=delegate{
                demoTimer.Stop();
                var a=Data.Items.Find(x=>x.Id=="demo-a");if(a==null)return;
                if(step==1){demoSession.ToolStarted("검사");demoSession.ToolStarted("집계");a.State=demoSession.State;a.Body=Localization.Text("합성 점검표를 검사하고 집계합니다.");Commit();DemoTick(2);}
                else if(step==2){
                    demoSession.ToolEnded("검사");a.State=demoSession.State;a.Body=Localization.Text("검사를 마쳤고 집계 중입니다.");
                    var answer=Data.Add("demo-b",Localization.Text("프로젝트 B"),"done",Localization.Text("월간 집계 결과\n\n검토 24건 · 중복 2건 · 최종 22건"),true);
                    Data.Add("demo-c",Localization.Text("프로젝트 C"),"review",Localization.Text("합성 파일 2개의 수정 제안입니다. 승인과 거절 동작을 시험할 수 있습니다."),true);
                    Commit();Notify(Localization.Text("새 답변 1개"),answer);DemoTick(3);
                }else if(step==3){
                    demoSession.ToolEnded("집계");a.State=demoSession.State;a.Body=Localization.Text("집계를 마치고 답변을 준비하고 있어요.");Commit();DemoTick(4);
                }else if(demoSession.Finish()){a.State=demoSession.State;a.Unread=!ReadingChat(a);a.Body=Localization.Text("합성 테스트가 정상 종료되었습니다.");FlashCompletion();Commit();Notify(Localization.Text("작업이 완료됐어요"),a);}
            };
            demoTimer.Start();
        }
        internal void Exit(){
            closing=true;StopMonitor();shutdown.Cancel();bubbleTimer.Stop();completionTimer.Stop();if(demoTimer!=null)demoTimer.Stop();
            if(tray!=null){tray.Visible=false;tray.Dispose();if(trayIcon!=null)trayIcon.Dispose();}
            Panel.Close();Orb.Close();Workspace.Close();app.Shutdown();
        }
    }
}







