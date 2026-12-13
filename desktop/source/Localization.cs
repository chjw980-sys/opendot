using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace OpenDot {
    internal static partial class Localization {
        internal static bool English {get;private set;}
        static string Preference(string journal){return Path.Combine(Path.GetDirectoryName(journal),"language.txt");}
        internal static void Load(string journal){
            try{English=File.Exists(Preference(journal)) && File.ReadAllText(Preference(journal)).Trim()=="en";}
            catch(IOException){English=false;}catch(UnauthorizedAccessException){English=false;}
        }
        internal static void Save(string journal,bool english){
            var destination=Preference(journal);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var tmp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(tmp,english?"en":"ko");
                if(File.Exists(destination))File.Replace(tmp,destination,null);else File.Move(tmp,destination);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        // Only app-authored UI literals and enumerated status values enter this lookup.
        internal static string Text(string korean){
            string translated;
            return English && korean!=null && EnglishUi.TryGetValue(korean,out translated)?translated:korean;
        }
        internal static void ApplyMarkup(DependencyObject element){
            if(!English || element==null)return;
            // Run once on freshly loaded, static XAML before attaching the journal or any input.
            var f=element as FrameworkElement;
            if(f!=null){
                var tip=f.ToolTip as string;if(tip!=null && Text(tip)!=tip)f.ToolTip=Text(tip);
                var accessible=AutomationProperties.GetName(f);
                if(!String.IsNullOrEmpty(accessible) && Text(accessible)!=accessible)AutomationProperties.SetName(f,Text(accessible));
            }
            var window=element as Window;if(window!=null)window.Title=Text(window.Title);
            var label=element as TextBlock;if(label!=null && Text(label.Text)!=label.Text)label.Text=Text(label.Text);
            var control=element as ContentControl;
            if(control!=null && control.Content is string){var value=(string)control.Content;if(Text(value)!=value)control.Content=Text(value);}
            foreach(var child in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>().ToArray())ApplyMarkup(child);
        }
    }
    internal sealed partial class Desktop {
        void SelectLanguage(){
            var layout=new StackPanel{Margin=new Thickness(20)};
            var win=new Window{Owner=Workspace,Title="한국어 / English",Content=layout,SizeToContent=SizeToContent.WidthAndHeight,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=Workspace.FontFamily,Background=Color("Canvas")};
            layout.Children.Add(Label(Localization.English?"Display language for the next launch":"다음 실행부터 적용할 표시 언어",16,"Text"));
            foreach(var english in new[]{false,true}){
                var choice=english;
                layout.Children.Add(ActionButton(choice?"English":"한국어",delegate{
                    try{Localization.Save(path,choice);win.Close();}
                    catch(Exception ex){if(!(ex is IOException) && !(ex is UnauthorizedAccessException))throw;
                        MessageBox.Show(win,Localization.English?"Could not save the language.":"언어 설정을 저장할 수 없습니다.");}
                }));
            }
            win.ShowDialog();
        }
    }
}
