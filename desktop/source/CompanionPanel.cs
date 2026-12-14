using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace OpenDot {
    internal sealed partial class Desktop {
        enum MiniPage { Inbox, Progress, Answer, Review, Chat }
        MiniPage miniPage;
        Entry miniItem,bubbleItem;
        readonly TextBlock miniTitle=new TextBlock{FontSize=15,FontWeight=FontWeights.Medium,VerticalAlignment=VerticalAlignment.Center};
        readonly ScrollViewer miniScroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly StackPanel miniFooter=new StackPanel();
        Button miniBack;
        DockPanel miniComposer;

        Window CreatePanel(){
            miniTitle.Foreground=Color("Text");
            var layout=new DockPanel{Margin=new Thickness(21)};
            var header=new DockPanel{Margin=new Thickness(0,0,0,8)};
            miniBack=ActionButton("‹",ShowInbox);miniBack.ToolTip=Localization.Text("알림 목록");miniBack.Padding=new Thickness(9,3,9,3);miniBack.Margin=new Thickness(0,0,7,0);
            DockPanel.SetDock(miniBack,Dock.Left);header.Children.Add(miniBack);
            var close=ActionButton("×",delegate{Panel.Hide();});close.ToolTip=Localization.Text("닫기");System.Windows.Automation.AutomationProperties.SetName(close,Localization.Text("닫기"));close.Width=28;close.Height=28;close.Padding=new Thickness(0);
            DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
            var expand=ActionButton("↗",delegate{Panel.Hide();OpenChat();});expand.ToolTip=Localization.Text("전체 창 열기");
            System.Windows.Automation.AutomationProperties.SetName(expand,Localization.Text("전체 창 열기"));
            expand.Padding=new Thickness(0);expand.Width=28;expand.Height=28;expand.Margin=new Thickness(0,0,6,0);DockPanel.SetDock(expand,Dock.Right);header.Children.Add(expand);
            var mark=new Image{Source=Workspace.Icon,Width=24,Height=24,Margin=new Thickness(0,0,8,0)};DockPanel.SetDock(mark,Dock.Left);header.Children.Add(mark);header.Children.Add(miniTitle);
            DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);
            DockPanel.SetDock(miniFooter,Dock.Bottom);layout.Children.Add(miniFooter);
            miniComposer=new DockPanel{Margin=new Thickness(0,7,0,0)};
            DockPanel.SetDock(miniComposer,Dock.Bottom);layout.Children.Add(miniComposer);
            DockPanel.SetDock(miniSend,Dock.Right);miniComposer.Children.Add(miniSend);var field=new Grid();field.Children.Add(miniInput);
            var hint=Label(Localization.Text("OpenDot에게 메시지"),15,"Muted");hint.VerticalAlignment=VerticalAlignment.Center;hint.Margin=new Thickness(12,0,0,0);hint.IsHitTestVisible=false;field.Children.Add(hint);
            miniInput.TextChanged+=delegate{hint.Visibility=miniInput.Text.Length==0?Visibility.Visible:Visibility.Collapsed;};miniInput.FontSize=16;miniInput.Padding=new Thickness(12);miniComposer.Children.Add(field);
            miniSend.Background=Color("Accent");miniSend.Foreground=Color("OnAccent");
            miniScroll.Content=panelRows;layout.Children.Add(miniScroll);
            System.Windows.Automation.AutomationProperties.SetName(miniBack,Localization.Text("알림 목록으로"));
            System.Windows.Automation.AutomationProperties.SetName(miniInput,Localization.Text("OpenDot에게 메시지"));
            System.Windows.Automation.AutomationProperties.SetName(miniSend,Localization.Text("메시지 보내기"));
            miniSend.Click+=delegate{SendFrom(miniInput,true);};
            miniInput.TextChanged+=delegate{miniSend.IsEnabled=!sending && !String.IsNullOrWhiteSpace(miniInput.Text);};
            miniInput.PreviewKeyDown+=delegate(object s,KeyEventArgs e){
                if(e.Key==Key.Enter && Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;SendFrom(miniInput,true);}
            };
            var window=new Window{Title=Localization.Text("OpenDot 컴패니언"),Topmost=true,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
                WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,FontFamily=Workspace.FontFamily,
                FontSize=14,UseLayoutRounding=true,SnapsToDevicePixels=true,Content=new Border{Background=Color("Panel"),BorderBrush=Color("Line"),
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(23),Child=layout}};
            window.Closing+=delegate(object sender,CancelEventArgs e){if(!closing){e.Cancel=true;window.Hide();}};
            window.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key!=Key.Escape)return;
                e.Handled=true;if(miniPage==MiniPage.Inbox || miniPage==MiniPage.Chat)window.Hide();else ShowInbox();
            };
            ((Button)Orb.FindName("BubbleOpen")).Click+=delegate{
                var item=bubbleItem;HideBubble();
                if(item!=null && Data.Items.Contains(item))OpenMiniItem(item);else ShowInbox();
                Panel.Show();Panel.Activate();
            };
            return window;
        }
        bool ReadingChat(Entry row){
            if(Panel.IsActive && miniItem==row)return true;
            return row.Prompt!=null && row.Thread==Data.ChatThread &&
                ((Workspace.IsActive && page=="chat") || (Panel.IsActive && miniPage==MiniPage.Chat));
        }
        void TogglePanel(){
            if(Panel.IsVisible){Panel.Hide();return;}
            Panel.Show();Panel.Activate();ShowMiniChat();
        }
        void ShowInbox(){miniItem=null;miniPage=MiniPage.Inbox;DrawPanel();miniScroll.ScrollToTop();}
        void OpenMiniItem(Entry row){
            miniItem=row;row.Unread=false;miniPage=ItemPage(row);Data.Save(path);
            if(!Panel.IsVisible)DrawPanel();
            Refresh();miniScroll.ScrollToTop();
        }
        static MiniPage ItemPage(Entry e){
            if(e.State=="review")return MiniPage.Review;
            if(e.State=="thinking" || e.State=="working")return MiniPage.Progress;
            return MiniPage.Answer;
        }
        void ShowMiniChat(){
            miniItem=null;miniPage=MiniPage.Chat;
            foreach(var e in Data.Items.Where(x=>x.Prompt!=null && x.Thread==Data.ChatThread && x.Unread))e.Unread=false;
            Commit();miniScroll.UpdateLayout();miniScroll.ScrollToEnd();miniInput.Focus();
        }
        void FooterAction(WrapPanel bar,string caption,Action action,bool primary){
            var button=ActionButton(caption,action);button.Margin=new Thickness(0,0,6,0);
            if(primary){button.Background=Color("Accent");button.Foreground=Color("OnAccent");}
            bar.Children.Add(button);
        }
        void DrawPanel(){
            bool atEnd=miniScroll.ScrollableHeight-miniScroll.VerticalOffset<2;
            if(miniItem!=null){
                if(Data.Items.Contains(miniItem))miniPage=ItemPage(miniItem);
                else{miniItem=null;miniPage=MiniPage.Inbox;}
            }
            panelRows.Children.Clear();miniFooter.Children.Clear();
            miniBack.Visibility=miniPage==MiniPage.Inbox || miniPage==MiniPage.Chat?Visibility.Collapsed:Visibility.Visible;
            miniComposer.Visibility=miniPage==MiniPage.Chat?Visibility.Visible:Visibility.Collapsed;
            var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};
            double width,minHeight,maxHeight;
            switch(miniPage){
                case MiniPage.Inbox:
                    width=304;minHeight=128;maxHeight=300;miniTitle.Text=Localization.Text("도착한 소식");
                    foreach(var e in Ordered().Where(x=>Order(x)<3))AddRow(panelRows,e,OpenMiniItem);
                    if(panelRows.Children.Count==0)panelRows.Children.Add(Label(Localization.Text("새 소식이 없습니다."),14,"Muted"));
                    FooterAction(actions,Localization.Text("메시지 쓰기"),ShowMiniChat,true);
                    FooterAction(actions,Localization.Text("전체 창 열기"),delegate{Panel.Hide();OpenChat();},false);
                    break;
                case MiniPage.Chat:
                    width=440;minHeight=124;maxHeight=512;miniTitle.Text="OpenDot";
                    if(Data.Items.Any(x=>x.Prompt!=null && x.Thread==Data.ChatThread))Conversation(panelRows);
                    break;
                default:
                    bool review=miniPage==MiniPage.Review,progress=miniPage==MiniPage.Progress;
                    width=review?432:progress?320:392;
                    minHeight=review?196:progress?132:162;maxHeight=review?432:progress?240:370;
                    miniTitle.Text=review?Localization.Text("승인 검토"):progress?Localization.Text("진행 상황"):miniItem.State=="failed"?Localization.Text("요청 실패"):miniItem.State=="rejected"?Localization.Text("검토 결과"):Localization.Text("답변 및 결과");
                    var item=miniItem;
                    var title=Label(item.Title,16,"Text");title.FontWeight=FontWeights.SemiBold;panelRows.Children.Add(title);
                    panelRows.Children.Add(Label(State(item)+"  ·  "+(item.Demo?Localization.Text("합성 시연"):item.Prompt==null?Localization.Text("로컬 비교"):"OpenCode"),12,"Muted"));
                    if(item.Prompt!=null && item.Title!=item.Prompt)panelRows.Children.Add(Label(item.Prompt,14,"Body"));
                    var body=Label(item.Body,16,"Body");body.LineHeight=25;panelRows.Children.Add(body);
                    if(review){
                        FooterAction(actions,item.Demo?Localization.Text("시연 승인"):Localization.Text("승인 후 파일 저장…"),delegate{Approve(item,Panel);},true);
                        FooterAction(actions,Localization.Text("거절"),delegate{Decide(item,false);},false);
                    }else if(item.Prompt!=null && item.Thread==Data.ChatThread)FooterAction(actions,Localization.Text("대화 이어가기"),ShowMiniChat,true);
                    break;
            }
            if(actions.Children.Count>0)miniFooter.Children.Add(actions);
            SizePanel(width,minHeight,maxHeight);
            if(miniPage==MiniPage.Chat && atEnd){miniScroll.UpdateLayout();miniScroll.ScrollToEnd();}
        }
        Rect OrbWorkArea(){
            var source=PresentationSource.FromVisual(Orb);
            if(source==null || source.CompositionTarget==null)return SystemParameters.WorkArea;
            var bounds=Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(Orb).Handle).WorkingArea;
            var transform=source.CompositionTarget.TransformFromDevice;
            var origin=Orb.PointToScreen(new Point());
            var offset=transform.Transform(new Vector(bounds.Left-origin.X,bounds.Top-origin.Y));
            var size=transform.Transform(new Vector(bounds.Width,bounds.Height));
            return new Rect(Orb.Left+offset.X,Orb.Top+offset.Y,size.X,size.Y);
        }
        void SizePanel(double width,double minHeight,double maxHeight){
            var bounds=OrbWorkArea();bounds.Inflate(-6,-6);
            Panel.Width=Math.Min(width,bounds.Width);
            var content=(FrameworkElement)Panel.Content;
            content.Measure(new Size(Panel.Width,Double.PositiveInfinity));
            Panel.Height=Math.Min(bounds.Height,Math.Min(maxHeight,Math.Max(minHeight,Math.Ceiling(content.DesiredSize.Height))));
            double left=Orb.Left-Panel.Width+8;
            if(left<bounds.Left)left=Orb.Left+Orb.Width-8;
            Panel.Left=Math.Max(bounds.Left,Math.Min(bounds.Right-Panel.Width,left));
            Panel.Top=Math.Max(bounds.Top,Math.Min(bounds.Bottom-Panel.Height,Orb.Top+Orb.Height-Panel.Height));
        }
    }
}

