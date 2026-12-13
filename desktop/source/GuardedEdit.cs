using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Serialization;

namespace OpenDot {
    public sealed class FileProposal {
        public string Id,Before,After,Status;
        public string Target {get;set;}
        public DateTime Expires;
        
    }
    internal sealed class GuardedEdit {
        readonly string root;
        const int Limit=1024*1024;
        internal GuardedEdit(string dir){root=dir;Directory.CreateDirectory(dir);}
        internal static byte[] Unpack(string data){return ProtectedData.Unprotect(Convert.FromBase64String(data),null,DataProtectionScope.CurrentUser);}
        static string Pack(byte[] data){return Convert.ToBase64String(ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser));}
        static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","");}
        string Record(string id){return Path.Combine(root,Guid.ParseExact(id,"N").ToString("N")+".xml");}
        internal FileProposal Read(string id){using(var f=File.OpenRead(Record(id)))return (FileProposal)new XmlSerializer(typeof(FileProposal)).Deserialize(f);}
        internal FileProposal[] All(){return Directory.GetFiles(root,"*.xml").Select(f=>Read(Path.GetFileNameWithoutExtension(f))).OrderByDescending(x=>x.Expires).ToArray();}
        void Save(FileProposal p){
            string dest=Record(p.Id),tmp=dest+"."+Guid.NewGuid().ToString("N");
            try{using(var f=File.Create(tmp)){new XmlSerializer(typeof(FileProposal)).Serialize(f,p);f.Flush(true);}
            if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);}finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        static void CheckPath(string file){
            if(!String.Equals(Path.GetExtension(file),".txt",StringComparison.OrdinalIgnoreCase))throw new IOException(Localization.Text("텍스트 파일만 선택하세요."));
            for(string p=file;p!=null;p=Path.GetDirectoryName(p)){
                if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException(Localization.Text("연결된 경로는 지원하지 않습니다."));
            }
        }
        static byte[] Bytes(FileStream file){
            if(file.Length>Limit)throw new IOException(Localization.Text("1MB 이하 파일만 지원합니다."));
            file.Position=0;var data=new byte[(int)file.Length];int n=0;
            while(n<data.Length){int count=file.Read(data,n,data.Length-n);if(count==0)throw new EndOfStreamException();n+=count;}return data;
        }
        internal FileProposal Prepare(string file,string appendix){
            if(String.IsNullOrWhiteSpace(appendix))throw new IOException(Localization.Text("추가할 내용을 입력하세요."));
            file=Path.GetFullPath(file);CheckPath(file);
            byte[] before;using(var f=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read))before=Bytes(f);
            new UTF8Encoding(false,true).GetString(before);
            var after=before.Concat(Encoding.UTF8.GetBytes(Environment.NewLine+appendix)).ToArray();
            if(after.Length>Limit)throw new IOException(Localization.Text("결과가 1MB를 초과합니다."));
            var p=new FileProposal{Id=Guid.NewGuid().ToString("N"),Target=file,Before=Pack(before),After=Pack(after),Status="검토 대기",Expires=DateTime.UtcNow.AddMinutes(10)};
            Save(p);return p;
        }
        internal void Change(string id,bool rollback){WithLock(id,rollback,false);}
        internal void Cancel(string id){WithLock(id,false,true);}
        void WithLock(string id,bool rollback,bool cancel){
            var p=Read(id);string mutexName=@"Local\OpenDotEdit-"+Hash(Encoding.UTF8.GetBytes(p.Target.ToUpperInvariant()));
            using(var mutex=new Mutex(false,mutexName)){
                bool acquired=false;try{
                    try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
                    if(!acquired)throw new IOException(Localization.Text("다른 작업이 파일을 사용 중입니다."));
                    p=Read(id);
                    if(cancel){if(p.Status!="검토 대기")throw new IOException(Localization.Text("검토 중인 작업만 취소할 수 있습니다."));p.Status="취소됨";Save(p);return;}
                    CheckPath(p.Target);
                    if(rollback?p.Status!="적용됨" && p.Status!="결과 확인 필요":p.Status!="검토 대기" || p.Expires<=DateTime.UtcNow)throw new IOException(Localization.Text("현재 상태에서는 실행할 수 없습니다. 새 검토를 시작하세요."));
                    using(var f=File.Open(p.Target,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                        var current=Bytes(f);var before=Unpack(p.Before);var after=Unpack(p.After);
                        if(rollback && p.Status=="결과 확인 필요" && current.SequenceEqual(before)){p.Status="복구됨";Save(p);return;}
                        if(!current.SequenceEqual(rollback?after:before))throw new IOException(Localization.Text("파일 내용이 달라졌습니다. 현재 파일을 보존하고 작업을 보류합니다."));
                        var output=rollback?before:after;p.Status="결과 확인 필요";Save(p);
                        f.Position=0;f.Write(output,0,output.Length);f.SetLength(output.Length);f.Flush(true);
                        p.Status=rollback?"복구됨":"적용됨";Save(p);
                    }
                }finally{if(acquired)mutex.ReleaseMutex();}
            }
        }

    }
    internal sealed partial class Desktop {
        void OpenTools(){
            var anchor=Find<Button>("MoreTools");
            var menu=new ContextMenu{PlacementTarget=anchor};
            foreach(var item in new[]{Tuple.Create<string,Action>("한국어 / English",SelectLanguage),Tuple.Create<string,Action>(Localization.Text("화면 테마"),SelectTheme),Tuple.Create<string,Action>(Localization.Text("세션 관제"),ShowMonitor),Tuple.Create<string,Action>(Localization.Text("파일 변경 검토"),ShowGuard),Tuple.Create<string,Action>(Localization.Text("업데이트와 복구"),ShowUpdates)}){
                var option=new MenuItem{Header=item.Item1};var run=item.Item2;option.Click+=delegate{run();};menu.Items.Add(option);
            }
            if(Workspace.ActualWidth<680){
                menu.Items.Add(new Separator());
                var toggle=new MenuItem{Header=Localization.Text("방해 금지"),IsCheckable=true,IsChecked=Data.Quiet};
                toggle.Click+=delegate{
                    var check=Find<CheckBox>("Quiet");check.IsChecked=toggle.IsChecked;
                    check.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                };
                var exit=new MenuItem{Header=Localization.Text("앱 종료")};
                exit.Click+=delegate{Exit();};menu.Items.Add(toggle);menu.Items.Add(exit);
            }
            menu.IsOpen=true;
        }
        void ShowGuard(){
            var guard=new GuardedEdit(Path.Combine(Path.GetDirectoryName(path),"file-reviews"));
            var body=new StackPanel{Margin=new Thickness(20)};
            var win=new Window{Owner=Workspace,Title=Localization.Text("파일 변경 검토"),Width=520,Height=560,Content=new ScrollViewer{Content=body},WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=Workspace.FontFamily};
            var text=new TextBox{AcceptsReturn=true,Height=80};
            body.Children.Add(Label(Localization.Text("UTF-8 텍스트 파일 끝에 추가할 내용"),16,"Text"));body.Children.Add(text);
            var entries=new ComboBox{DisplayMemberPath="Target"};
            var detail=Label("",14,"Body");var feedback=Label("",14,"Error");FileProposal current=null;
            Action reload=delegate{entries.ItemsSource=guard.All();entries.SelectedIndex=0;};
            entries.SelectionChanged+=delegate{
                current=entries.SelectedItem as FileProposal;if(current==null){detail.Text="";return;}
                byte[] after=GuardedEdit.Unpack(current.After);int n=GuardedEdit.Unpack(current.Before).Length;
                detail.Text=Localization.Text(current.Status)+" · "+current.Expires.ToLocalTime().ToString("g")+Localization.Text("까지 승인 가능\n")+current.Target+Localization.Text("\n추가 내용\n")+Encoding.UTF8.GetString(after,n,after.Length-n);
            };
            Action<Action> run=act=>{try{act();reload();feedback.Text=Localization.Text("변경 상태를 저장했습니다.");}catch(Exception e){feedback.Text=e.Message;}};
            body.Children.Add(ActionButton(Localization.Text("파일 선택 및 검토 요청"),delegate{var d=new Microsoft.Win32.OpenFileDialog{Filter=Localization.Text("UTF-8 텍스트|*.txt")};if(d.ShowDialog(win)==true)run(()=>guard.Prepare(d.FileName,text.Text));}));
            body.Children.Add(entries);body.Children.Add(detail);
            body.Children.Add(ActionButton(Localization.Text("승인하고 적용"),delegate{if(current!=null)run(()=>guard.Change(current.Id,false));}));
            body.Children.Add(ActionButton(Localization.Text("요청 취소"),delegate{if(current!=null)run(()=>guard.Cancel(current.Id));}));
            body.Children.Add(ActionButton(Localization.Text("원본 복구"),delegate{if(current!=null)run(()=>guard.Change(current.Id,true));}));
            body.Children.Add(feedback);reload();win.ShowDialog();
        }
    }
}




