using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Runtime.InteropServices;

namespace OpenDot {
    internal sealed partial class Desktop {
        string ThemeFile {get{return Path.Combine(Path.GetDirectoryName(path),"appearance.txt");}}
        void ApplySavedTheme(){
            if(!File.Exists(ThemeFile))return;
            var value=File.ReadAllText(ThemeFile).Trim();
            bool dark=value=="dark";
            if(value=="system"){
                var preference=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1);
                dark=Object.Equals(preference,0);
            }
            if(!dark)return;
            var keys=new[]{"Canvas","Panel","Surface","Control","Line","Text","Body","Muted","Accent","OnAccent","Progress","Thinking","Done","Error"};
            var values=new[]{"#191918","#222220","#2B2B28","#363632","#484742","#F3F0E9","#DBD8D1","#B1AFA7","#C3B4E2","#26202E","#D9B579","#9DBDCE","#A3C5AD","#E8AA96"};
            for(int i=0;i<keys.Length;i++)app.Resources[keys[i]]=new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(values[i]));
        }
        void SelectTheme(){
            var stack=new StackPanel{Margin=new Thickness(22)};
            var win=new Window{Title=Localization.Text("화면 테마"),Owner=Workspace,Content=stack,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=Workspace.FontFamily,Background=Color("Canvas")};
            stack.Children.Add(Label(Localization.Text("다음 실행부터 적용할 테마"),16,"Text"));
            foreach(var pair in new[]{Tuple.Create(Localization.Text("화이트"),"light"),Tuple.Create(Localization.Text("먹색"),"dark"),Tuple.Create(Localization.Text("Windows 설정 사용"),"system")}){
                var choice=pair;stack.Children.Add(ActionButton(choice.Item1,delegate{
                    try{Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(ThemeFile,choice.Item2);win.Close();}
                    catch(IOException){MessageBox.Show(win,Localization.Text("테마 설정을 저장할 수 없습니다."));}
                }));
            }
            win.ShowDialog();
        }
        [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hWnd,int id,uint modifiers,uint key);
        [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hWnd,int id);
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hWnd);
        bool shortcutInstalled;
        IntPtr previousFocus;
        void InstallCompanionShortcut(){
            if(shortcutInstalled)return;
            var handle=new WindowInteropHelper(Orb).Handle;
            if(!RegisterHotKey(handle,0x44,0x4005,0x4F))return;
            shortcutInstalled=true;
            var hwnd=HwndSource.FromHwnd(handle);
            hwnd.AddHook(delegate(IntPtr window,int msg,IntPtr w,IntPtr l,ref bool handled){
                if(msg==0x0312 && w.ToInt32()==0x44){
                    if(!Panel.IsVisible)previousFocus=GetForegroundWindow();
                    TogglePanel();
                    if(Panel.IsVisible)Panel.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First));
                    handled=true;
                }
                return IntPtr.Zero;
            });
            Panel.IsVisibleChanged+=delegate{if(!Panel.IsVisible && previousFocus!=IntPtr.Zero){SetForegroundWindow(previousFocus);previousFocus=IntPtr.Zero;}};
            Orb.Closed+=delegate{UnregisterHotKey(handle,0x44);};
        }
    }
}
