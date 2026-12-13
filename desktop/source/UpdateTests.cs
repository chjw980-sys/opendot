using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.CSharp;

namespace OpenDot {
    internal static class UpdateTests {
        internal static void Run(string lab){
            var channel=Path.Combine(lab,"channel");var install=Path.Combine(lab,"installation");var data=Path.Combine(lab,"data");
            foreach(var dir in new[]{channel,install,data})Directory.CreateDirectory(dir);
            var old=Path.Combine(install,"OpenDot.exe");var payload=Path.Combine(channel,"OpenDot.exe");
            File.Copy(Assembly.GetExecutingAssembly().Location,payload);
            using(var compiler=new CSharpCodeProvider()){
                var options=new CompilerParameters{OutputAssembly=old,GenerateExecutable=true};
                var result=compiler.CompileAssemblyFromSource(options,"[assembly:System.Reflection.AssemblyVersion(\"0.9.0.0\")] class Program {static void Main(){}}");
                if(result.Errors.HasErrors)throw new Exception("fixture compilation");
            }
            string hash;using(var sha=SHA256.Create())using(var file=File.OpenRead(payload))hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
            using(var rsa=new RSACryptoServiceProvider(2048,new CspParameters(24))){
                rsa.PersistKeyInCsp=false;
                var policy=new UpdatePolicy{PublicKey=rsa.ToXmlString(false),Channel=channel};
                var m=new UpdateManifest{Product="OpenDot",Platform="windows-x64-portable",File="OpenDot.exe",Version=PortableUpdate.Current.ToString(),Sha256=hash,Notes="fixture"};
                var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(m));
                var manifest=Path.Combine(channel,"manifest.json");File.WriteAllBytes(manifest,bytes);
                File.WriteAllBytes(Path.Combine(channel,"manifest.sig"),rsa.SignData(bytes,CryptoConfig.MapNameToOID("SHA256")));
                File.AppendAllText(manifest," ");bool rejected=false;try{policy.ReadManifest(channel);}catch(InvalidDataException){rejected=true;}
                if(!rejected)throw new Exception("modified manifest accepted");File.WriteAllBytes(manifest,bytes);
                var stage=PortableUpdate.Stage(policy,m,install,old);
                var journal=Path.Combine(data,"journal.xml");File.WriteAllText(journal,"fixture");rejected=false;
                try{PortableUpdate.Install(install,stage,data,policy,delegate{File.WriteAllText(journal,"changed");return false;});}catch(InvalidDataException){rejected=true;}
                if(!rejected || File.ReadAllText(journal)!="fixture" || AssemblyName.GetAssemblyName(old).Version!=new Version(0,9,0,0))throw new Exception("rollback");
                stage=PortableUpdate.Stage(policy,m,install,old);
                new Journal().Save(journal);
                PortableUpdate.Install(install,stage,data,policy,PortableUpdate.Probe);
                if(AssemblyName.GetAssemblyName(old).Version!=PortableUpdate.Current)throw new Exception("install");
            }
        }
    }
}

