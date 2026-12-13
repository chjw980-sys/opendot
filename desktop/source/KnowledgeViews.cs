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
            foreach(var group in k.Groups(entries,now)){
                var g=group;string decision=k.Decision(g.Key);
                if(decision=="거절" || !matches(g.Key))continue;
                var first=g.Min(e=>e.Created);var last=g.Max(e=>e.Created);
                list.Children.Add(Label(Localization.Text(g.Key)+" · "+g.Count()+Localization.Text("회"),18,"Text"));
                list.Children.Add(Label(String.Format(Localization.Text("최근 14일 · 평균 간격 {0:N1}일 · 절감 시간 미측정 · {1}"),(last-first).TotalDays/(g.Count()-1),decision==""?Localization.Text("새 추천"):Localization.Text(decision)),13,"Body"));
                foreach(var e in g)source(e);
                list.Children.Add(ActionButton(Localization.Text("계획 열기"),delegate{
                    k.Decide(g.Key,"수락",now);SaveKnowledge();
                    MessageBox.Show(w,Localization.Text("1. 원본에서 성공 결과를 확인합니다.\n2. Agent · Skill에서 정의와 권한을 검토합니다.\n3. 등록한 뒤 입력 두 개로 결과를 확인합니다."),Localization.Text("추천 계획 · ")+g.Key);
                    refresh();
                }));
                list.Children.Add(ActionButton(Localization.Text("보류"),delegate{k.Decide(g.Key,"보류",now);SaveKnowledge();refresh();}));
                list.Children.Add(ActionButton(Localization.Text("같은 제안 숨기기"),delegate{k.Decide(g.Key,"거절",now);SaveKnowledge();refresh();}));
            }
            if(k.Choices.Any(x=>x.Choice=="거절"))list.Children.Add(ActionButton(Localization.Text("숨긴 추천 다시 표시"),delegate{k.Choices.RemoveAll(x=>x.Choice=="거절");SaveKnowledge();refresh();}));
        }
        void RenderPairs(Window owner,StackPanel list,KnowledgeStore k,List<Entry> entries,Func<string,bool> matches,Action refresh){
            FactoryPanel(owner,list,matches,refresh);
            list.Children.Add(ActionButton(Localization.Text("Skill 정의 가져오기"),delegate{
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
                list.Children.Add(ActionButton(Localization.Text(op)+Localization.Text(" · 정의 검토"),delegate{
                    string text=Localization.Text("Agent 역할 · ")+Localization.Text(op)+Localization.Text("\nSkill v1 · 줄 앞뒤 공백 제거 후 두 목록의 ")+(op=="공통 행 찾기"?Localization.Text("공통 행을 반환"):Localization.Text("추가·삭제·유지 항목을 비교"))+Localization.Text("\n입력 · 직접 입력한 텍스트 2개\n권한 · 앱 메모리에서만 계산\n성공 출처 · ")+source.Title;
                    if(MessageBox.Show(owner,text,Localization.Text("Agent와 Skill 한 쌍 등록 승인"),MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                    k.Register(source,op);SaveKnowledge();refresh();
                }));
            }
            foreach(var pair in k.Pairs.Where(p=>entries.Any(e=>e.Id==p.Source)&&matches(p.Operation)).ToList()){
                var p=pair;list.Children.Add(Label(Localization.Text(p.Operation)+Localization.Text(" · 내장 로컬 Agent / Skill v")+p.Version,16,"Text"));
                var row=entries.First(e=>e.Id==p.Source);
                list.Children.Add(ActionButton(Localization.Text("등록 근거 · ")+row.Title,delegate{InspectSource(owner,row);}));
                list.Children.Add(ActionButton(Localization.Text("두 목록으로 호출"),delegate{
                    var box=new StackPanel{Margin=new Thickness(18)};var dialog=KnowledgeDialog(owner,Localization.Text(p.Operation),box);
                    var a=KnowledgeInput("",true);var b=KnowledgeInput("",true);Field(box,Localization.Text("목록 A · 한 줄에 한 항목"),a);Field(box,Localization.Text("목록 B"),b);
                    var result=Label("",15,"Text");
                    box.Children.Add(ActionButton(Localization.Text("입력 두 개에 대해 로컬 실행 승인"),delegate{
                        try{result.Text=k.Invoke(p,Data.Items,a.Text,b.Text);}catch(InvalidOperationException ex){result.Text=ex.Message;}
                    }));box.Children.Add(result);dialog.ShowDialog();
                }));
                list.Children.Add(ActionButton(Localization.Text("Skill 정의 내보내기"),delegate{
                    var picker=new Microsoft.Win32.SaveFileDialog{Filter="OpenDot Skill|*.odskill",FileName="OpenDot-Skill.odskill"};
                    if(picker.ShowDialog(owner)==true)try{File.WriteAllText(picker.FileName,KnowledgeStore.Manifest(p.Operation));}catch(IOException e){MessageBox.Show(owner,e.Message);}
                }));
                list.Children.Add(ActionButton(Localization.Text("등록 철회"),delegate{k.Pairs.Remove(p);SaveKnowledge();refresh();}));
            }
        }
        void RenderBrief(Window owner,StackPanel list,KnowledgeStore k,List<Entry> entries,DateTime now,Func<string,bool> matches,Action<Entry> source,Action refresh){
            var period=Options(Localization.Text("출근 브리핑"),Localization.Text("퇴근 브리핑"),Localization.Text("최근 7일"));list.Children.Add(period);
            var results=new StackPanel();list.Children.Add(results);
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
            list.Children.Add(Label(Localization.Text("오늘 직접 입력한 일정"),16,"Text"));
            foreach(var schedule in k.Agenda.Where(s=>s.Day.Date==now.Date && matches(s.Title)).ToList()){
                var item=schedule;list.Children.Add(Label(item.Title,14,"Body"));list.Children.Add(ActionButton(Localization.Text("일정 삭제"),delegate{k.Agenda.Remove(item);SaveKnowledge();refresh();}));
            }
            var input=KnowledgeInput("",false);list.Children.Add(input);
            list.Children.Add(ActionButton(Localization.Text("오늘 일정 추가"),delegate{
                if(String.IsNullOrWhiteSpace(input.Text))return;
                k.Agenda.Add(new AgendaItem{Day=now.Date,Title=input.Text.Trim(),Id=Guid.NewGuid().ToString("N")});SaveKnowledge();refresh();
            }));
            var hours=Enumerable.Range(0,24).Select(h=>h.ToString("00")+Localization.Text("시")).ToArray();
            var am=Options(hours);var pm=Options(hours);am.SelectedIndex=k.Morning;pm.SelectedIndex=k.Evening;
            var enabled=new CheckBox{Content=Localization.Text("앱 실행 중 출근·퇴근 브리핑 알림"),IsChecked=k.NotifyBrief};list.Children.Add(enabled);
            Field(list,Localization.Text("출근 시각"),am);Field(list,Localization.Text("퇴근 시각"),pm);
            list.Children.Add(ActionButton(Localization.Text("알림 설정 저장"),delegate{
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
                    list.Children.Add(Label(title,16,"Text"));list.Children.Add(Label(Localization.Text("사용자가 확인한 적용 조건이 같아요. 대상의 버전·입력 구조를 확인한 뒤 같은 검증을 반복하세요."),14,"Body"));
                    source(byId[solved.Id]);source(byId[target.Id]);
                }
            }
        }
        void RenderMetrics(Window owner,StackPanel list,KnowledgeStore k,List<Entry> entries,DateTime now){
            var month=KnowledgeInput(now.ToString("yyyy-MM"),false);Field(list,Localization.Text("집계 월 · YYYY-MM"),month);
            var info=Label("",16,"Text");list.Children.Add(info);
            var refs=new StackPanel();list.Children.Add(refs);
            Func<string> report=delegate{
                DateTime start;
                if(!DateTime.TryParseExact(month.Text,"yyyy-MM",CultureInfo.InvariantCulture,DateTimeStyles.None,out start) || start.Year==9999)return null;
                var end=start.AddMonths(1);var rows=entries.Where(e=>e.Created>=start&&e.Created<end).ToList();
                var current=new HashSet<string>(k.Groups(entries,DateTime.Now).Select(g=>KnowledgeStore.Key(g.Key)));
                var decisions=k.Choices.Where(c=>c.Updated>=start&&c.Updated<end&&current.Contains(c.Key)).ToList();
                int accepts=decisions.Count(c=>c.Choice=="수락");
                refs.Children.Clear();
                foreach(var e in rows){var row=e;refs.Children.Add(ActionButton(Localization.Text("원본 · ")+row.Title,delegate{InspectSource(owner,row);}));}
                return String.Format(Localization.Text("집계 월\t{0}\n허용한 업무\t{1}\n완료\t{2}\n검토 대기\t{3}\n현재 근거가 있는 추천 결정\t{4}\n수락\t{5}\n수락률\t{6}\n토큰·실측 절감 시간\t미측정"),month.Text,rows.Count,rows.Count(e=>e.State=="done"),rows.Count(e=>e.State=="review"),decisions.Count,accepts,decisions.Count==0?Localization.Text("집계 불가"):(100d*accepts/decisions.Count).ToString("0.#")+"%");
            };
            Action show=delegate{refs.Children.Clear();info.Text=report()??Localization.Text("연도와 월을 확인하세요.");};
            month.TextChanged+=delegate{show();};show();
            list.Children.Add(ActionButton(Localization.Text("표시된 집계 항목을 텍스트로 저장…"),delegate{
                var text=report();if(text==null)return;
                var save=new Microsoft.Win32.SaveFileDialog{Filter=Localization.Text("텍스트 파일|*.txt"),FileName="OpenDot-"+month.Text+".txt"};
                if(save.ShowDialog(owner)==true)try{File.WriteAllText(save.FileName,text,new System.Text.UTF8Encoding(true));}catch(IOException){MessageBox.Show(owner,Localization.Text("파일을 쓸 수 없습니다."));}catch(UnauthorizedAccessException){MessageBox.Show(owner,Localization.Text("선택한 파일의 권한을 확인하세요."));}
            }));
        }
    }
}


