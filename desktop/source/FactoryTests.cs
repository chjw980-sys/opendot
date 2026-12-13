using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace OpenDot {
    internal static class FactoryTests {
        static void Check(bool ok,string label){if(!ok)throw new Exception("Factory: "+label);}
        static string GenerateFixture(string input){
            var server=new TcpListener(IPAddress.Loopback,0);server.Start();
            try{
                var port=((IPEndPoint)server.LocalEndpoint).Port;
                var clientJob=Task.Run(async delegate{
                    var profile=new ApiProfile{Address="http://127.0.0.1:"+port+"/v1",Model="synthetic",Key="test-only"};
                    var messages=FactoryModel.Generation(input);
                    using(var cancel=new CancellationTokenSource(5000))return await FactoryModel.Reply(profile,messages,cancel.Token);
                });
                var accept=server.AcceptTcpClientAsync();
                if(!accept.Wait(5000))throw new Exception("Factory fixture connection timed out");
                using(var socket=accept.Result)using(var stream=socket.GetStream()){
                    socket.ReceiveTimeout=5000;socket.SendTimeout=5000;
                    var headers=new StringBuilder();
                    while(headers.Length<16384){int next=stream.ReadByte();if(next<0)throw new EndOfStreamException();headers.Append((char)next);if(next==10 && headers.ToString().EndsWith("\r\n\r\n"))break;}
                    var head=headers.ToString();Check(head.StartsWith("POST /v1/chat/completions "),"configured endpoint");
                    if(head.IndexOf("Expect: 100-continue",StringComparison.OrdinalIgnoreCase)>=0){
                        byte[] ack=Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");stream.Write(ack,0,ack.Length);
                    }
                    var len=head.Split('\n').First(s=>s.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase)).Split(':')[1];
                    var body=new byte[int.Parse(len.Trim())];int read=0;
                    while(read<body.Length){int count=stream.Read(body,read,body.Length-read);if(count==0)throw new EndOfStreamException();read+=count;}
                    var json=new JavaScriptSerializer();
                    var req=(Dictionary<string,object>)json.DeserializeObject(Encoding.UTF8.GetString(body));
                    Check(!req.ContainsKey("tools") && !req.ContainsKey("functions") && (string)req["model"]=="synthetic","text-only call");
                    var msgs=(object[])req["messages"];Check((string)((Dictionary<string,object>)msgs.Last())["content"]==input,"approved input");
                    string content=json.Serialize(new{name="Editor",role="Edit supplied text",steps="Read, edit, check",output="Plain text"});
                    var response=Encoding.UTF8.GetBytes(json.Serialize(new{choices=new[]{new{message=new{role="assistant",content=content}}}}));
                    var h=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: "+response.Length+"\r\nConnection: close\r\n\r\n");
                    stream.Write(h,0,h.Length);stream.Write(response,0,response.Length);stream.Flush();
                }
                return clientJob.GetAwaiter().GetResult();
            }finally{server.Stop();}
        }
        internal static async Task VerifyEngine(string engine,string directory,ApiProfile profile){
            var catalog=new FactoryCatalog();
            var agent=catalog.Register(FactoryModel.Parse(GenerateFixture("Create an editor.")),null);
            Directory.CreateDirectory(directory);string session=null;
            using(var stop=new CancellationTokenSource(TimeSpan.FromSeconds(70))){
                string reply=await OpenCode.Send(engine,directory,null,FactoryModel.ApprovedPrompt(agent,"Edit this synthetic text.",null),id=>session=id,delegate{},stop.Token,profile).ConfigureAwait(false);
                if(!OpenCode.ValidSession(session) || String.IsNullOrWhiteSpace(reply))throw new Exception("Factory first turn");
                string first=session;
                reply=await OpenCode.Send(engine,directory,session,FactoryModel.ApprovedPrompt(agent,"Continue.",session),id=>session=id,delegate{},stop.Token,profile).ConfigureAwait(false);
                if(session!=first || String.IsNullOrWhiteSpace(reply))throw new Exception("Factory session continuity");
            }
        }
        internal static void Run(){
            var raw=GenerateFixture("Create a copy editor.");
            var proposed=FactoryModel.Parse(raw);
            Check(!proposed.Approved(),"generated preview has no approval");
            bool rejected=false;try{FactoryModel.Parse(raw.Replace("{","{\"permission\":\"filesystem\","));}catch(InvalidDataException){rejected=true;}Check(rejected,"extra fields blocked");
            var store=new FactoryCatalog();
            var agent=store.Register(proposed,null);
            Check(agent.Approved() && agent.Version==1,"registration");
            var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".opendot-test");
            try{
                store.Save(file);var reopened=FactoryCatalog.Read(file);agent=reopened.Agents.Single();
                Check(agent.Approved()&&!Encoding.UTF8.GetString(File.ReadAllBytes(file)).Contains("Edit supplied text"),"protected round trip");
                Check(FactoryModel.ApprovedPrompt(agent,"Edit text",null).Contains(agent.Steps) && FactoryModel.ApprovedPrompt(agent,"Again","ses_test")=="Again","isolated first turn and continued prompt");
                var stale=agent.Approval;agent.Steps="Different steps";Check(!agent.Approved(),"unreviewed edit invalidates approval");
                var approved=reopened.Register(agent,agent.Id);Check(approved.Version==2 && approved.Approved() && approved.Approval!=stale,"edited version reapproval");
                reopened.Agents.Remove(approved);reopened.Save(file);Check(FactoryCatalog.Read(file).Agents.Count==0,"revoke");
            }finally{if(File.Exists(file))File.Delete(file);}
        }
    }
}


