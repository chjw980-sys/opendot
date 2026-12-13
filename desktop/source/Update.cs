using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using Microsoft.Win32;

[assembly: AssemblyVersion("1.2.0.0")]

namespace OpenDot {
    internal sealed class UpdateManifest {
        public string Product {get;set;}
        public string Platform {get;set;}
        public string File {get;set;}
        public string Version {get;set;}
        public string Sha256 {get;set;}
        public string Notes {get;set;}
    }

    internal sealed class UpdatePolicy {
        internal string Channel, PublicKey;
        internal static UpdatePolicy Read() {
            using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\OpenDot\PortableUpdate")) {
                string channel=key==null?null:key.GetValue("ChannelDirectory") as string;
                string publicKey=key==null?null:key.GetValue("RsaPublicKeyXml") as string;
                if(String.IsNullOrWhiteSpace(channel)||String.IsNullOrWhiteSpace(publicKey)||!Path.IsPathRooted(channel))
                    throw new InvalidOperationException(Localization.Text("관리자가 승인한 업데이트 폴더와 서명 공개키가 필요합니다."));
                return new UpdatePolicy{Channel=Path.GetFullPath(channel),PublicKey=publicKey};
            }
        }
        internal UpdateManifest ReadManifest(string directory) {
            byte[] bytes=LimitedFile(Path.Combine(directory,"manifest.json"),65536);
            byte[] signature=LimitedFile(Path.Combine(directory,"manifest.sig"),1024);
            using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))) {
                rsa.PersistKeyInCsp=false;
                rsa.FromXmlString(PublicKey);
                if(rsa.KeySize<2048 || !rsa.VerifyData(bytes,CryptoConfig.MapNameToOID("SHA256"),signature))
                    throw new InvalidDataException(Localization.Text("매니페스트 서명이 일치하지 않습니다."));
            }
            var m=new JavaScriptSerializer().Deserialize<UpdateManifest>(new UTF8Encoding(false,true).GetString(bytes));
            Version version;
            if(m==null || m.Product!="OpenDot" || m.Platform!="windows-x64-portable" || m.File!="OpenDot.exe" ||
                !Version.TryParse(m.Version,out version) || version.Revision<0 || m.Sha256==null ||
                m.Sha256.Length!=64 || !m.Sha256.All(Uri.IsHexDigit))
                throw new InvalidDataException(Localization.Text("호환되는 Portable 업데이트 형식이 아닙니다."));
            return m;
        }
        internal static byte[] LimitedFile(string file,int limit) {
            using(var stream=File.OpenRead(file)) {
                if(stream.Length<1 || stream.Length>limit)throw new InvalidDataException(Localization.Text("업데이트 파일 크기를 확인하세요."));
                using(var reader=new BinaryReader(stream))return reader.ReadBytes((int)stream.Length);
            }
        }
        internal static void VerifyPayload(UpdateManifest m,string file) {
            using(var stream=File.OpenRead(file))
            using(var sha=SHA256.Create()) {
                string hash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
                if(!String.Equals(hash,m.Sha256,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(Localization.Text("실행 파일 해시가 일치하지 않습니다."));
                var assembly=AssemblyName.GetAssemblyName(file);
                if(assembly.Name!="OpenDot" || assembly.Version!=new Version(m.Version))
                    throw new InvalidDataException(Localization.Text("실행 파일 버전 또는 제품이 매니페스트와 다릅니다."));
            }
        }
    }

    internal static class PortableUpdate {
        const string MutexName=@"Local\OpenDotHomeDesktop";
        static string Self {get{return Assembly.GetExecutingAssembly().Location;}}
        static string UserRoot {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenDot-Home");}}
        internal static Version Current {get{return Assembly.GetExecutingAssembly().GetName().Version;}}
        static string Area(string root){return Path.Combine(root,".opendot-updates");}
        static string Marker(string root){return Path.Combine(Area(root),"pending");}
        static string Backup(string data,string stage){return Path.Combine(data,"update-backups",Path.GetFileName(stage));}
        static readonly string[] DataFiles={"journal.xml","api-profile.bin","appearance.txt","factory-agents.bin","language.txt","journal.knowledge.xml","subscriptions.json"};
        static string[] StateFiles(string root) {
            var review=Path.Combine(root,"file-reviews");
            if(!Directory.Exists(review))return DataFiles;
            if((File.GetAttributes(review)&FileAttributes.ReparsePoint)!=0)throw new IOException(Localization.Text("연결된 검토 폴더는 백업할 수 없습니다."));
            return DataFiles.Concat(Directory.GetFiles(review,"*.xml").Select(f=>Path.Combine("file-reviews",Path.GetFileName(f)))).ToArray();
        }
        static readonly object CheckLock=new object();
        static DateTime retryAt;
        static int failures;
        internal static UpdateManifest Check(UpdatePolicy policy) {
            lock(CheckLock) {
                if(DateTime.UtcNow<retryAt)throw new IOException(Localization.Text("잠시 뒤 업데이트 폴더를 다시 확인하세요."));
                try {var result=policy.ReadManifest(policy.Channel);failures=0;return result;}
                catch(IOException){failures=Math.Min(6,failures+1);retryAt=DateTime.UtcNow.AddSeconds(1<<failures);throw;}
            }
        }
        static void Copy(string source,string target) {
            using(var input=File.OpenRead(source))
            using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                input.CopyTo(output);output.Flush(true);
            }
        }
        internal static string Stage(UpdatePolicy policy,UpdateManifest approved,string root,string oldExe) {
            if(File.Exists(Path.Combine(root,"installer-managed.txt")))throw new IOException(Localization.Text("설치형 앱은 설치 패키지로 업데이트하세요. Use the installer to update this edition."));
            if(File.Exists(Marker(root)))throw new IOException(Localization.Text("이전 업데이트의 복구가 필요합니다."));
            string stage=Path.Combine(Area(root),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            Copy(Path.Combine(policy.Channel,"manifest.json"),Path.Combine(stage,"manifest.json"));
            Copy(Path.Combine(policy.Channel,"manifest.sig"),Path.Combine(stage,"manifest.sig"));
            var staged=policy.ReadManifest(stage);
            if(staged.Version!=approved.Version || staged.Sha256!=approved.Sha256 || staged.Notes!=approved.Notes ||
                new Version(staged.Version)<=AssemblyName.GetAssemblyName(oldExe).Version)
                throw new InvalidDataException(Localization.Text("확인한 후보가 바뀌었거나 현재 버전보다 낮습니다."));
            string payload=Path.Combine(stage,"candidate.exe");
            Copy(Path.Combine(policy.Channel,staged.File),payload);
            UpdatePolicy.VerifyPayload(staged,payload);
            Copy(oldExe,Path.Combine(stage,"helper.exe"));
            return stage;
        }
        static string Digest(string file){
            using(var input=File.OpenRead(file))using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(input));
        }
        static byte[] ReceiptScope(string root,string stage){
            return Encoding.UTF8.GetBytes(Path.GetFullPath(root).ToUpperInvariant()+"|"+Path.GetFileName(stage));
        }
        static string PreviousDigest(string root,string stage,string data){
            byte[] bytes=ProtectedData.Unprotect(UpdatePolicy.LimitedFile(Path.Combine(Backup(data,stage),"rollback.receipt"),8192),ReceiptScope(root,stage),DataProtectionScope.CurrentUser);
            return Encoding.ASCII.GetString(bytes);
        }
        static void StartHelper(string stage,string command) {
            string root=Directory.GetParent(stage).Parent.FullName;
            string expected=(command=="--portable-recover")?PreviousDigest(root,stage,UserRoot):Digest(Self);
            using(var locked=File.OpenRead(Path.Combine(stage,"helper.exe"))){
                if(Digest(Path.Combine(stage,"helper.exe"))!=expected)throw new InvalidDataException(Localization.Text("복구 도구의 신원을 확인할 수 없습니다."));
            var process=Process.Start(new ProcessStartInfo(Path.Combine(stage,"helper.exe"),command+" "+Process.GetCurrentProcess().Id){UseShellExecute=false});
            process.Dispose();}
        }
        internal static void ApplyAfterExit(string stage){StartHelper(stage,"--portable-apply");}
        static string Pending(string root) {
            if(!File.Exists(Marker(root)))return null;
            string id=Encoding.ASCII.GetString(UpdatePolicy.LimitedFile(Marker(root),32));
            Guid guid;
            if(!Guid.TryParseExact(id,"N",out guid))throw new IOException(Localization.Text("업데이트 복구 기록을 확인하세요."));
            return Path.Combine(Area(root),id);
        }
        internal static bool RecoverInterrupted() {
            string root=Path.GetDirectoryName(Self),stage=Pending(root);
            if(stage==null)return false;
            StartHelper(stage,"--portable-recover");return true;
        }
        static void AtomicCopy(string source,string target) {
            string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            Copy(source,temp);
            try {if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);}
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
        internal static void Restore(string root,string stage,string data) {
            string backup=Backup(data,stage);
            string previous=Path.Combine(stage,"previous.exe");
            using(var locked=File.OpenRead(previous)){
                if(Digest(previous)!=PreviousDigest(root,stage,data))throw new InvalidDataException(Localization.Text("이전 실행 파일 신원을 확인할 수 없습니다."));
                AtomicCopy(previous,Path.Combine(root,"OpenDot.exe"));
            }
            foreach(string file in StateFiles(data).Union(StateFiles(backup))) {
                string from=Path.Combine(backup,file),to=Path.Combine(data,file);
                if(File.Exists(from)){Directory.CreateDirectory(Path.GetDirectoryName(to));AtomicCopy(from,to);}
                else if(File.Exists(to))File.Delete(to);
            }
            File.Delete(Marker(root));
        }
        internal static void Install(string root,string stage,string data,UpdatePolicy policy,Func<string,string,bool> health) {
            string target=Path.Combine(root,"OpenDot.exe"),candidate=Path.Combine(stage,"candidate.exe");
            var m=policy.ReadManifest(stage);
            if(new Version(m.Version)<=AssemblyName.GetAssemblyName(target).Version)
                throw new InvalidDataException(Localization.Text("동일하거나 이전 버전입니다."));
            // Keep the signed bytes locked until the atomic replacement finishes.
            using(var guard=File.OpenRead(candidate)) {
                UpdatePolicy.VerifyPayload(m,candidate);
                string backup=Backup(data,stage);
                Directory.CreateDirectory(backup);
                foreach(string file in StateFiles(data)){
                    string source=Path.Combine(data,file),destination=Path.Combine(backup,file);
                    if(!File.Exists(source))continue;
                    if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException(Localization.Text("연결된 상태 파일은 백업할 수 없습니다."));
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));Copy(source,destination);
                }
                Copy(target,Path.Combine(stage,"previous.exe"));
                string previousHash=Digest(Path.Combine(stage,"previous.exe"));
                if(previousHash!=Digest(target) || previousHash!=Digest(Path.Combine(stage,"helper.exe")))throw new IOException(Localization.Text("현재 실행 파일이 바뀌었습니다."));
                using(var receipt=new FileStream(Path.Combine(backup,"rollback.receipt"),FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    byte[] proof=ProtectedData.Protect(Encoding.ASCII.GetBytes(previousHash),ReceiptScope(root,stage),DataProtectionScope.CurrentUser);
                    receipt.Write(proof,0,proof.Length);receipt.Flush(true);
                }
                string markerTemp=Path.Combine(stage,"pending.tmp");
                using(var marker=new FileStream(markerTemp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    var id=Encoding.ASCII.GetBytes(Path.GetFileName(stage));marker.Write(id,0,id.Length);marker.Flush(true);
                }
                File.Move(markerTemp,Marker(root));
                try {
                    AtomicCopy(candidate,target);
                    if(!health(target,data))throw new InvalidDataException(Localization.Text("첫 실행 데이터 검사에 실패했습니다."));
                    File.Delete(Marker(root));
                } catch {Restore(root,stage,data);throw;}
            }
        }
        internal static bool Probe(string exe,string data) {
            var start=new ProcessStartInfo(exe,"--portable-health"){UseShellExecute=false};
            start.EnvironmentVariables["OPENDOT_HEALTH_DATA"]=data;
            using(var proc=Process.Start(start)) {
                if(!proc.WaitForExit(30000)){proc.Kill();proc.WaitForExit();return false;}
                return proc.ExitCode==0;
            }
        }
        internal static bool Dispatch(string[] args,out int result) {
            result=0;
            if(args.Length==0)return false;
            if(args.Length==1 && args[0]=="--portable-health") {
                try {
                    string data=Environment.GetEnvironmentVariable("OPENDOT_HEALTH_DATA")??UserRoot;
                    Journal.Load(Path.Combine(data,"journal.xml"));
                    ApiProfile.Load(Path.Combine(data,"api-profile.bin"));
                    KnowledgeStore.Read(Path.Combine(data,"journal.knowledge.xml"));
                    var catalog=FactoryCatalog.Read(Path.Combine(data,"factory-agents.bin"));
                    if(catalog.Agents==null || catalog.Agents.Any(a=>a==null || !a.Approved()))throw new InvalidDataException();
                    string language=Path.Combine(data,"language.txt");
                    if(File.Exists(language) && !new[]{"ko","en"}.Contains(File.ReadAllText(language).Trim()))throw new InvalidDataException();
                    string theme=Path.Combine(data,"appearance.txt");
                    if(File.Exists(theme) && !new[]{"light","dark","system"}.Contains(File.ReadAllText(theme).Trim()))throw new InvalidDataException();
                    string grants=Path.Combine(data,"subscriptions.json");
                    if(File.Exists(grants) && new JavaScriptSerializer{MaxJsonLength=12*1024*1024}.Deserialize<MonitorSubscription[]>(File.ReadAllText(grants))==null)throw new InvalidDataException();
                    string reviews=Path.Combine(data,"file-reviews");
                    if(Directory.Exists(reviews))new GuardedEdit(reviews).All();
                } catch {result=1;}
                return true;
            }
            if(args.Length!=2 || (args[0]!="--portable-apply" && args[0]!="--portable-recover"))return false;
            try {
                int parentPid=int.Parse(args[1]);
                try{using(var parent=Process.GetProcessById(parentPid))if(!parent.WaitForExit(30000))throw new IOException(Localization.Text("앱이 종료되지 않아 업데이트를 연기했습니다."));}
                catch(ArgumentException){/* Parent already exited. */}
                string stage=Path.GetDirectoryName(Self);
                var area=Directory.GetParent(stage);
                Guid id;
                if(area==null || area.Name!=".opendot-updates" || !Guid.TryParseExact(Path.GetFileName(stage),"N",out id) ||
                    !String.Equals(Path.GetFileName(Self),"helper.exe",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(Localization.Text("업데이트가 준비되지 않았습니다."));
                string root=area.Parent.FullName;
                bool restart=false;
                try {
                    using(var mutex=new Mutex(false,MutexName)) {
                        bool held;try{held=mutex.WaitOne(30000);}catch(AbandonedMutexException){held=true;}
                        if(!held)throw new IOException(Localization.Text("OpenDot이 사용 중이라 설치를 연기했습니다."));
                        try {
                            if(args[0]=="--portable-apply"){
                                if(Pending(root)!=null)throw new IOException(Localization.Text("이전 업데이트를 먼저 복구하세요."));
                                restart=true;
                                Install(root,stage,UserRoot,UpdatePolicy.Read(),Probe);
                            } else if(Pending(root)==stage){Restore(root,stage,UserRoot);restart=true;}
                        } finally {mutex.ReleaseMutex();}
                    }
                } finally {
                    if(restart && !File.Exists(Marker(root)))Process.Start(Path.Combine(root,"OpenDot.exe"));
                }
            } catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,Localization.Text("OpenDot 업데이트"));result=1;}
            return true;
        }
    }
}







