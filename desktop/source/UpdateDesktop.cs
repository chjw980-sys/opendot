using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace OpenDot {
    internal sealed partial class Desktop {
        internal bool UpdateBusy(){
            return sending || Data.Items.Any(x=>x.State=="working" || x.State=="thinking");
        }
        internal void ShowUpdates() {
            var panel=new StackPanel{Margin=new Thickness(20)};
            var win=new Window{Owner=Workspace,Title=Localization.Text("Portable 업데이트와 복구"),Width=450,SizeToContent=SizeToContent.Height,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=Workspace.FontFamily,Background=Color("Canvas"),Content=panel};
            panel.Children.Add(Label(Localization.Text("현재 버전 ")+PortableUpdate.Current,20,"Text"));
            var status=Label(Localization.Text("관리자가 지정한 폴더에서 서명된 버전을 확인합니다."),14,"Body");
            panel.Children.Add(status);
            UpdatePolicy policy=null;UpdateManifest candidate=null;
            var check=new Button{Content=Localization.Text("업데이트 확인"),Margin=new Thickness(0,12,0,4)};
            var install=new Button{Content=Localization.Text("다운로드하고 재시작"),IsEnabled=false,Margin=new Thickness(0,4,0,4)};
            var later=new Button{Content=Localization.Text("나중에"),Margin=new Thickness(0,4,0,0)};
            later.Click+=delegate{win.Close();};
            check.Click+=async delegate{
                check.IsEnabled=install.IsEnabled=false;
                try{
                    policy=UpdatePolicy.Read();
                    candidate=await Task.Run(()=>PortableUpdate.Check(policy));
                    int cmp=new Version(candidate.Version).CompareTo(PortableUpdate.Current);
                    status.Text=cmp==0?Localization.Text("현재 버전이 최신입니다."):cmp<0?Localization.Text("이전 버전은 설치할 수 없습니다."):candidate.Version+Localization.Text(" 버전\n")+candidate.Notes+Localization.Text("\n검사 후 앱을 종료하고 교체합니다.");
                    install.IsEnabled=cmp>0;
                }catch(Exception e){status.Text=e.GetBaseException().Message;}
                finally{check.IsEnabled=true;}
            };
            bool staging=false;
            win.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(staging)e.Cancel=true;};
            install.Click+=async delegate{
                if(UpdateBusy()){status.Text=Localization.Text("작업이 끝나면 설치할 수 있습니다.");return;}
                check.IsEnabled=install.IsEnabled=later.IsEnabled=false;staging=true;
                try {
                    string exe=Assembly.GetExecutingAssembly().Location;
                    if(!String.Equals(Path.GetFileName(exe),"OpenDot.exe",StringComparison.OrdinalIgnoreCase))throw new IOException(Localization.Text("OpenDot.exe 이름으로 실행하세요."));
                    string stage=await Task.Run(()=>PortableUpdate.Stage(policy,candidate,Path.GetDirectoryName(exe),exe));
                    if(closing || UpdateBusy())throw new IOException(Localization.Text("작업이 진행 중이라 재시작을 연기했습니다."));
                    Data.Save(path);
                    PortableUpdate.ApplyAfterExit(stage);staging=false;win.Close();Exit();
                }catch(Exception e){status.Text=e.GetBaseException().Message;staging=false;check.IsEnabled=install.IsEnabled=later.IsEnabled=true;}
            };
            panel.Children.Add(check);panel.Children.Add(install);panel.Children.Add(later);win.ShowDialog();
        }
    }
}
