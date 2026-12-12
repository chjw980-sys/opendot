using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OpenDot {
    internal sealed partial class Desktop {
        void ShowHistoryTools(){
            var body=new DockPanel{Margin=new Thickness(20)};
            var w=new Window{Owner=Workspace,Title="업무 기록",Width=520,Height=460,Background=Color("Canvas"),Content=body,FontFamily=Workspace.FontFamily,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);body.Children.Add(top);
            var records=Data.Items.Where(e=>!e.Demo).OrderByDescending(e=>e.Created).ToList();
            var today=DateTime.Today;
            var monthly=records.Where(e=>e.Created.Year==today.Year && e.Created.Month==today.Month).ToList();
            top.Children.Add(Label("이번 달 업무",22,"Text"));
            top.Children.Add(Label(String.Format("요청·비교 {0}건   완료 {1}건   검토 대기 {2}건",monthly.Count,monthly.Count(e=>e.State=="done"),monthly.Count(e=>e.State=="review")),14,"Body"));
            var mode=new ComboBox{ItemsSource=new[]{"전체 기록","이전 날짜의 미결 검토","반복한 요청"},SelectedIndex=0};
            top.Children.Add(mode);top.Children.Add(Label("제목·본문 검색",13,"Body"));
            var query=new TextBox{AcceptsReturn=false,Padding=new Thickness(8)};top.Children.Add(query);
            var list=new StackPanel();body.Children.Add(new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            Action render=delegate{
                list.Children.Clear();
                var repeats=records.Where(e=>!String.IsNullOrWhiteSpace(e.Prompt)).GroupBy(e=>e.Prompt.Trim(),StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.Count(),StringComparer.OrdinalIgnoreCase);
                foreach(var e in records){
                    int count=0;if(e.Prompt!=null)repeats.TryGetValue(e.Prompt.Trim(),out count);
                    if(mode.SelectedIndex==1 && (e.Created.Date>=today || e.State!="review"))continue;
                    if(mode.SelectedIndex==2 && count<2)continue;
                    if((e.Title+" "+e.Body+" "+e.Prompt).IndexOf(query.Text,StringComparison.OrdinalIgnoreCase)<0)continue;
                    var row=e;
                    list.Children.Add(ActionButton(e.Created.ToString("MM.dd")+"  "+e.Title+(mode.SelectedIndex==2?"  · "+count+"회":""),delegate{w.Close();Open(row);}));
                }
                if(list.Children.Count==0)list.Children.Add(Label("해당하는 기록이 없어요.",14,"Muted"));
            };
            mode.SelectionChanged+=delegate{render();};query.TextChanged+=delegate{render();};render();w.ShowDialog();
        }
    }
}
