using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace OpenDot {
    internal sealed class OpenCode {
        internal static string Locate(){
            var custom=Environment.GetEnvironmentVariable("OPENDOT_OPENCODE_EXE");
            if(!String.IsNullOrWhiteSpace(custom))return File.Exists(custom) && Path.IsPathRooted(custom)?custom:null;
            var bundled=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"engine","opencode.exe");
            if(File.Exists(bundled))return bundled;
            foreach(var folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator)){
                var dir=folder.Trim().Trim('"');if(dir.Length==0 || !Path.IsPathRooted(dir))continue;
                var exe=Path.Combine(dir,"opencode.exe");if(File.Exists(exe))return exe;
            }
            return null;
        }
        static string Value(Dictionary<string,object> map,string key){
            object v;return map!=null && map.TryGetValue(key,out v)?v as string:null;
        }
        static Dictionary<string,object> Child(Dictionary<string,object> map,string key){
            object v;return map.TryGetValue(key,out v)?v as Dictionary<string,object>:null;
        }
        internal static bool ValidSession(string id){return id!=null && Regex.IsMatch(id,@"\Ases_[a-zA-Z0-9_-]{1,120}\z");}
        internal static async Task<string> Send(string exe,string project,string session,string prompt,
            Action<string> onSession,Action<bool> onTool,CancellationToken stop,ApiProfile profile=null,Action<string> onText=null){
            var start=new ProcessStartInfo(exe,"run --format json"+(ValidSession(session)?" --session "+session:"")){
                WorkingDirectory=project,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
            };
            if(profile!=null)profile.Apply(start);
                        // Destructive tool operations require the separately reviewed file workflow.
            // Child-only config keeps the user's standalone OpenCode settings intact.
            var serializer=new JavaScriptSerializer();
            string inlineConfig=start.EnvironmentVariables["OPENCODE_CONFIG_CONTENT"];
            var config=String.IsNullOrWhiteSpace(inlineConfig)?new Dictionary<string,object>():serializer.Deserialize<Dictionary<string,object>>(inlineConfig);
            if(config==null)throw new InvalidOperationException(Localization.Text("OpenCode 설정을 확인하세요."));
            const string chatAgent="opendot-reviewed-chat";
            object configuredAgents;
            var agents=config.TryGetValue("agent",out configuredAgents)?configuredAgents as Dictionary<string,object>:null;
            if(agents==null)agents=new Dictionary<string,object>();
            agents[chatAgent]=new {mode="primary",description="OpenDot conversation",permission=new Dictionary<string,string>{{"*","deny"}}};
            config["agent"]=agents;
            start.Arguments+=" --agent "+chatAgent;
            start.EnvironmentVariables["OPENCODE_CONFIG_CONTENT"]=serializer.Serialize(config);
            using(var process=new Process{StartInfo=start}){
                process.Start();
                using(stop.Register(delegate{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}})){
                    // Drain diagnostics separately. They can contain provider configuration.
                    var diagnostics=process.StandardError.BaseStream.CopyToAsync(Stream.Null);
                    var utf8=Encoding.UTF8.GetBytes(prompt);var input=process.StandardInput.BaseStream;
                    await input.WriteAsync(utf8,0,utf8.Length);input.Close();
                    var json=new JavaScriptSerializer{MaxJsonLength=8*1024*1024};
                    var tools=new SessionEvents();
                    var reply=new StringBuilder();bool failed=false,finished=false;
                    var seen=new HashSet<string>();string line;
                    while((line=await process.StandardOutput.ReadLineAsync())!=null){
                        if(!line.TrimStart().StartsWith("{",StringComparison.Ordinal))continue;
                        var evt=json.Deserialize<Dictionary<string,object>>(line);
                        var id=Value(evt,"sessionID");
                        if(ValidSession(id) && id!=session){onSession(id);session=id;}
                        var part=Child(evt,"part");
                        switch(Value(evt,"type")){
                            case "step_start":finished=false;onTool(tools.State=="working");break;
                            case "tool_use":
                                var tool=part==null?null:Child(part,"state");
                                var call=Value(part,"callID")??Value(part,"id");
                                if(call!=null){
                                    if(Value(tool,"status")=="running")tools.ToolStarted(call);
                                    else if(Value(tool,"status")=="completed" || Value(tool,"status")=="error")tools.ToolEnded(call);
                                    onTool(tools.State=="working");
                                }
                                break;
                            case "text":
                                var text=Value(part,"text");var partID=Value(part,"id");
                                if(!String.IsNullOrEmpty(text) && (partID==null || seen.Add(partID))){
                                    if(reply.Length>0)reply.AppendLine();reply.Append(text);
                                    if(onText!=null)onText(reply.ToString());
                                }
                                break;
                            case "error":failed=true;break;
                            case "step_finish":finished=Value(part,"reason")=="stop";break;
                        }
                    }
                    await diagnostics;await Task.Run((Action)process.WaitForExit);stop.ThrowIfCancellationRequested();
                    if(failed || process.ExitCode!=0 || !finished || reply.Length==0)
                        throw new InvalidOperationException(Localization.Text("답변을 끝까지 받지 못했습니다. OpenCode의 모델 연결 및 세션 상태를 확인하세요."));
                    return reply.ToString();
                }
            }
        }
    }
}



