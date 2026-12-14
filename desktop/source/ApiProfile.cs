using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace OpenDot {
    internal sealed class ApiProfile {
        public string Address {get;set;}
        public string Key {get;set;}
        public string Model {get;set;}
        static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
        internal static ApiProfile Detect(){
            return new ApiProfile{
                Address=Environment.GetEnvironmentVariable("OPENAI_BASE_URL")??Environment.GetEnvironmentVariable("OPENAI_API_BASE"),
                Key=Environment.GetEnvironmentVariable("OPENAI_API_KEY"),
                Model=Environment.GetEnvironmentVariable("OPENAI_MODEL")
            };
        }
        internal void Validate(){
            Uri uri;
            if(!Uri.TryCreate(Address,UriKind.Absolute,out uri) || !(uri.Scheme=="https" || (uri.Scheme=="http" && uri.IsLoopback)) ||
                uri.UserInfo!="" || uri.Query!="" || uri.Fragment!="" || Address.Contains("{"))
                throw new ArgumentException(Localization.Text("HTTPS 기본 주소를 입력하세요. 로컬 서버는 HTTP도 사용할 수 있어요."));
            Address=uri.AbsoluteUri.TrimEnd('/');
            const string suffix="/chat/completions";
            if(Address.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))Address=Address.Substring(0,Address.Length-suffix.Length);
            if(String.IsNullOrWhiteSpace(Model) || !Regex.IsMatch(Model,@"\A[A-Za-z0-9._:/-]{1,200}\z"))
                throw new ArgumentException(Localization.Text("공급자가 지정한 모델 ID를 입력하세요."));
            if(String.IsNullOrWhiteSpace(Key) || Key.Contains("\r") || Key.Contains("\n"))
                throw new ArgumentException(Localization.Text("API 키를 확인하세요."));
        }
        internal static ApiProfile Load(string file){
            if(!File.Exists(file))return null;
            var bytes=ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser);
            return Json.Deserialize<ApiProfile>(Encoding.UTF8.GetString(bytes));
        }
        internal void Save(string file){
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+"."+Guid.NewGuid().ToString("N");
            try{
                File.WriteAllBytes(temp,ProtectedData.Protect(Encoding.UTF8.GetBytes(Json.Serialize(this)),null,DataProtectionScope.CurrentUser));
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        internal async Task Probe(CancellationToken stop){
            using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false})){
                client.Timeout=TimeSpan.FromSeconds(25);
                client.MaxResponseContentBufferSize=1024*1024;
                client.DefaultRequestHeaders.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",Key);
                var payload=Json.Serialize(new {model=Model,messages=new[]{new {role="user",content="Reply OK."}},stream=false});
                using(var body=new StringContent(payload,Encoding.UTF8,"application/json"))
                using(var response=await client.PostAsync(Address+"/chat/completions",body,stop)){
                    int code=(int)response.StatusCode;
                    if(!response.IsSuccessStatusCode)throw new ArgumentException("HTTP "+code+" · "+(code==401||code==403?Localization.Text("키와 모델 접근 권한을 확인하세요."):code==404?Localization.Text("주소와 모델명을 확인하세요."):Localization.Text("공급자의 요청 처리 상태를 확인하세요.")));
                    var result=Json.DeserializeObject(await response.Content.ReadAsStringAsync()) as Dictionary<string,object>;
                    object choices,msg,content;
                    var list=result!=null && result.TryGetValue("choices",out choices)?choices as object[]:null;
                    var first=list!=null && list.Length>0?list[0] as Dictionary<string,object>:null;
                    var message=first!=null && first.TryGetValue("message",out msg)?msg as Dictionary<string,object>:null;
                    if(message==null || !message.TryGetValue("content",out content) || String.IsNullOrWhiteSpace(content as string))
                        throw new ArgumentException(Localization.Text("모델의 텍스트 답변을 확인하지 못했어요."));
                }
            }
        }
        internal void Apply(ProcessStartInfo start){
            var id="opendot-api/"+Model;
            var provider=new {npm="@ai-sdk/openai-compatible",name="OpenDot API",options=new {baseURL=Address,apiKey="{env:OPENDOT_PROVIDER_KEY}"},models=new Dictionary<string,object>{{Model,new {name=Model}}}};
            start.EnvironmentVariables["OPENDOT_PROVIDER_KEY"]=Key;
            start.EnvironmentVariables["OPENCODE_CONFIG_CONTENT"]=Json.Serialize(new {model=id,small_model=id,enabled_providers=new[]{"opendot-api"},provider=new Dictionary<string,object>{{"opendot-api",provider}}});
            start.Arguments+=" --model "+id;
        }
    }

    internal sealed partial class Desktop {
        string ProfileFile {get{return Path.Combine(Path.GetDirectoryName(path),"api-profile.bin");}}
        void OpenSettings(){
            if(sending)return;
            ApiProfile saved=null;
            bool unreadable=false;
            try{saved=ApiProfile.Load(ProfileFile);}catch(Exception){unreadable=true;}
            var initial=saved??ApiProfile.Detect();
            var box=new StackPanel{Margin=new Thickness(24)};
            var dialog=new Window{Title=Localization.Text("OpenDot 설정"),Owner=Workspace,Width=460,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Color("Canvas"),FontFamily=Workspace.FontFamily,Content=new Border{Margin=new Thickness(14),CornerRadius=new CornerRadius(20),Background=Color("Surface"),BorderBrush=Color("Line"),BorderThickness=new Thickness(1),Child=box}};
            box.Children.Add(Label(Localization.Text("모델 연결"),22,"Text"));
            box.Children.Add(Label(Localization.Text("OpenAI 호환 API의 기본 주소와 모델 ID를 입력하세요."),14,"Body"));
            var address=new TextBox{Text=initial.Address??"",AcceptsReturn=false,Padding=new Thickness(10),ToolTip=Localization.Text("https://호스트/v1")};
            var key=new PasswordBox{Password=initial.Key??"",Padding=new Thickness(10)};
            var model=new TextBox{Text=initial.Model??"",AcceptsReturn=false,Padding=new Thickness(10)};
            foreach(var pair in new[]{Tuple.Create<string,Control>(Localization.Text("API 주소"),address),Tuple.Create<string,Control>(Localization.Text("API 키"),key),Tuple.Create<string,Control>(Localization.Text("모델명"),model)}){
                box.Children.Add(new Label{Content=pair.Item1,Target=pair.Item2,Padding=new Thickness(0,8,0,3)});box.Children.Add(pair.Item2);
            }
            var status=Label(unreadable?Localization.Text("저장된 연결을 읽을 수 없어요. 다시 입력해 주세요."):saved!=null?Localization.Text("저장된 연결입니다."):initial.Address!=null||initial.Model!=null||initial.Key!=null?Localization.Text("환경변수에서 찾은 값을 채웠어요. 주소와 모델을 확인하세요."):Localization.Text("테스트하면 입력한 주소로 짧은 확인 메시지를 보냅니다."),13,"Muted");
            box.Children.Add(status);
            var submit=new Button{Content=Localization.Text("연결 테스트 후 저장"),Background=Color("Accent"),Foreground=Color("OnAccent")};box.Children.Add(submit);
            using(var cancel=new CancellationTokenSource()){
                dialog.Closed+=delegate{cancel.Cancel();};
                submit.Click+=async delegate{
                    box.IsEnabled=false;status.Text=Localization.Text("모델 응답을 확인하고 있어요…");
                    try{
                        var profile=new ApiProfile{Address=address.Text.Trim(),Key=key.Password.Trim(),Model=model.Text.Trim()};
                        profile.Validate();await profile.Probe(cancel.Token);cancel.Token.ThrowIfCancellationRequested();
                        profile.Save(ProfileFile);
                        if(saved==null || saved.Address!=profile.Address || saved.Model!=profile.Model){Data.ChatThread=null;Data.EngineSession=null;Commit();}
                        saved=profile;status.Text=Localization.Text("연결됐어요. 저장한 모델로 대화할 수 있어요.");
                    }catch(ArgumentException e){status.Text=e.Message;}
                    catch(OperationCanceledException){status.Text=Localization.Text("응답 시간이 초과됐어요.");}
                    catch(HttpRequestException){status.Text=Localization.Text("주소, 네트워크 연결, 인증서를 확인하세요.");}
                    catch(Exception){status.Text=Localization.Text("응답 형식 또는 설정 파일의 저장 권한을 확인하세요.");}
                    finally{box.IsEnabled=true;}
                };
                var engineTest=new Button{Content=Localization.Text("OpenCode 연결 점검"),Margin=new Thickness(0,8,0,0),ToolTip=Localization.Text("입력한 모델로 짧은 시험 대화 두 건을 보내 같은 세션의 응답을 확인합니다.")};
                box.Children.Add(engineTest);
                engineTest.Click+=async delegate{
                    box.IsEnabled=false;
                    try{
                        var profile=new ApiProfile{Address=address.Text.Trim(),Key=key.Password.Trim(),Model=model.Text.Trim()};
                        profile.Validate();
                        if(engine==null)throw new InvalidOperationException();
                        status.Text=Localization.Text("OpenCode에서 시험 대화 두 건을 확인하고 있어요…");
                        await SiteCheck.VerifyConversation(engine,profile,cancel.Token);
                        status.Text=Localization.Text("OpenCode 연결 확인 완료 · 같은 세션에서 답변 두 건을 받았어요.");
                    }catch(ArgumentException e){status.Text=e.Message;}
                    catch(OperationCanceledException){status.Text=Localization.Text("OpenCode 연결 점검이 중단되었거나 시간이 초과됐어요.");}
                    catch(Exception){status.Text=Localization.Text("OpenCode 대화 실패 · 엔진 실행 권한, 모델 권한, 연결 설정을 확인하세요.");}
                    finally{box.IsEnabled=true;}
                };
                dialog.ShowDialog();
            }
        }
    }
}

