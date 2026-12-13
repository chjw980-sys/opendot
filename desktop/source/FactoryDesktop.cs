using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace OpenDot {
    internal sealed partial class Desktop {
        static string FText(string ko,string en){return Localization.English?en:ko;}
        string FactoryFile {get{return Path.Combine(Path.GetDirectoryName(path),"factory-agents.bin");}}
        ApiProfile FactoryProfile(){var p=ApiProfile.Load(ProfileFile)??ApiProfile.Detect();p.Validate();return p;}
        static string FactoryError(Exception ex){
            if(ex is OperationCanceledException)return FText("요청이 중단됐거나 시간이 초과됐습니다.","The request was canceled or timed out.");
            if(ex is System.Net.Http.HttpRequestException)return FText("모델 연결 실패 · ","Model connection failed · ")+(ex.Message.StartsWith("HTTP ")?ex.Message:"");
            if(ex is ArgumentException)return FText("모델 연결 설정, 입력 길이 또는 대화 한도를 확인하세요.","Check model settings, input length or conversation limit.");
            if(ex is InvalidDataException)return FText("정의 형식, 이름 중복 또는 응답 형식을 확인하세요.","Check the definition, duplicate name or response format.");
            return FText("저장 파일 또는 모델 응답을 처리할 수 없습니다.","The saved file or model response could not be processed.");
        }
        void FactoryPanel(Window owner,StackPanel list,Func<string,bool> matches,Action refresh){
            list.Children.Add(ActionButton(FText("새 Agent · Skill 설계","Design an agent and skill"),delegate{FactoryEditor(owner,null,refresh);}));
            FactoryCatalog catalog;
            try{catalog=FactoryCatalog.Read(FactoryFile);}catch(Exception ex){list.Children.Add(Label(FactoryError(ex),14,"Error"));return;}
            foreach(var agent in catalog.Agents.Where(a=>a.Approved() && matches(a.Name)).OrderBy(a=>a.Name)){
                var selected=agent;
                list.Children.Add(Label(agent.Name+"  ·  v"+agent.Version,17,"Text"));
                list.Children.Add(Label(agent.Role,14,"Body"));
                var actions=new WrapPanel();list.Children.Add(actions);
                actions.Children.Add(ActionButton(FText("에이전트 대화","Agent chat"),delegate{FactoryChat(owner,selected);}));
                actions.Children.Add(ActionButton(FText("정의 확인·수정","Review or edit"),delegate{FactoryEditor(owner,selected,refresh);}));
                actions.Children.Add(ActionButton(FText("등록 철회","Revoke registration"),delegate{
                    if(MessageBox.Show(owner,selected.Name,FText("에이전트 등록을 철회할까요?","Revoke this agent?"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                    try{var store=FactoryCatalog.Read(FactoryFile);store.Agents.RemoveAll(a=>a.Id==selected.Id);store.Save(FactoryFile);refresh();}catch(Exception ex){MessageBox.Show(owner,FactoryError(ex));}
                }));
            }
        }
        void FactoryEditor(Window owner,FactoryAgent old,Action refresh){
            var box=new StackPanel{Margin=new Thickness(18)};var w=KnowledgeDialog(owner,FText("에이전트 설계","Agent designer"),box);
            var brief=KnowledgeInput("",true);brief.MaxLength=6000;Field(box,FText("모델에 보낼 업무 설명","Task description to send to the model"),brief);
            var generate=new Button{Content=FText("업무 설명을 모델로 보내 정의 제안받기","Send the description and generate a definition")};box.Children.Add(generate);
            var name=KnowledgeInput(old==null?"":old.Name,false);name.MaxLength=80;Field(box,FText("이름","Name"),name);
            var role=KnowledgeInput(old==null?"":old.Role,true);role.MaxLength=1200;Field(box,FText("Agent 역할","Agent role"),role);
            var steps=KnowledgeInput(old==null?"":old.Steps,true);steps.MaxLength=3600;Field(box,FText("Skill 절차","Skill procedure"),steps);
            var output=KnowledgeInput(old==null?"":old.Output,true);output.MaxLength=1200;Field(box,FText("산출물과 검증 기준","Output and verification criteria"),output);
            box.Children.Add(Label(FText("실행 범위 · 입력한 텍스트로 답변 생성. 파일, 터미널, 도구 권한 없음.","Scope · Generate a reply from supplied text. No file, terminal or tool permissions."),13,"Body"));
            var status=Label("",14,"Muted");box.Children.Add(status);
            generate.IsEnabled=brief.Text.Trim().Length>0;
            brief.TextChanged+=delegate{generate.IsEnabled=brief.Text.Trim().Length>0;};
            var register=new Button{Content=FText("표시된 Agent와 Skill을 승인하고 등록","Approve and register this agent and skill")};box.Children.Add(register);
            Action validate=delegate{register.IsEnabled=new[]{name,role,steps,output}.All(field=>!String.IsNullOrWhiteSpace(field.Text));};
            foreach(var field in new[]{name,role,steps,output})field.TextChanged+=delegate{validate();};validate();
            using(var stop=new CancellationTokenSource()){
                w.Closed+=delegate{stop.Cancel();};
                generate.Click+=async delegate{
                    try{
                        var profile=FactoryProfile();var messages=FactoryModel.Generation(brief.Text.Trim());
                        if(MessageBox.Show(w,profile.Address+"\n"+profile.Model+"\n\n"+brief.Text,FText("이 업무 설명을 전송할까요?","Send this task description?"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                        box.IsEnabled=false;status.Text=FText("정의를 생성하고 있어요…","Generating the definition…");
                        var result=FactoryModel.Parse(await FactoryModel.Reply(profile,messages,stop.Token));
                        if(stop.IsCancellationRequested)return;
                        name.Text=result.Name;role.Text=result.Role;steps.Text=result.Steps;output.Text=result.Output;
                        status.Text=FText("제안이 준비됐습니다. 각 필드를 수정한 뒤 등록하세요.","Review or edit the proposal before registration.");
                    }catch(Exception ex){status.Text=FactoryError(ex);}finally{box.IsEnabled=true;}
                };
                register.Click+=delegate{
                    try{
                        var store=FactoryCatalog.Read(FactoryFile);
                        var pair=new FactoryAgent{Name=name.Text,Role=role.Text,Steps=steps.Text,Output=output.Text};
                        if(old!=null && !store.Agents.Any(a=>a.Id==old.Id && a.Approval==old.Approval))throw new InvalidDataException();
                        store.Register(pair,old==null?null:old.Id);store.Save(FactoryFile);w.Close();refresh();
                    }catch(Exception ex){status.Text=FactoryError(ex);}
                };w.ShowDialog();
            }
        }
        void FactoryChat(Window owner,FactoryAgent agent){
            var box=new StackPanel{Margin=new Thickness(18)};var w=KnowledgeDialog(owner,agent.Name+" · "+FText("대화","Chat"),box);
            box.Children.Add(Label(agent.Name+" · v"+agent.Version,20,"Text"));
            box.Children.Add(Label(agent.Role+"\n"+agent.Steps+"\n"+agent.Output,14,"Body"));
            var feed=new StackPanel();box.Children.Add(feed);
            var input=KnowledgeInput("",true);input.MaxLength=6000;Field(box,FText("OpenCode 전용 세션 · 이 대화의 입력을 설정한 모델에 전송합니다.","Dedicated OpenCode session · Send this chat to your configured model."),input);
            var send=new Button{Content=FText("이 대화 전송 승인","Approve and send this chat")};box.Children.Add(send);
            var status=Label("",14,"Muted");box.Children.Add(status);
            string thread="factory-"+Guid.NewGuid().ToString("N");
            string session=null;int turns=0;bool activeRequest=false;
            send.IsEnabled=false;input.TextChanged+=delegate{send.IsEnabled=!activeRequest && input.Text.Trim().Length>0 && turns<12;};
            using(var stop=new CancellationTokenSource()){
                w.Closed+=delegate{stop.Cancel();};
                send.Click+=async delegate{
                    string user=input.Text.Trim();
                    try{
                        var active=FactoryCatalog.Read(FactoryFile).Agents.FirstOrDefault(a=>a.Id==agent.Id);
                        if(active==null || active.Approval!=agent.Approval || !active.Approved())throw new InvalidDataException("Approval changed");
                        var profile=FactoryProfile();
                        if(engine==null || turns>=12)throw new InvalidOperationException();
                        string prompt=FactoryModel.ApprovedPrompt(active,user,session);
                        var directory=Path.Combine(Path.GetDirectoryName(path),"factory-workspace");
                        if(turns==0 && MessageBox.Show(w,profile.Address+"\n"+profile.Model+"\n\n"+user,FText("표시한 정의와 현재 대화를 전송할까요?","Send the displayed definition and this conversation?"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                        activeRequest=true;send.IsEnabled=input.IsEnabled=false;status.Text=FText("모델 응답을 기다리고 있어요…","Waiting for the model…");
                        Directory.CreateDirectory(directory);
                        string reply;
                        using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                            timeout.CancelAfter(TimeSpan.FromMinutes(2));
                            reply=await OpenCode.Send(engine,directory,session,prompt,delegate(string id){session=id;},delegate(bool working){},timeout.Token,profile);
                        }
                        if(stop.IsCancellationRequested)return;
                        var turn=Data.Add(Guid.NewGuid().ToString("N"),agent.Name+" · "+(user.Length>40?user.Substring(0,40):user),"done",reply,false);
                        turn.Prompt=user;turn.Thread=thread;turn.Unread=false;Commit();
                        turns++;
                        feed.Children.Add(Label(user,14,"Muted"));feed.Children.Add(Label(reply,15,"Text"));input.Clear();status.Text="";
                    }catch(Exception ex){status.Text=FactoryError(ex);}finally{activeRequest=false;input.IsEnabled=true;send.IsEnabled=input.Text.Trim().Length>0 && turns<12;}
                };w.ShowDialog();
            }
        }
    }
}


