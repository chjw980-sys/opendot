using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace OpenDot {
    internal static class MonitorTests {
        internal static void Run(){
            var g=new MonitorSubscription{Session="ses_B",Folder=@"C:\lab",Since=100};
            var row=new Dictionary<string,object>{{"response","msg_one"},{"part","text"},{"role","assistant"}};
            if(MonitorReader.Accept(g,row)||MonitorReader.State(row)!="답변 생성 중")throw new Exception("monitor fragments");
            row["part"]="tool";row["tool"]="running";
            if(MonitorReader.Accept(g,row)||MonitorReader.State(row)!="도구 실행 중")throw new Exception("monitor tool");
            row["finish"]="tool-calls";row["completed"]=200L;
            if(MonitorReader.Accept(g,row))throw new Exception("monitor intermediate completion");
            row["finish"]="stop";row["completed"]=99L;
            if(MonitorReader.Accept(g,row))throw new Exception("monitor baseline");
            row["completed"]=201L;
            if(!MonitorReader.Accept(g,row)||MonitorReader.Accept(g,row))throw new Exception("monitor duplicate final");
            var json=new JavaScriptSerializer();
            var restored=json.Deserialize<MonitorSubscription>(json.Serialize(g));
            if(MonitorReader.Accept(restored,row))throw new Exception("monitor restart");
            row["error"]="MessageAbortedError";
            if(MonitorReader.State(row)!="중단" || MonitorReader.Accept(g,row))throw new Exception("monitor interruption");
            row["error"]="APIError";
            if(MonitorReader.State(row)!="오류")throw new Exception("monitor error");
        }
    }
}
