using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
namespace WorldForge.Views;
public sealed class DocumentEditor:Window
{
 private readonly TextBox editor=new(){AcceptsReturn=true,AcceptsTab=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,IsUndoEnabled=true,Padding=new(15)};
 public string Text=>editor.Text;
 public DocumentEditor(string title,string text,int seconds,Func<string,Task> draft)
 {
    Style=(Style)FindResource(typeof(Window));Title=title;Width=800;Height=690;Owner=Application.Current.MainWindow;WindowStartupLocation=WindowStartupLocation.CenterOwner;
    var panel=new DockPanel{Margin=new(20)};var bar=new DockPanel();DockPanel.SetDock(bar,Dock.Bottom);panel.Children.Add(bar);
    var save=new Button{Content="Сохранить",Style=(Style)FindResource("PrimaryButton")};save.Click+=(_,_)=>DialogResult=true;DockPanel.SetDock(save,Dock.Right);bar.Children.Add(save);
    var cancel=new Button{Content="Отмена",IsCancel=true};DockPanel.SetDock(cancel,Dock.Right);bar.Children.Add(cancel);var status=new TextBlock{VerticalAlignment=VerticalAlignment.Center};bar.Children.Add(status);
    panel.Children.Add(editor);Content=panel;editor.Text=text;var last=text;
    var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(Math.Max(1,seconds))};bool writing=false;
    timer.Tick+=async(_,_)=>{if(writing||last==Text)return;writing=true;var snapshot=Text;try{await draft(snapshot);last=snapshot;status.Text="Черновик сохранён в "+DateTime.Now.ToString("HH:mm");}catch(IOException ex){status.Text=ex.Message;}finally{writing=false;}};
    if(seconds>0)timer.Start();Closed+=(_,_)=>timer.Stop();PreviewKeyDown+=(_,e)=>{if(e.Key==Key.S&&Keyboard.Modifiers==ModifierKeys.Control){DialogResult=true;e.Handled=true;}};Loaded+=(_,_)=>editor.Focus();
 }
}