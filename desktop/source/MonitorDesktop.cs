using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace OpenDot {
    internal sealed partial class Desktop {
        List<MonitorSubscription> grants=new List<MonitorSubscription>();
        readonly Dictionary<string,string> observations=new Dictionary<string,string>();
        readonly DispatcherTimer monitorTimer=new DispatcherTimer();
        readonly List<Forms.NotifyIcon> monitorBalloons=new List<Forms.NotifyIcon>();
        Window monitorWindow;
        StackPanel monitorRows;
        string monitorMessage="폴더를 선택하고 관제할 세션을 허용하세요.";
        string discoveryFolder,answerSession,answerText,lastBubbleSession,lastBubbleResponse;
        Dictionary<string,object>[] discovered;
        int discoveryGeneration,answerGeneration,monitorDelay=10;
        bool monitoring,monitorStorageFailed;
        string MonitorFile {get{return Path.Combine(Path.GetDirectoryName(path),"subscriptions.json");}}
        static long MonitorNow(){return (long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalMilliseconds;}
        static string MonitorTime(long ms){return ms<=0?"—":new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(ms).ToLocalTime().ToString("MM.dd HH:mm:ss");}
        void InitializeMonitor(){
            try{if(File.Exists(MonitorFile))grants=new JavaScriptSerializer().Deserialize<List<MonitorSubscription>>(File.ReadAllText(MonitorFile));}
            catch(Exception){monitorStorageFailed=true;monitorMessage=Localization.Text("구독 파일을 읽을 수 없습니다. 파일을 복구한 뒤 앱을 다시 여세요.");}
            grants=(grants??new List<MonitorSubscription>()).Where(g=>g!=null && OpenCode.ValidSession(g.Session) && !String.IsNullOrEmpty(g.Folder) && g.Seen!=null).ToList();
            monitorTimer.Interval=TimeSpan.FromSeconds(1);monitorTimer.Tick+=delegate{PollMonitor();};
            if(grants.Count>0)monitorTimer.Start();
            ((Button)Orb.FindName("BubbleOpen")).Click+=delegate{
                var g=grants.Find(x=>x.Session==lastBubbleSession);
                if(g!=null){Panel.Hide();OpenObservedAnswer(g,lastBubbleResponse);}
            };
        }
        void SaveGrants(){
            Directory.CreateDirectory(Path.GetDirectoryName(MonitorFile));
            var tmp=MonitorFile+".tmp";File.WriteAllText(tmp,new JavaScriptSerializer{MaxJsonLength=12*1024*1024}.Serialize(grants));
            if(File.Exists(MonitorFile))File.Replace(tmp,MonitorFile,null);else File.Move(tmp,MonitorFile);
        }
        void UpdateGrant(Action change,Action revert){
            if(monitorStorageFailed)return;
            change();try{SaveGrants();}catch(Exception){revert();monitorMessage=Localization.Text("구독 변경을 저장할 수 없습니다."); }
            DrawMonitor();if(grants.Count>0 && !monitoring)PollMonitor();
        }
        internal void ShowMonitor(){
            if(monitorWindow==null){
                monitorRows=new StackPanel{Margin=new Thickness(20)};
                monitorWindow=new Window{Title=Localization.Text("외부 OpenCode 세션 관제"),Width=650,Height=580,MinWidth=400,MinHeight=300,
                    FontFamily=Workspace.FontFamily,Background=Color("Surface"),Content=new ScrollViewer{Content=monitorRows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
                monitorWindow.Closed+=delegate{monitorWindow=null;answerText=answerSession=null;discovered=null;discoveryGeneration++;answerGeneration++;};
            }
            DrawMonitor();monitorWindow.Show();monitorWindow.Activate();
        }
        async void DiscoverSessions(){
            using(var pick=new Forms.FolderBrowserDialog{Description=Localization.Text("세션 ID와 활동 시각을 확인할 프로젝트 폴더")}){
                if(pick.ShowDialog()!=Forms.DialogResult.OK)return;
                discoveryFolder=pick.SelectedPath;
            }
            int generation=++discoveryGeneration;discovered=null;monitorMessage=Localization.Text("프로젝트 세션 조회 중…");DrawMonitor();
            try{var rows=await MonitorReader.Query(engine,MonitorReader.Discover(discoveryFolder),shutdown.Token);
                if(generation!=discoveryGeneration || closing)return;
                discovered=rows;monitorMessage=rows.Length==0?Localization.Text("선택한 폴더의 세션이 없습니다."):Localization.Text("구독할 세션을 선택하세요. 새 최종 답변부터 알립니다.");
            }catch(Exception){if(generation==discoveryGeneration)monitorMessage=Localization.Text("프로젝트 세션을 조회할 수 없습니다. 엔진 연결을 확인하세요.");}
            DrawMonitor();
        }
        void DrawMonitor(){
            if(monitorWindow==null || closing)return;var area=monitorRows;area.Children.Clear();
            area.Children.Add(Label(Localization.Text("OpenCode 세션 관제"),23,"Text"));area.Children.Add(Label(monitorMessage,14,"Muted"));
            if(monitorStorageFailed)return;
            area.Children.Add(ActionButton(Localization.Text("프로젝트 폴더에서 세션 찾기…"),DiscoverSessions));
            if(discovered!=null){
                area.Children.Add(Label(discoveryFolder,14,"Muted"));
                foreach(var r in discovered){
                    var id=MonitorReader.Get(r,"session");if(!OpenCode.ValidSession(id)||grants.Any(x=>x.Session==id))continue;
                    var folder=discoveryFolder;
                    area.Children.Add(ActionButton(Localization.Text("구독   ")+id+"   ·   "+MonitorTime(MonitorReader.Number(r,"activity")),delegate{
                        var grant=new MonitorSubscription{Session=id,Folder=folder,Since=MonitorNow()};UpdateGrant(()=>grants.Add(grant),()=>grants.Remove(grant));
                    }));
                }
            }
            foreach(var group in grants.GroupBy(g=>g.Folder,StringComparer.OrdinalIgnoreCase)){
                area.Children.Add(Label(group.Key,17,"Text"));
                foreach(var g in group){
                    string status;observations.TryGetValue(g.Session,out status);
                    area.Children.Add(Label(g.Session+"  ·  "+(status??Localization.Text("조회 대기")),14,"Body"));
                    var bar=new WrapPanel();area.Children.Add(bar);
                    bar.Children.Add(ActionButton(g.Alerts?Localization.Text("완료 알림 켜짐"):Localization.Text("완료 알림 꺼짐"),delegate{UpdateGrant(()=>g.Alerts=!g.Alerts,()=>g.Alerts=!g.Alerts);}));
                    bar.Children.Add(ActionButton(Localization.Text("구독 해제"),delegate{
                        UpdateGrant(()=>grants.Remove(g),()=>grants.Add(g));
                        if(grants.Contains(g))return;
                        observations.Remove(g.Session);if(lastBubbleSession==g.Session){lastBubbleSession=null;HideBubble();}
                        if(answerSession==g.Session){answerSession=answerText=null;answerGeneration++;}DrawMonitor();
                    }));
                    foreach(var id in g.Seen.AsEnumerable().Reverse().Take(5)){
                        var response=id;area.Children.Add(ActionButton(Localization.Text("완료 답변 열기  ·  ")+response,delegate{OpenObservedAnswer(g,response);}));
                    }
                    if(answerSession==g.Session && answerText!=null)area.Children.Add(Label(answerText,15,"Text"));
                }
            }
        }
        async void OpenObservedAnswer(MonitorSubscription g,string id){
            if(!grants.Contains(g)||!g.Seen.Contains(id))return;ShowMonitor();var generation=++answerGeneration;
            answerSession=g.Session;answerText=Localization.Text("답변 조회 중…");DrawMonitor();
            try{var rows=await MonitorReader.Query(engine,MonitorReader.ReadAnswer(g,id),shutdown.Token);
                if(generation!=answerGeneration||!grants.Contains(g))return;
                answerText=rows.Length==0?Localization.Text("답변을 읽을 수 없습니다. 세션 접근 상태를 확인하세요."):String.Join("\n",rows.Select(r=>MonitorReader.Get(r,"body")));
            }catch(Exception){if(generation==answerGeneration)answerText=Localization.Text("답변 조회 실패");}
            DrawMonitor();
        }
        async void PollMonitor(){
            if(monitoring || closing || monitorStorageFailed)return;monitorTimer.Stop();monitoring=true;
            bool failed=false;
            try{foreach(var g in grants.ToArray()){
                if(!grants.Contains(g)||closing)continue;
                try{var rows=await MonitorReader.Query(engine,MonitorReader.Observe(g),shutdown.Token);
                    if(!grants.Contains(g)||closing)continue;
                    var recent=rows.LastOrDefault();
                    observations[g.Session]=(recent==null?Localization.Text("상태 불명"):Localization.Text(MonitorReader.State(recent))+Localization.Text(" · 활동 ")+MonitorTime(MonitorReader.Number(recent,"activity")))+Localization.Text(" · 확인 ")+MonitorTime(MonitorNow());
                    var fresh=rows.Where(r=>MonitorReader.Accept(g,r)).Select(r=>MonitorReader.Get(r,"response")).ToArray();
                    if(fresh.Length>0){
                        try{SaveGrants();}catch{foreach(var id in fresh)g.Seen.Remove(id);throw;}
                        if(g.Alerts && !Data.Quiet)foreach(var id in fresh)AlertObserved(g,id);
                    }
                }catch(Exception){failed=true;observations[g.Session]=Localization.Text("조회 실패 · 상태 불명 · 재시도 예정");}
            }}finally{
                monitoring=false;monitorDelay=failed?Math.Min(120,monitorDelay*2):10;
                monitorTimer.Interval=TimeSpan.FromSeconds(monitorDelay);
                if(!closing && grants.Count>0)monitorTimer.Start();DrawMonitor();
            }
        }
        void AlertObserved(MonitorSubscription g,string id){
            Notify(Localization.Text("외부 OpenCode 답변이 도착했어요"),null);lastBubbleSession=g.Session;lastBubbleResponse=id;
            if(trayIcon==null)return;
            var icon=new Forms.NotifyIcon{Icon=trayIcon,Visible=true,Text=Localization.Text("OpenDot 외부 세션")};
            monitorBalloons.Add(icon);
            var expire=new DispatcherTimer{Interval=TimeSpan.FromSeconds(45)};
            Action dispose=delegate{expire.Stop();if(monitorBalloons.Remove(icon))icon.Dispose();};
            icon.BalloonTipClicked+=delegate{dispose();OpenObservedAnswer(g,id);};
            expire.Tick+=delegate{dispose();};expire.Start();
            icon.ShowBalloonTip(6000,"OpenDot",Localization.Text("외부 세션의 최종 답변이 도착했습니다."),Forms.ToolTipIcon.Info);
        }
        void StopMonitor(){
            monitorTimer.Stop();foreach(var balloon in monitorBalloons)balloon.Dispose();monitorBalloons.Clear();
            if(monitorWindow!=null)monitorWindow.Close();
        }
    }
}
