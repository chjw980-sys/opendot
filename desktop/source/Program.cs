using System;
using System.IO;
using System.Threading;
using System.Windows;


namespace OpenDot {
    static class Program {
        [STAThread]
        static int Main(string[] args) {
            Localization.Load(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenDot-Home","journal.xml"));
            int updateResult; if(PortableUpdate.Dispatch(args,out updateResult))return updateResult;
            if(args.Length==2 && args[0]=="--self-test")return Smoke.Run(args[1]);
            using(var instance=new Mutex(false,@"Local\OpenDotHomeDesktop")) {
                bool held;
                try { held=instance.WaitOne(0); } catch(AbandonedMutexException) { held=true; }
                if(!held){MessageBox.Show(Localization.Text("OpenDot이 실행 중입니다. 알림 영역에서 오늘의 업무를 여세요."),"OpenDot");return 0;}
                try {
                    if(PortableUpdate.RecoverInterrupted())return 0;
                    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenDot-Home","journal.xml");
                    var desktop=new Desktop(app,path);
                    desktop.Start(true);
                    return app.Run();
                } catch(Exception ex) {
                    MessageBox.Show(Localization.Text("OpenDot을 실행할 수 없습니다.\n")+ex.GetBaseException().Message,"OpenDot");
                    return 1;
                } finally { instance.ReleaseMutex(); }
            }
        }
    }
}



