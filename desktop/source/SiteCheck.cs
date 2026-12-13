using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace OpenDot {
    internal static class SiteCheck {
        internal static async Task VerifyConversation(string engine,ApiProfile profile,CancellationToken stop){
            var folder=Path.Combine(Path.GetTempPath(),"opendot-connection-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try{
                using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop)){
                    timeout.CancelAfter(TimeSpan.FromSeconds(90));
                    string session=null;
                    await OpenCode.Send(engine,folder,null,"This is a connection test. Reply OK.",id=>session=id,delegate{},timeout.Token,profile);
                    if(!OpenCode.ValidSession(session))throw new InvalidDataException("Missing test session");
                    var previous=session;
                    await OpenCode.Send(engine,folder,session,"Connection test follow-up. Reply OK.",id=>session=id,delegate{},timeout.Token,profile);
                    if(previous!=session)throw new InvalidDataException("Session changed during connection test");
                }
            }finally{
                try{Directory.Delete(folder,false);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
