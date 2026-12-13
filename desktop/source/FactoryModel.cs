using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace OpenDot {
    public sealed class FactoryAgent {
        public string Id, Name, Role, Steps, Output, Approval;
        public int Version;
        internal void Validate(){
            foreach(var item in new[]{Tuple.Create(Name,80),Tuple.Create(Role,1200),Tuple.Create(Steps,3600),Tuple.Create(Output,1200)})
                if(String.IsNullOrWhiteSpace(item.Item1) || item.Item1.Length>item.Item2 || item.Item1.Any(c=>Char.IsControl(c) && c!='\n' && c!='\r' && c!='\t'))
                    throw new InvalidDataException("Invalid agent definition");
        }
        internal string Stamp(){
            var json=new JavaScriptSerializer().Serialize(new[]{Id,Version.ToString(System.Globalization.CultureInfo.InvariantCulture),Name,Role,Steps,Output,"text-only-v1"});
            return KnowledgeStore.Key(json);
        }
        internal bool Approved(){return !String.IsNullOrWhiteSpace(Id) && Version>0 && Approval==Stamp();}
        internal string Instruction(){
            Validate();
            if(!Approved())throw new InvalidDataException("Unapproved definition");
            return "You are a text-only assistant. Answer using only the supplied conversation.\nRole:\n"+Role+"\nProcedure:\n"+Steps+"\nExpected output:\n"+Output;
        }
    }
    public sealed class FactoryCatalog {
        public List<FactoryAgent> Agents=new List<FactoryAgent>();
        internal static FactoryCatalog Read(string file){
            if(!File.Exists(file))return new FactoryCatalog();
            using(var clear=new MemoryStream(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser))){
                return (FactoryCatalog)new XmlSerializer(typeof(FactoryCatalog)).Deserialize(clear);
            }
        }
        internal FactoryAgent Register(FactoryAgent preview,string id){
            preview.Validate();
            var old=Agents.SingleOrDefault(a=>a.Id==id);
            if(id!=null && old==null)throw new InvalidDataException("Unknown agent");
            if(Agents.Any(a=>a!=old && String.Equals(a.Name.Trim(),preview.Name.Trim(),StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Duplicate name");
            var next=new FactoryAgent{Id=old==null?Guid.NewGuid().ToString("N"):old.Id,Version=old==null?1:old.Version+1,
                Name=preview.Name.Trim(),Role=preview.Role.Trim(),Steps=preview.Steps.Trim(),Output=preview.Output.Trim()};
            next.Approval=next.Stamp();
            if(old!=null)Agents.Remove(old);
            Agents.Add(next);return next;
        }
        internal void Save(string file){
            byte[] bytes;
            using(var clear=new MemoryStream()){
                new XmlSerializer(typeof(FactoryCatalog)).Serialize(clear,this);bytes=ProtectedData.Protect(clear.ToArray(),null,DataProtectionScope.CurrentUser);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllBytes(temp,bytes);
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
    internal static class FactoryModel {
        internal static Dictionary<string,string> Message(string role,string content){
            return new Dictionary<string,string>{{"role",role},{"content",content}};
        }
        internal static FactoryAgent Parse(string raw){
            string text=raw.Trim();
            if(text.StartsWith("```json",StringComparison.OrdinalIgnoreCase) && text.EndsWith("```"))text=text.Substring(7,text.Length-10).Trim();
            var obj=new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string,object>;
            string[] keys={"name","role","steps","output"};
            if(obj==null || obj.Count!=4 || keys.Any(k=>!obj.ContainsKey(k)||!(obj[k] is string)))throw new InvalidDataException("Invalid definition fields");
            var agent=new FactoryAgent{Name=(string)obj["name"],Role=(string)obj["role"],Steps=(string)obj["steps"],Output=(string)obj["output"]};agent.Validate();return agent;
        }
        internal static List<Dictionary<string,string>> Generation(string brief){
            if(String.IsNullOrWhiteSpace(brief)||brief.Length>6000)throw new ArgumentException("Invalid brief");
            return new List<Dictionary<string,string>>{Message("system","Design a reusable text-only task agent from the user's brief. Write in the user's language. Return a single JSON object with exactly four string fields: name (max 80 characters), role (max 1200), steps (max 3600), output (max 1200). Do not include executable code, file/network actions, permissions or tool definitions."),Message("user",brief)};
        }
        internal static string ApprovedPrompt(FactoryAgent agent,string user,string session){
            if(String.IsNullOrWhiteSpace(user)||user.Length>6000)throw new ArgumentException("Invalid message");
            string instructions=agent.Instruction();
            if(session!=null && !OpenCode.ValidSession(session))throw new InvalidDataException("Invalid session");
            return session==null?instructions+"\n\nUser input:\n"+user:user;
        }
        internal static async Task<string> Reply(ApiProfile profile,List<Dictionary<string,string>> messages,CancellationToken stop){
            profile.Validate();
            using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
                client.Timeout=TimeSpan.FromSeconds(60);client.MaxResponseContentBufferSize=256*1024;
                client.DefaultRequestHeaders.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",profile.Key);
                var json=new JavaScriptSerializer();
                string payload=json.Serialize(new {model=profile.Model,messages=messages,stream=false});
                using(var body=new StringContent(payload,Encoding.UTF8,"application/json"))
                using(var response=await client.PostAsync(profile.Address+"/chat/completions",body,stop)){
                    if(!response.IsSuccessStatusCode)throw new HttpRequestException("HTTP "+(int)response.StatusCode);
                    var obj=json.DeserializeObject(await response.Content.ReadAsStringAsync()) as Dictionary<string,object>;
                    object choices,record,value;
                    var rows=obj!=null && obj.TryGetValue("choices",out choices)?choices as object[]:null;
                    var first=rows==null?null:rows.FirstOrDefault() as Dictionary<string,object>;
                    var msg=first!=null && first.TryGetValue("message",out record)?record as Dictionary<string,object>:null;
                    if(msg==null || msg.ContainsKey("tool_calls")&&msg["tool_calls"]!=null || msg.ContainsKey("function_call")&&msg["function_call"]!=null ||
                       !msg.TryGetValue("content",out value)||String.IsNullOrWhiteSpace(value as string)||((string)value).Length>16000)
                        throw new InvalidDataException("Expected a bounded text reply");
                    return (string)value;
                }
            }
        }
    }
}

