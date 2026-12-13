using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OpenDot {
    internal sealed partial class Desktop {
        void RenderDiscovery(Window w,StackPanel list,KnowledgeStore k,List<Entry> entries,DateTime now,Func<string,bool> matches,Action<Entry> source,Action refresh){
            var groups=k.Groups(entries,now).Where(g=>k.Decision(g.Key)!="거절" && matches(Localization.Text(g.Key))).ToList();
            foreach(var group in groups){
                var g=group;string decision=k.Decision(g.Key);
                var card=FeatureCard(list,Localization.Text(g.Key),FText("최근 14일의 허용된 요청","Consented requests in the last 14 days"));
                double interval=(g.Max(e=>e.Created)-g.Min(e=>e.Created)).TotalDays/(g.Count()-1);
                FeatureMetrics(card,FeatureValue(FText("요청 횟수","Requests"),g.Count()),FeatureValue(FText("평균 간격","Mean interval"),String.Format(FText("{0:0.#}일","{0:0.#} days"),interval)),FeatureValue(FText("검토 상태","Review"),decision==""?FText("새 추천","New"):Localization.Text(decision)));
                var evidence=FeatureFold(card,FText("근거 기록","Source records")+" ("+g.Count()+")");foreach(var row in g)FeatureSource(evidence,row,"");
                var actions=new WrapPanel();card.Children.Add(actions);
                FeatureAction(actions,Localization.Text("계획 열기"),delegate{
                    k.Decide(g.Key,"수락",now);SaveKnowledge();
                    MessageBox.Show(w,Localization.Text("1. 원본에서 성공 결과를 확인합니다.\n2. Agent · Skill에서 정의와 권한을 검토합니다.\n3. 등록한 뒤 입력 두 개로 결과를 확인합니다."),Localization.Text("추천 계획 · ")+g.Key);refresh();
                },true);
                FeatureAction(actions,Localization.Text("보류"),delegate{k.Decide(g.Key,"보류",now);SaveKnowledge();refresh();},false);
                FeatureAction(actions,Localization.Text("같은 제안 숨기기"),delegate{k.Decide(g.Key,"거절",now);SaveKnowledge();refresh();},false);
            }
            if(groups.Count==0)FeatureCard(list,FText("반복 추천이 없습니다","No recurring task suggestions"),FText("최근 14일 안에 같은 목적의 허용 기록이 두 건 이상이면 근거와 함께 표시됩니다.","Suggestions appear when at least two consented records have the same purpose within 14 days."));
            if(k.Choices.Any(x=>x.Choice=="거절"))FeatureAction(list,Localization.Text("숨긴 추천 다시 표시"),delegate{k.Choices.RemoveAll(x=>x.Choice=="거절");SaveKnowledge();refresh();},false);
        }
        void RenderPairs(Window owner,StackPanel list,KnowledgeStore k,List<Entry> entries,Func<string,bool> matches,Action refresh){
            var factory=FeatureCard(list,FText("모델 에이전트","Model agents"),FText("승인한 정의와 절차로 전용 OpenCode 대화를 엽니다.","Start a dedicated OpenCode chat using an approved role and procedure."));
            FactoryPanel(owner,factory,matches,refresh);
            var imports=FeatureCard(list,FText("로컬 목록 도구","Local list tools"),FText("두 목록을 이 PC에서 비교합니다. 등록할 정의의 입력과 권한을 먼저 검토하세요.","Compare two lists on this PC. Review the definition and its permissions before registration."));
            imports.Children.Add(ActionButton(Localization.Text("Skill 정의 가져오기"),delegate{
                var picker=new Microsoft.Win32.OpenFileDialog{Filter="OpenDot Skill|*.odskill"};
                if(picker.ShowDialog(owner)!=true)return;
                try{
                    if(new FileInfo(picker.FileName).Length>4096)throw new IOException(Localization.Text("정의가 너무 큽니다."));
                    var op=KnowledgeStore.ReadManifest(File.ReadAllText(picker.FileName));
                    var row=entries.FirstOrDefault(e=>e.State=="done" && KnowledgeStore.Intent(e)==op);
                    if(row==null){MessageBox.Show(owner,Localization.Text("같은 연산의 성공 기록을 먼저 기억으로 허용하세요."));return;}
                    if(MessageBox.Show(owner,Localization.Text(op)+Localization.Text(" · 직접 입력한 두 목록만 메모리에서 처리합니다. 이 정의를 등록할까요?"),Localization.Text("Skill 권한 검토"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                    k.Register(row,op);SaveKnowledge();refresh();
                }catch(Exception e){MessageBox.Show(owner,e.Message,Localization.Text("정의 가져오기"));}
            }));
            foreach(var g in k.Groups(entries,DateTime.Now).Where(g=>k.Decision(g.Key)=="수락" && matches(g.Key))){
                if(g.Key!="공통 행 찾기" && g.Key!="목록 변경 비교")continue;
                var source=g.FirstOrDefault(e=>e.State=="done");if(source==null||k.Pairs.Any(p=>p.Pattern==KnowledgeStore.Key(g.Key)))continue;
                var op=g.Key;
                imports.Children.Add(ActionButton(Localization.Text(op)+Localization.Text(" · 정의 검토"),delegate{
                    string text=Localization.Text("Agent 역할 · ")+Localization.Text(op)+Localization.Text("\nSkill v1 · 줄 앞뒤 공백 제거 후 두 목록의 ")+(op=="공통 행 찾기"?Localization.Text("공통 행을 반환"):Localization.Text("추가·삭제·유지 항목을 비교"))+Localization.Text("\n입력 · 직접 입력한 텍스트 2개\n권한 · 앱 메모리에서만 계산\n성공 출처 · ")+source.Title;
                    if(MessageBox.Show(owner,text,Localization.Text("Agent와 Skill 한 쌍 등록 승인"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                    k.Register(source,op);SaveKnowledge();refresh();
                }));
            }
            foreach(var pair in k.Pairs.Where(p=>entries.Any(e=>e.Id==p.Source)&&matches(p.Operation)).ToList()){
                var p=pair;var tool=FeatureCard(list,Localization.Text(p.Operation),FText("승인된 내장 Skill","Approved local skill")+"  ·  v"+p.Version);
                var actions=new WrapPanel();tool.Children.Add(actions);
                var row=entries.First(e=>e.Id==p.Source);
                FeatureSource(tool,row,FText("등록 근거","Registration source"));
                FeatureAction(actions,Localization.Text("두 목록으로 호출"),delegate{
                    var box=new StackPanel{Margin=new Thickness(18)};var dialog=KnowledgeDialog(owner,Localization.Text(p.Operation),box);
                    var a=KnowledgeInput("",true);var b=KnowledgeInput("",true);Field(box,Localization.Text("목록 A · 한 줄에 한 항목"),a);Field(box,Localization.Text("목록 B"),b);
                    var result=Label("",15,"Text");
                    box.Children.Add(ActionButton(Localization.Text("입력 두 개에 대해 로컬 실행 승인"),delegate{
                        try{result.Text=k.Invoke(p,Data.Items,a.Text,b.Text);}catch(InvalidOperationException ex){result.Text=ex.Message;}
                    }));box.Children.Add(result);dialog.ShowDialog();
                },true);
                actions.Children.Add(ActionButton(Localization.Text("Skill 정의 내보내기"),delegate{
                    var picker=new Microsoft.Win32.SaveFileDialog{Filter="OpenDot Skill|*.odskill",FileName="OpenDot-Skill.odskill"};
                    if(picker.ShowDialog(owner)==true)try{File.WriteAllText(picker.FileName,KnowledgeStore.Manifest(p.Operation));}catch(IOException e){MessageBox.Show(owner,e.Message);}
                }));
                actions.Children.Add(ActionButton(Localization.Text("등록 철회"),delegate{k.Pairs.Remove(p);SaveKnowledge();refresh();}));
            }
        }
        void RenderBrief(Window owner,StackPanel list,KnowledgeStore k,List<Entry> entries,DateTime now,Func<string,bool> matches,Action<Entry> source,Action refresh){
            var day=FeatureCard(list,FeatureDate(now),null);
            var period=Options(Localization.Text("출근 브리핑"),Localization.Text("퇴근 브리핑"),Localization.Text("최근 7일"));day.Children.Add(period);
            var results=new StackPanel();day.Children.Add(results);
            Action update=delegate{
                results.Children.Clear();
                foreach(var e in entries.Where(e=>matches(e.Title))){
                    bool pending=KnowledgeStore.Pending(e);
                    if(period.SelectedIndex==0 && !pending)continue;
                    if(period.SelectedIndex==1 && !pending && e.Created.Date!=now.Date)continue;
                    if(period.SelectedIndex==2 && (e.Created.Date<now.Date.AddDays(-6)||e.Created.Date>now.Date))continue;
                    var row=e;results.Children.Add(ActionButton((pending && row.Created.Date<now.Date?Localization.Text("이월 · "):"")+State(row)+" · "+row.Title,delegate{InspectSource(owner,row);}));
                }
                if(results.Children.Count==0)results.Children.Add(Label(Localization.Text("이 기간에 해당하는 업무가 없어요."),14,"Muted"));
            };
            period.SelectionChanged+=delegate{update();};update();
            var agenda=FeatureCard(list,Localization.Text("오늘 직접 입력한 일정"),null);
            foreach(var schedule in k.Agenda.Where(s=>s.Day.Date==now.Date && matches(s.Title)).ToList()){
                var item=schedule;agenda.Children.Add(Label(item.Title,14,"Body"));agenda.Children.Add(ActionButton(Localization.Text("일정 삭제"),delegate{k.Agenda.Remove(item);SaveKnowledge();refresh();}));
            }
            var input=KnowledgeInput("",false);agenda.Children.Add(input);
            agenda.Children.Add(ActionButton(Localization.Text("오늘 일정 추가"),delegate{
                if(String.IsNullOrWhiteSpace(input.Text))return;
                k.Agenda.Add(new AgendaItem{Day=now.Date,Title=input.Text.Trim(),Id=Guid.NewGuid().ToString("N")});SaveKnowledge();refresh();
            }));
            var settings=FeatureFold(list,FText("브리핑 알림 설정","Briefing reminders"));
            var hours=Enumerable.Range(0,24).Select(h=>h.ToString("00")+Localization.Text("시")).ToArray();
            var am=Options(hours);var pm=Options(hours);am.SelectedIndex=k.Morning;pm.SelectedIndex=k.Evening;
            var enabled=new CheckBox{Content=Localization.Text("앱 실행 중 출근·퇴근 브리핑 알림"),IsChecked=k.NotifyBrief};settings.Children.Add(enabled);
            Field(settings,Localization.Text("출근 시각"),am);Field(settings,Localization.Text("퇴근 시각"),pm);
            settings.Children.Add(ActionButton(Localization.Text("알림 설정 저장"),delegate{
                if(am.SelectedIndex>=pm.SelectedIndex){MessageBox.Show(owner,Localization.Text("퇴근은 출근 이후 시각으로 선택하세요."));return;}
                k.NotifyBrief=enabled.IsChecked==true;k.Morning=am.SelectedIndex;k.Evening=pm.SelectedIndex;SaveKnowledge();
            }));
        }
        void RenderReuse(StackPanel list,KnowledgeStore k,List<Entry> entries,Func<string,bool> matches,Action<Entry> source){
            var byId=entries.ToDictionary(e=>e.Id);
            var links=k.Memory.Where(m=>byId.ContainsKey(m.Id)&&m.Confirmed&&!String.IsNullOrWhiteSpace(m.Condition)).ToList();
            foreach(var solved in links.Where(m=>byId[m.Id].State=="done")){
                foreach(var target in links.Where(m=>KnowledgeStore.Pending(byId[m.Id]) &&
                    !String.Equals(m.Project,solved.Project,StringComparison.OrdinalIgnoreCase) &&
                    String.Equals(m.Condition,solved.Condition,StringComparison.OrdinalIgnoreCase))){
                    var title=solved.Project+" → "+target.Project+" · "+solved.Condition;
                    if(!matches(title))continue;
                    var card=FeatureCard(list,title,null);card.Children.Add(Label(Localization.Text("사용자가 확인한 적용 조건이 같아요. 대상의 버전·입력 구조를 확인한 뒤 같은 검증을 반복하세요."),14,"Body"));
                    FeatureSource(card,byId[solved.Id],FText("해결 기록","Solution"));FeatureSource(card,byId[target.Id],FText("적용 대상","Target"));
                }
            }
        }
        void RenderMetrics(Window owner,StackPanel list,KnowledgeStore k,List<Entry> entries,DateTime now){
            var month=KnowledgeInput(now.ToString("yyyy-MM"),false);Field(list,Localization.Text("집계 월 · YYYY-MM"),month);
            var summary=FeatureCard(list,FText("월간 요약","Monthly overview"),null);
            var info=Label("",16,"Text");list.Children.Add(info);
            var refs=new StackPanel();list.Children.Add(refs);
            Func<string> report=delegate{
                DateTime start;
                if(!DateTime.TryParseExact(month.Text,"yyyy-MM",CultureInfo.InvariantCulture,DateTimeStyles.None,out start) || start.Year==9999)return null;
                var end=start.AddMonths(1);var rows=entries.Where(e=>e.Created>=start&&e.Created<end).ToList();
                var current=new HashSet<string>(k.Groups(entries,DateTime.Now).Select(g=>KnowledgeStore.Key(g.Key)));
                var decisions=k.Choices.Where(c=>c.Updated>=start&&c.Updated<end&&current.Contains(c.Key)).ToList();
                int accepts=decisions.Count(c=>c.Choice=="수락");
                summary.Children.Clear();
                FeatureMetrics(summary,FeatureValue(FText("허용한 업무","Tasks"),rows.Count),FeatureValue(FText("완료","Completed"),rows.Count(e=>e.State=="done")),FeatureValue(FText("검토 대기","In review"),rows.Count(e=>e.State=="review")));
                FeatureMetrics(summary,FeatureValue(FText("추천 결정","Decisions"),decisions.Count),FeatureValue(FText("수락","Accepted"),accepts),FeatureValue(FText("수락률","Acceptance"),decisions.Count==0?"—":(100d*accepts/decisions.Count).ToString("0.#")+"%"));
                refs.Children.Clear();
                foreach(var e in rows){var row=e;FeatureSource(refs,row,FText("원본","Source"));}
                return String.Format(Localization.Text("집계 월\t{0}\n허용한 업무\t{1}\n완료\t{2}\n검토 대기\t{3}\n현재 근거가 있는 추천 결정\t{4}\n수락\t{5}\n수락률\t{6}\n토큰·실측 절감 시간\t미측정"),month.Text,rows.Count,rows.Count(e=>e.State=="done"),rows.Count(e=>e.State=="review"),decisions.Count,accepts,decisions.Count==0?Localization.Text("집계 불가"):(100d*accepts/decisions.Count).ToString("0.#")+"%");
            };
            Action show=delegate{refs.Children.Clear();summary.Children.Clear();info.Text=report()==null?Localization.Text("연도와 월을 확인하세요."):FText("토큰과 절감 시간은 측정하지 않았어요.","Tokens and time saved are unmeasured.");};
            month.TextChanged+=delegate{show();};show();
            list.Children.Add(ActionButton(Localization.Text("표시된 집계 항목을 텍스트로 저장…"),delegate{
                var text=report();if(text==null)return;
                var save=new Microsoft.Win32.SaveFileDialog{Filter=Localization.Text("텍스트 파일|*.txt"),FileName="OpenDot-"+month.Text+".txt"};
                if(save.ShowDialog(owner)==true)try{File.WriteAllText(save.FileName,text,new System.Text.UTF8Encoding(true));}catch(IOException){MessageBox.Show(owner,Localization.Text("파일을 쓸 수 없습니다."));}catch(UnauthorizedAccessException){MessageBox.Show(owner,Localization.Text("선택한 파일의 권한을 확인하세요."));}
            }));
        }
    }
}
