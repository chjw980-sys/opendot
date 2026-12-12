using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace OpenDot {
    internal sealed class MonitorSubscription {
        public string Folder {get;set;}
        public string Session {get;set;}
        public long Since {get;set;}
        public List<string> Seen {get;set;}
        public bool Alerts {get;set;}
        public MonitorSubscription(){Seen=new List<string>();Alerts=true;}
    }
    internal static class MonitorReader {
        // Encode inputs as SQLite literals without interpolating command-line or SQL syntax.
        static string Literal(string value){return "CAST(X'"+BitConverter.ToString(Encoding.UTF8.GetBytes(value)).Replace("-","")+"' AS TEXT)";}
        static string Match(string folder){return "replace(s.directory,char(92),'/')="+Literal(folder.Replace((char)92,'/'))+" COLLATE NOCASE AND s.time_archived IS NULL";}
        static string Match(MonitorSubscription grant){return Match(grant.Folder)+" AND s.id="+Literal(grant.Session);}
        internal static string Discover(string folder){return "SELECT s.id AS session,s.time_updated AS activity FROM session s WHERE "+Match(folder)+" ORDER BY s.time_updated DESC LIMIT 40";}
        internal static string Observe(MonitorSubscription g){
            // Include latest activity plus all final answers in the subscription interval.
            return "SELECT m.id AS response,json_extract(m.data,'$.role') AS role,json_extract(m.data,'$.finish') AS finish,"+
                "json_extract(m.data,'$.time.completed') AS completed,json_extract(m.data,'$.error.name') AS error,"+
                "max(m.time_updated,coalesce(p.time_updated,0)) AS activity,json_extract(p.data,'$.type') AS part,"+
                "json_extract(p.data,'$.state.status') AS tool FROM session s JOIN message m ON m.session_id=s.id "+
                "LEFT JOIN part p ON p.id=(SELECT pp.id FROM part pp WHERE pp.message_id=m.id ORDER BY pp.time_updated DESC,pp.id DESC LIMIT 1) "+
                "WHERE "+Match(g)+" AND (m.id=(SELECT mm.id FROM message mm WHERE mm.session_id=s.id ORDER BY mm.time_created DESC,mm.id DESC LIMIT 1) "+
                "OR (json_extract(m.data,'$.finish')='stop' AND json_extract(m.data,'$.time.completed')>="+g.Since.ToString(CultureInfo.InvariantCulture)+")) ORDER BY m.time_created,m.id";
        }
        internal static string ReadAnswer(MonitorSubscription g,string response){
            return "SELECT substr(json_extract(p.data,'$.text'),1,65536) AS body FROM session s JOIN message m ON m.session_id=s.id JOIN part p ON p.message_id=m.id WHERE "+
                Match(g)+" AND m.id="+Literal(response)+" AND json_extract(m.data,'$.role')='assistant' AND json_extract(m.data,'$.finish')='stop' AND json_extract(p.data,'$.type')='text' ORDER BY p.time_created,p.id LIMIT 32";
        }
        internal static async Task<Dictionary<string,object>[]> Query(string engine,string sql,CancellationToken stop){
            if(engine==null)throw new IOException();
            var start=new ProcessStartInfo(engine,"db --pure --format json \""+sql+"\""){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8
            };
            using(var proc=new Process{StartInfo=start})
            using(var timer=CancellationTokenSource.CreateLinkedTokenSource(stop)){
                timer.CancelAfter(12000);proc.Start();
                using(timer.Token.Register(delegate{try{if(!proc.HasExited)proc.Kill();}catch(InvalidOperationException){}})){
                    var drain=proc.StandardError.BaseStream.CopyToAsync(Stream.Null);
                    string json=await proc.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
                    await drain.ConfigureAwait(false);await Task.Run((Action)proc.WaitForExit).ConfigureAwait(false);timer.Token.ThrowIfCancellationRequested();
                    if(proc.ExitCode!=0)throw new IOException();
                    return new JavaScriptSerializer{MaxJsonLength=12*1024*1024}.Deserialize<Dictionary<string,object>[]>(json);
                }
            }
        }
        internal static string Get(Dictionary<string,object> row,string key){object v;return row.TryGetValue(key,out v)?Convert.ToString(v,CultureInfo.InvariantCulture):"";}
        internal static long Number(Dictionary<string,object> row,string key){long n;return long.TryParse(Get(row,key),out n)?n:0;}
        internal static string State(Dictionary<string,object> r){
            var error=Get(r,"error");
            if(error.IndexOf("Abort",StringComparison.OrdinalIgnoreCase)>=0)return "중단";
            if(error.Length>0)return "오류";
            if(Get(r,"role")!="assistant")return "응답 대기";
            if(Get(r,"finish")=="stop" && Number(r,"completed")>0)return "완료";
            if(Get(r,"part")=="tool" && Get(r,"tool")=="running")return "도구 실행 중";
            if(Get(r,"part")=="text" && Number(r,"completed")==0)return "답변 생성 중";
            return "상태 불명";
        }
        internal static bool Accept(MonitorSubscription g,Dictionary<string,object> row){
            string id=Get(row,"response");
            if(id.Length==0 || State(row)!="완료" || Number(row,"completed")<g.Since || g.Seen.Contains(id))return false;
            g.Seen.Add(id);return true;
        }
    }
}

