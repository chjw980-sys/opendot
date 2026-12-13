using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OpenDot {
    static class Smoke {
        static List<string> checks=new List<string>();
        static void Check(bool ok,string label){
            if(!ok)throw new Exception(label);
            checks.Add("PASS "+label);
        }
        static void Click(Button button){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
        static bool UsesPackagedFace(TextBlock text,string weight){
            GlyphTypeface face;
            var typeface=new Typeface(text.FontFamily,text.FontStyle,text.FontWeight,text.FontStretch);
            return typeface.TryGetGlyphTypeface(out face) && face.CharacterToGlyphMap.ContainsKey('한')
                && face.FontUri.ToString().EndsWith("/suit-"+weight+".ttf",StringComparison.OrdinalIgnoreCase);
        }
        static void WaitUntil(Func<bool> predicate,int limit){
            var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(30)};
            var clock=System.Diagnostics.Stopwatch.StartNew();
            timer.Tick+=delegate{if(predicate() || clock.ElapsedMilliseconds>limit)frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);timer.Stop();
        }
        static Button Action(Desktop desktop,string caption){
            return desktop.Find<StackPanel>("ContentArea").Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single(b=>Object.Equals(b.Content,caption));
        }
        static Button MiniButton(DependencyObject parent,string name){
            var button=parent as Button;
            if(button!=null && (Object.Equals(button.Content,name) || System.Windows.Automation.AutomationProperties.GetName(button)==name))return button;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
                var found=MiniButton(VisualTreeHelper.GetChild(parent,i),name);if(found!=null)return found;
            }
            return null;
        }
        static void Mini(Desktop d,string name){
            d.Panel.UpdateLayout();var b=MiniButton(d.Panel,name);
            if(b==null)throw new Exception("Missing panel action "+name);
            Click(b);d.Panel.UpdateLayout();
        }
        static void Capture(Window window,string path){
            var content=(FrameworkElement)window.Content;
            window.UpdateLayout();
            var bitmap=new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth),(int)Math.Ceiling(content.ActualHeight),96,96,PixelFormats.Pbgra32);
            bitmap.Render(content);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var file=File.Create(path))encoder.Save(file);
        }
        internal static int Run(string parent){
            string dir=Path.Combine(Path.GetFullPath(parent),"run-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                                UpdateTests.Run(Path.Combine(dir,"update-lab"));
                KnowledgeTests.Run();
                FactoryTests.Run();
                MonitorTests.Run();
                var guard=new GuardedEdit(Path.Combine(dir,"reviews"));
                var note=Path.Combine(dir,"note.txt");File.WriteAllText(note,"v1");
                var one=guard.Prepare(note,"first");var two=guard.Prepare(note,"second");
                guard.Change(one.Id,false);
                bool conflict=false;try{guard.Change(two.Id,false);}catch(IOException){conflict=true;}
                Check(conflict && File.ReadAllText(note).EndsWith("first"),"competing write blocked");
                File.AppendAllText(note," user");conflict=false;try{guard.Change(one.Id,true);}catch(IOException){conflict=true;}
                Check(conflict && File.ReadAllText(note).EndsWith(" user"),"rollback preserves later edit");
                var three=guard.Prepare(note,"third");var original=File.ReadAllText(note);
                guard.Change(three.Id,false);guard.Change(three.Id,true);
                Check(File.ReadAllText(note)==original,"reviewed change rolls back");
                guard.Cancel(two.Id);bool cancelled=false;try{guard.Change(two.Id,false);}catch(IOException){cancelled=true;}
                Check(cancelled,"cancelled approval cannot write");
                var events=new SessionEvents();
                events.ToolStarted("one");events.ToolStarted("two");events.ToolEnded("one");
                Check(events.State=="working","overlapping tools");
                events.ToolEnded("two");Check(events.State=="thinking","tool end waits for final response");
                Check(events.Finish() && !events.Finish() && events.State=="done","duplicate final response ignored");
                Check(new SessionEvents().Finish(),"answer without a tool");
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                string journal=Path.Combine(dir,"journal.xml"), export=Path.Combine(dir,"result.txt");
                var d=new Desktop(app,journal);d.Start(true);
                var badge=(TextBlock)d.Orb.FindName("Badge");
                Check(UsesPackagedFace(d.Find<TextBlock>("FocusDescription"),"regular"),"body resolves embedded Korean regular");
                Check(UsesPackagedFace(d.Find<TextBlock>("Greeting"),"medium"),"heading resolves embedded Korean medium");
                Check(UsesPackagedFace(badge,"medium") && UsesPackagedFace((TextBlock)d.Orb.FindName("News"),"semibold"),"companion resolves badge and bubble fonts");
                Check(d.Orb.Topmost && d.Orb.IsVisible && badge.Text.StartsWith("대기 중"),"idle companion");
                Capture(d.Workspace,Path.Combine(dir,"first-run.png"));
                Check(d.Find<Border>("HomeHero").IsVisible && d.Find<TextBlock>("FocusTitle").Text=="두 목록 비교" && d.Find<Image>("HomePlanet").Source!=null,"first-run home");
                Click(d.Find<Button>("HeroAction"));Check(d.Find<StackPanel>("Editor").IsVisible,"home starts first comparison");Click(d.Find<Button>("TodayButton"));
                var idleImage=d.Find<Image>("HomePlanet").Source;
                Click(d.Find<Button>("DemoButton"));
                var thinkingImage=d.Find<Image>("HomePlanet").Source;
                Check(idleImage!=thinkingImage && thinkingImage==((Image)d.Orb.FindName("OrbArt")).Source,"original thinking art shared by home and companion");
                Check(badge.Text.StartsWith("응답 중"),"thinking");
                WaitUntil(()=>d.Data.Items.Any(e=>e.Id=="demo-c"),6000);
                Check(badge.Text.StartsWith("작업 중") && badge.Text.Contains("검토 1") && badge.Text.Contains("답변 1"),"working with independent review and unread counts");
                var workingImage=d.Find<Image>("HomePlanet").Source;
                Check(workingImage!=idleImage && workingImage!=thinkingImage,"working art follows tool activity");
                Capture(d.Workspace,Path.Combine(dir,"workspace.png"));Capture(d.Orb,Path.Combine(dir,"companion.png"));
                d.Workspace.Close();Click((Button)d.Orb.FindName("Planet"));d.Panel.UpdateLayout();
                Check(d.Panel.IsVisible && !d.Workspace.IsVisible && d.Panel.ActualWidth==304 && d.Panel.ActualHeight<=300,"orb opens compact inbox with workspace hidden");
                Capture(d.Panel,Path.Combine(dir,"inbox.png"));
                Mini(d,"프로젝트 A · 작업 중");
                Check(d.Panel.ActualWidth==320 && !d.Workspace.IsVisible,"progress view near orb");Capture(d.Panel,Path.Combine(dir,"mini-progress.png"));
                Mini(d,"알림 목록으로");Mini(d,"프로젝트 B · 새 답변");
                Check(d.Panel.ActualWidth==392 && !d.Workspace.IsVisible && !badge.Text.Contains("답변 1") && badge.Text.Contains("검토 1"),"read one reply in companion and retain other approval");
                Capture(d.Panel,Path.Combine(dir,"mini-answer.png"));
                Mini(d,"알림 목록으로");Mini(d,"프로젝트 C · 검토 필요");
                Check(d.Panel.ActualWidth==432 && !d.Workspace.IsVisible && d.Data.Items.Single(e=>e.Id=="demo-c").State=="review","review opens wider and waits for decision");
                Capture(d.Panel,Path.Combine(dir,"mini-review.png"));
                Mini(d,"알림 목록으로");Mini(d,"메시지 쓰기");
                Check(d.Panel.ActualWidth==464 && d.Panel.ActualHeight>=280 && !d.Workspace.IsVisible,"conversation opens in larger companion");
                Mini(d,"알림 목록으로");Check(d.Panel.ActualWidth==304,"back restores compact width");
                Mini(d,"전체 창 열기");Click(d.Find<Button>("HeroAction"));
                Check(d.Find<TextBlock>("Heading").Text=="프로젝트 C" && d.Data.Items.Single(e=>e.Id=="demo-c").State=="review","home opens pending review without approval");Click(Action(d,"거절"));
                Check(d.Data.Items.Single(e=>e.Id=="demo-c").State=="rejected","reject review");
                Click(d.Find<Button>("NewButton"));Click(d.Find<Button>("Compare"));
                Check(d.Find<StackPanel>("Editor").IsVisible && !d.Find<Border>("HomeHero").IsVisible,"compare tab opens dedicated editor");
                Check(!d.Data.Items.Any(e=>!e.Demo),"empty input refused");
                d.Find<TextBox>("Before").Text=" A\nA\nB";d.Find<TextBox>("After").Text="B\nC";
                Click(d.Find<Button>("Compare"));
                var result=d.Data.Items.Single(e=>!e.Demo);
                Check(result.State=="review" && result.Body.Contains("추가 1개 · 삭제 1개 · 유지 1개"),"real list comparison");
                d.Workspace.Close();Click((Button)d.Orb.FindName("BubbleOpen"));
                bool owned=false;d.ExportDestination=owner=>{owned=owner==d.Panel;return null;};Mini(d,"승인 후 파일 저장…");
                Check(result.State=="review" && !File.Exists(export) && owned && !d.Workspace.IsVisible,"bubble opens exact review and cancel preserves draft in mini window");
                d.ExportDestination=owner=>export;Mini(d,"승인 후 파일 저장…");
                Check(result.State=="done" && File.ReadAllText(export)==result.Body && d.Panel.ActualWidth==392,"mini approval exports file then shows result size");
                Mini(d,"알림 목록으로");Mini(d,"전체 창 열기");
                var quiet=d.Find<CheckBox>("Quiet");quiet.IsChecked=true;quiet.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                WaitUntil(()=>d.Data.Items.Single(e=>e.Id=="demo-a").State=="done",17000);
                Check(badge.Text.StartsWith("완료") && ((Border)d.Orb.FindName("Bubble")).Visibility==Visibility.Collapsed,"completion and quiet mode");
                var doneImage=d.Find<Image>("HomePlanet").Source;
                Check(doneImage!=workingImage && doneImage!=idleImage && doneImage!=thinkingImage,"completed art has its own expression");
                WaitUntil(()=>badge.Text.StartsWith("대기 중"),6000);
                Check(d.Find<Image>("HomePlanet").Source==idleImage,"idle art restored");
                Check(badge.Text.StartsWith("대기 중") && badge.Text.Contains("답변 1"),"idle after completion with unread retained");
                d.Workspace.Close();
                var work=SystemParameters.WorkArea;
                d.Orb.Left=work.Left;d.Orb.Top=work.Top;
                var longAnswer=d.Data.Add("long","긴 답변","done",String.Join("\n",Enumerable.Repeat("긴 문단을 읽습니다.",120)),true);
                Click((Button)d.Orb.FindName("Planet"));Mini(d,"긴 답변 · 새 답변");
                var layout=(DockPanel)((Border)d.Panel.Content).Child;
                var viewer=layout.Children.OfType<ScrollViewer>().Single();
                Check(viewer.ScrollableHeight>0 && d.Panel.ActualHeight<=370 && d.Panel.Left>=work.Left && d.Panel.Top>=work.Top &&
                    d.Panel.Left+d.Panel.ActualWidth<=work.Right+1 && !d.Workspace.IsVisible,"long result scrolls within work area at the screen edge");
                Mini(d,"알림 목록으로");Mini(d,"전체 창 열기");d.Data.Items.Remove(longAnswer);
                var loaded=Journal.Load(journal);
                Check(loaded.Quiet && loaded.Items.Single(e=>!e.Demo).State=="done","journal reload");
                d.Workspace.Close();Check(!d.Workspace.IsVisible && d.Orb.IsVisible,"close workspace keeps companion");
                                bool historyOk=false;
                d.Workspace.Show();
                d.Workspace.Dispatcher.BeginInvoke(new Action(delegate{
                    var win=app.Windows.OfType<Window>().First(x=>x.Title=="업무 기록");
                    try{
                        var container=(DockPanel)win.Content;
                        var main=(DockPanel)container.Children[1];
                        var filters=(StackPanel)main.Children[0];
                        var search=filters.Children.OfType<TextBox>().Single();
                        search.Text="목록 비교";
                        var rows=(StackPanel)((ScrollViewer)main.Children[1]).Content;
                        historyOk=rows.Children.OfType<Border>().Count()==1;
                        search.Text="없는 항목 abc123";
                        historyOk=historyOk && !rows.Children.OfType<Border>().Any();
                    }finally{win.Close();}
                }));
                Click(d.Find<Button>("HistoryTools"));Check(historyOk,"search real history without synthetic samples");
                d.Exit();
                File.WriteAllLines(Path.Combine(dir,"report.txt"),checks.ToArray());return 0;
            }catch(Exception ex){
                checks.Add(ex.ToString());File.WriteAllLines(Path.Combine(dir,"report.txt"),checks.ToArray());return 1;
            }
        }
    }
}








