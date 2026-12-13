using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace OpenDot {
    internal sealed partial class Desktop {
        static TextBlock FeatureTitle(string text,double size,string ink){
            var title=Label(text,size,ink);title.FontWeight=FontWeights.SemiBold;return title;
        }
        static StackPanel FeatureCard(Panel parent,string heading,string detail){
            var stack=new StackPanel();
            parent.Children.Add(new Border{Child=stack,Background=Color("Panel"),BorderBrush=Color("Line"),BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(12),Padding=new Thickness(15),Margin=new Thickness(0,4,0,6)});
            if(!String.IsNullOrEmpty(heading))stack.Children.Add(FeatureTitle(heading,17,"Text"));
            if(!String.IsNullOrEmpty(detail))stack.Children.Add(Label(detail,13,"Muted"));
            return stack;
        }
        static Button FeatureAction(Panel parent,string caption,Action act,bool primary){
            var b=ActionButton(caption,act);b.Margin=new Thickness(0,4,7,2);
            if(primary){b.Background=Color("Accent");b.Foreground=Color("OnAccent");}
            parent.Children.Add(b);return b;
        }
        static void FeatureMetrics(Panel parent,params KeyValuePair<string,string>[] items){
            var grid=new UniformGrid{Columns=items.Length,Margin=new Thickness(0,7,0,7)};parent.Children.Add(grid);
            foreach(var item in items){
                var pane=new StackPanel();
                pane.Children.Add(FeatureTitle(item.Value,22,"Text"));pane.Children.Add(Label(item.Key,12,"Muted"));
                grid.Children.Add(new Border{Background=Color("Surface"),Child=pane,CornerRadius=new CornerRadius(8),Padding=new Thickness(9,5,8,4),Margin=new Thickness(0,0,5,0)});
            }
        }
        static KeyValuePair<string,string> FeatureValue(string label,object value){return new KeyValuePair<string,string>(label,Convert.ToString(value));}
        void FeatureSource(Panel parent,Entry e,string descriptor){
            var body=new DockPanel{LastChildFill=true};var date=Label(e.Created.ToString("MM.dd"),12,"Muted");date.Margin=new Thickness(6,0,0,0);DockPanel.SetDock(date,Dock.Right);body.Children.Add(date);
            var name=Label((String.IsNullOrEmpty(descriptor)?"":descriptor+"  ·  ")+e.Title,14,"Body");name.Margin=new Thickness(0);body.Children.Add(name);
            var button=ActionButton("",delegate{InspectSource(Window.GetWindow(parent),e);});
            button.Content=body;button.Background=Color("Surface");button.HorizontalAlignment=HorizontalAlignment.Stretch;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            button.Margin=new Thickness(0,2,0,1);System.Windows.Automation.AutomationProperties.SetName(button,name.Text);
            parent.Children.Add(button);
        }
        static StackPanel FeatureFold(Panel parent,string title){
            var stack=new StackPanel{Margin=new Thickness(3,6,0,4)};parent.Children.Add(new Expander{Header=title,Content=stack,Foreground=Color("Body"),Margin=new Thickness(0,5,0,5)});return stack;
        }
        static string FeatureDate(DateTime day){return day.ToString(Localization.English?"MMM d (ddd)":"M월 d일 dddd",Localization.English?System.Globalization.CultureInfo.GetCultureInfo("en-US"):System.Globalization.CultureInfo.GetCultureInfo("ko-KR"));}
    }
}
