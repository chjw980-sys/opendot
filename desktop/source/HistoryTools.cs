using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace OpenDot {
    internal sealed partial class Desktop {
        KnowledgeStore knowledge;
        string KnowledgePath {get{return Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+".knowledge.xml");}}
        KnowledgeStore Knowledge {get{return knowledge??(knowledge=KnowledgeStore.Read(KnowledgePath));}}
        void SaveKnowledge(){Knowledge.Save(KnowledgePath);}
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct LastInput {public uint Size, Time;}
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LastInput info);
        void InitializeKnowledge(){
            var clock=new DispatcherTimer{Interval=TimeSpan.FromMinutes(1)};
            clock.Tick+=delegate{
                try{
                    if(!File.Exists(KnowledgePath) || closing || sending)return;
                    var k=Knowledge;
                    var info=new LastInput{Size=8};
                    bool idle=GetLastInputInfo(ref info) && unchecked((uint)Environment.TickCount-info.Time)>=60000;
                    int prior=k.DreamPosition, size=k.Memory.Count;
                    int indexed=k.IdleBatch(Data.Items,sending,idle,8,DateTime.Now);
                    bool changed=indexed>0 || size!=k.Memory.Count || prior!=k.DreamPosition;
                    string due=Data.Quiet?null:k.BriefDue(DateTime.Now);
                    if(changed || due!=null)SaveKnowledge();
                    if(due!=null && tray!=null)tray.ShowBalloonTip(4500,"OpenDot",Localization.Text(due)+Localization.Text(" 브리핑을 업무 기록에서 확인하세요."),System.Windows.Forms.ToolTipIcon.Info);
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidOperationException){}
            };
            clock.Start();app.Exit+=delegate{clock.Stop();};
        }
        static TextBox KnowledgeInput(string value,bool multi){
            return new TextBox{Text=value??"",Padding=new Thickness(8),AcceptsReturn=multi,MaxLength=multi?24000:240,
                MinHeight=multi?62:30,MaxHeight=180,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        }
        static void Field(StackPanel p,string caption,UIElement element){p.Children.Add(Label(caption,13,"Body"));p.Children.Add(element);}
        static ComboBox Options(params string[] values){return new ComboBox{ItemsSource=values,SelectedIndex=0,Margin=new Thickness(0,2,0,6)};}
        static Window KnowledgeDialog(Window owner,string title,StackPanel content){
            return new Window{Owner=owner,Title=title,Width=600,Height=620,MaxHeight=SystemParameters.WorkArea.Height,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=owner.FontFamily,Background=Color("Canvas"),
                Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        }
        void InspectSource(Window owner,Entry e){
            var content=new StackPanel{Margin=new Thickness(18)};
            content.Children.Add(Label(e.Title,20,"Text"));content.Children.Add(Label(e.Created.ToString("yyyy-MM-dd HH:mm")+" · "+State(e),13,"Muted"));
            if(e.Prompt!=null)content.Children.Add(Label(e.Prompt,15,"Text"));
            content.Children.Add(Label(e.Body,15,"Body"));
            var dialog=KnowledgeDialog(owner,Localization.Text("원본 업무 기록"),content);dialog.ShowDialog();
        }
        void EditMemory(Window owner,Entry source){
            var k=Knowledge;var old=k.Memory.Find(x=>x.Id==source.Id);
            var box=new StackPanel{Margin=new Thickness(18)};
            var dialog=KnowledgeDialog(owner,Localization.Text("기억 범위 설정"),box);
            box.Children.Add(Label(source.Title,20,"Text"));
            box.Children.Add(Label(Localization.Text("이 기록을 내 PC의 추천·관계·브리핑에 사용합니다. 원본은 그대로 두고 기억에서 제외할 수 있어요."),14,"Body"));
            var project=KnowledgeInput(old==null?"":old.Project,false);Field(box,Localization.Text("프로젝트 이름"),project);
            var condition=KnowledgeInput(old==null?"":old.Condition,false);Field(box,Localization.Text("적용 조건 · 다른 프로젝트와 대조할 원인이나 입력 조건"),condition);
            var kinds=new[]{"업무","기술","오류","해결책","선호"};var kind=Options(kinds.Select(Localization.Text).ToArray());if(old!=null)kind.SelectedIndex=Math.Max(0,Array.IndexOf(kinds,old.Kind));Field(box,Localization.Text("관계 유형"),kind);
            var note=KnowledgeInput(old==null?"":old.Note,false);Field(box,Localization.Text("기억할 내용 · 비밀값은 제외하세요"),note);
            var confirmed=new CheckBox{Content=Localization.Text("관계와 적용 조건을 직접 확인했어요"),IsChecked=old!=null&&old.Confirmed};box.Children.Add(confirmed);
            box.Children.Add(ActionButton(Localization.Text("이 출처의 기억 사용에 동의하고 저장"),delegate{
                if(String.IsNullOrWhiteSpace(project.Text)){project.Focus();return;}
                k.Memory.RemoveAll(x=>x.Id==source.Id);
                k.Memory.Add(new MemoryLink{Id=source.Id,Project=project.Text.Trim(),Condition=condition.Text.Trim(),Kind=kinds[kind.SelectedIndex],Note=note.Text.Trim(),Confirmed=confirmed.IsChecked==true});
                SaveKnowledge();dialog.Close();
            }));
            if(old!=null)box.Children.Add(ActionButton(Localization.Text("동의 철회 및 파생 기억 삭제"),delegate{k.Forget(source.Id);SaveKnowledge();dialog.Close();}));
            dialog.ShowDialog();
        }
        void ComposeImproved(Window owner,Entry source){
            var box=new StackPanel{Margin=new Thickness(18)};var dialog=KnowledgeDialog(owner,Localization.Text("프롬프트 검토"),box);
            string initial=source==null?Find<TextBox>("ChatInput").Text:(source.Prompt??source.Title);
            var original=KnowledgeInput(initial,true);Field(box,Localization.Text("원문"),original);
            var draft=KnowledgeInput(KnowledgeStore.Improve(initial),true);Field(box,Localization.Text("제안 · 대괄호 항목을 수정하거나 삭제하세요"),draft);
            box.Children.Add(ActionButton(Localization.Text("원문에서 개선안 다시 만들기"),delegate{draft.Text=KnowledgeStore.Improve(original.Text);}));
            box.Children.Add(Label(Localization.Text("현재 대화 폴더 · ")+ChatDirectory+Localization.Text("\n문안을 입력창에 넣은 뒤 보내기를 눌러야 전송됩니다."),14,"Body"));
            Action<string> place=delegate(string value){
                if(String.IsNullOrWhiteSpace(value))return;
                var input=Find<TextBox>("ChatInput");
                if(!String.IsNullOrWhiteSpace(input.Text)&& input.Text!=value && MessageBox.Show(dialog,Localization.Text("현재 대화 입력창의 초안을 교체할까요?"),Localization.Text("문안 적용"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                dialog.Close();owner.Close();OpenChat();input.Text=value;
            };
            foreach(var memory in Knowledge.Memory.Where(m=>m.Confirmed && !String.IsNullOrWhiteSpace(m.Note) && Data.Items.Any(e=>!e.Demo && e.Id==m.Id))){
                var m=memory;
                box.Children.Add(ActionButton(Localization.Text("확인된 기억 추가 · ")+m.Project+" · "+m.Note,delegate{
                    if(Knowledge.Memory.Contains(m))draft.AppendText(Localization.Text("\n참고 · ")+m.Note+Localization.Text(" [원본 ")+m.Id+"]");
                }));
            }
            box.Children.Add(ActionButton(Localization.Text("수정한 제안을 대화 입력창에 넣기"),delegate{place(draft.Text);}));
            box.Children.Add(ActionButton(Localization.Text("원문 그대로 입력창에 넣기"),delegate{place(original.Text);}));
            box.Children.Add(ActionButton(Localization.Text("취소"),delegate{dialog.Close();}));dialog.ShowDialog();
        }
        void ShowHistoryTools(){
            try{ShowKnowledgeWindow();}catch(IOException){MessageBox.Show(Workspace,Localization.Text("기록 파일에 접근할 수 없습니다."),Localization.Text("업무 기록"));}
            catch(UnauthorizedAccessException){MessageBox.Show(Workspace,Localization.Text("기록 파일 접근 권한을 확인하세요."),Localization.Text("업무 기록"));}
            catch(InvalidOperationException){MessageBox.Show(Workspace,Localization.Text("기억 파일을 읽을 수 없습니다. 기존 파일을 확인하세요."),Localization.Text("업무 기록"));}
        }
        void ShowKnowledgeWindow(){
            var k=Knowledge;var body=new DockPanel{Background=Color("Canvas")};
            var w=new Window{Owner=Workspace,Title=Localization.Text("업무 기록"),Width=990,Height=710,MinWidth=530,MinHeight=400,MaxWidth=SystemParameters.WorkArea.Width,MaxHeight=SystemParameters.WorkArea.Height,Background=Color("Canvas"),Content=body,FontFamily=Workspace.FontFamily,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var rail=new StackPanel{Margin=new Thickness(14,20,14,12)};
            var side=new Border{Width=208,Background=Color("Surface"),Child=new ScrollViewer{Content=rail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
            DockPanel.SetDock(side,Dock.Left);body.Children.Add(side);
            rail.Children.Add(new Image{Source=Workspace.Icon,Width=40,Height=40,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(9,0,0,6)});
            rail.Children.Add(FeatureTitle(Localization.Text("업무 기록"),21,"Text"));
            var names=new[]{Localization.Text("전체 기록"),Localization.Text("기억과 동의 관리"),Localization.Text("반복 업무 추천"),"Agent · Skill",Localization.Text("출근 · 퇴근 브리핑"),Localization.Text("프로젝트 간 재사용"),Localization.Text("지식 관계"),Localization.Text("월간 생산성"),Localization.Text("프롬프트 개선")};
            var mode=Options(names);mode.Name="FeatureMode";
            var nav=new List<Button>();var icons=new[]{"◷","◇","↻","✦","☀","⇄","◎","▥","✎"};
            for(int i=0;i<names.Length;i++){
                int index=i;var button=ActionButton(icons[i]+"    "+names[i],delegate{mode.SelectedIndex=index;});
                button.HorizontalAlignment=HorizontalAlignment.Stretch;button.HorizontalContentAlignment=HorizontalAlignment.Left;
                button.Padding=new Thickness(11,9,6,9);button.Margin=new Thickness(0,2,0,2);rail.Children.Add(button);nav.Add(button);
            }
            var main=new DockPanel{Margin=new Thickness(26,18,26,18)};body.Children.Add(main);
            var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);main.Children.Add(top);
            top.Children.Add(mode);var heading=FeatureTitle(names[0],28,"Text");top.Children.Add(heading);
            var query=KnowledgeInput("",false);query.Name="FeatureSearch";Field(top,Localization.Text("현재 목록 검색"),query);
            var list=new StackPanel{Name="FeatureRows",Margin=new Thickness(0,12,0,0)};
            var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};main.Children.Add(scroll);
            Action resize=delegate{bool compact=w.ActualWidth<790;side.Visibility=compact?Visibility.Collapsed:Visibility.Visible;mode.Visibility=compact?Visibility.Visible:Visibility.Collapsed;};
            w.SizeChanged+=delegate{resize();};resize();
            Action render=null;
            render=delegate{
                heading.Text=names[mode.SelectedIndex];
                query.Visibility=(mode.SelectedIndex==7)?Visibility.Collapsed:Visibility.Visible;
                ((FrameworkElement)top.Children[top.Children.Count-2]).Visibility=query.Visibility;
                for(int i=0;i<nav.Count;i++){nav[i].Background=Color(i==mode.SelectedIndex?"Accent":"Surface");nav[i].Foreground=Color(i==mode.SelectedIndex?"OnAccent":"Body");}
                list.Children.Clear();var now=DateTime.Now;
                var records=Data.Items.Where(e=>!e.Demo).OrderByDescending(e=>e.Created).ToList();
                var allowed=k.Allowed(records);
                Func<string,bool> matches=s=>(s??"").IndexOf(query.Text,StringComparison.OrdinalIgnoreCase)>=0;
                Action<Entry> source=e=>list.Children.Add(ActionButton(Localization.Text("원본 보기 · ")+e.Title,delegate{InspectSource(w,e);}));
                switch(mode.SelectedIndex){
                    case 0:
                        foreach(var day in records.Where(e=>matches(e.Title+" "+e.Body+" "+e.Prompt)).GroupBy(e=>e.Created.Date)){var card=FeatureCard(list,FeatureDate(day.Key),null);foreach(var row in day)FeatureSource(card,row,State(row));}break;
                    case 1:
                        var pause=new CheckBox{Content=Localization.Text("유휴 기억 색인 일시 정지"),IsChecked=k.PauseDream};list.Children.Add(pause);
                        pause.Click+=delegate{k.PauseDream=pause.IsChecked==true;SaveKnowledge();};
                        list.Children.Add(Label(k.Indexed==default(DateTime)?Localization.Text("아직 유휴 색인 전"):(Localization.Text("최근 유휴 색인 · ")+k.Indexed.ToString("MM.dd HH:mm")),13,"Muted"));
                        foreach(var e in records.Where(e=>matches(e.Title+" "+e.Prompt))){
                            var row=e;bool on=k.Memory.Any(m=>m.Id==row.Id);
                            var card=FeatureCard(list,row.Title,row.Created.ToString("yyyy.MM.dd"));FeatureAction(card,(on?Localization.Text("기억 사용 중"):Localization.Text("사용 동의")),delegate{EditMemory(w,row);render();},!on);
                        }break;
                    case 2: RenderDiscovery(w,list,k,allowed,now,matches,source,render);break;
                    case 3: RenderPairs(w,list,k,allowed,matches,render);break;
                    case 4: RenderBrief(w,list,k,allowed,now,matches,source,render);break;
                    case 5: RenderReuse(list,k,allowed,matches,source);break;
                    case 6:
                        foreach(var group in allowed.Select(e=>new{Entry=e,Link=k.Memory.First(m=>m.Id==e.Id)}).GroupBy(x=>new{x.Link.Project,x.Link.Kind,x.Link.Note,x.Link.Confirmed})){
                            string line=group.Key.Project+" → "+Localization.Text(group.Key.Kind)+" · "+group.Key.Note+(group.Key.Confirmed?Localization.Text(" · 사용자 확인"):Localization.Text(" · 미확인"));
                            if(!matches(line))continue;
                            var relation=FeatureCard(list,group.Key.Project+"   →   "+Localization.Text(group.Key.Kind),group.Key.Note);foreach(var item in group)FeatureSource(relation,item.Entry,group.Key.Confirmed?FText("확인됨","Confirmed"):"");
                        }break;
                    case 7: RenderMetrics(w,list,k,allowed,now);break;
                    case 8:
                        var compose=FeatureCard(list,FText("초안 쓰기","Draft a prompt"),FText("원문과 개선안을 비교하고 대화에 넣을 문안을 고르세요.","Compare the original and the revision before adding one to chat."));
                        FeatureAction(compose,Localization.Text("새 문안 작성"),delegate{ComposeImproved(w,null);},true);
                        var examples=FeatureCard(list,FText("성공 기록에서 시작","Use a successful task"),null);
                        foreach(var e in allowed.Where(e=>e.State=="done" && matches(e.Title))){var row=e;examples.Children.Add(ActionButton(e.Title,delegate{ComposeImproved(w,row);}));}break;
                }
                if(list.Children.Count==0)list.Children.Add(Label(mode.SelectedIndex<2?Localization.Text("해당하는 기록이 없어요."):Localization.Text("표시할 근거가 없어요. ‘기억과 동의 관리’에서 사용할 기록을 선택하세요."),14,"Muted"));
            };
            mode.SelectionChanged+=delegate{query.Clear();render();scroll.ScrollToTop();};query.TextChanged+=delegate{render();};render();w.ShowDialog();
        }
    }
}
