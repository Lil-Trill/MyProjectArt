using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WorldForge.Models;
using WorldForge.Services;
namespace WorldForge.Views;
public sealed class PlanningWindow:Window
{
 private readonly StackPanel board=new(){Orientation=Orientation.Horizontal};
 private readonly List<Entry> items;private readonly Func<Entry,Task> save;private readonly Action<Entry> open;private readonly bool timeline;
 private readonly TextBox search=new(){Width=200};private double spacing=160;
 public PlanningWindow(bool timeline,List<Entry> items,Action<Entry> open,Func<Entry,Task> save)
 {
    this.items=items;this.open=open;this.save=save;this.timeline=timeline;
    Style=(Style)FindResource(typeof(Window));Title=timeline?"Хронология":"Доска сцен";Width=1100;Height=660;Owner=Application.Current.MainWindow;WindowStartupLocation=WindowStartupLocation.CenterOwner;
    var root=new DockPanel{Margin=new(16)};var toolbar=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(toolbar,Dock.Top);root.Children.Add(toolbar);
    toolbar.Children.Add(new TextBlock{Text="Фильтр",Margin=new(4,8,8,0)});toolbar.Children.Add(search);
    if(timeline){var slider=new Slider{Minimum=120,Maximum=540,Value=spacing,Width=145,Margin=new(14,8,8,0)};toolbar.Children.Add(slider);slider.ValueChanged+=(_,_)=>{spacing=slider.Value;Draw();};}
    else toolbar.Children.Add(new TextBlock{Text=$"Завершено {items.Count(x=>x.Stage=="Завершено")} из {items.Count}",Margin=new(16,6,0,0)});
    root.Children.Add(new ScrollViewer{Content=board,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Content=root;search.TextChanged+=(_,_)=>Draw();Draw();
 }
 private void Draw()
 {
    board.Children.Clear();var visible=items.Where(x=>(x.Name+" "+x.Tags+" "+x.Summary).Contains(search.Text,StringComparison.CurrentCultureIgnoreCase)).ToList();
    if(timeline){board.Children.Add(new TimelineCanvas(visible,spacing*6,item=>{Close();open(item);}));var undated=visible.Where(e=>!e.StartYear.HasValue).ToList();if(undated.Count>0)Column("Без даты",undated);return;}
    foreach(var stage in Catalog.Stages)Column(stage,visible.Where(s=>s.Stage==stage).OrderBy(s=>s.Position));
 }
 private void Column(string name,IEnumerable<Entry> entries)
 {
    var panel=new StackPanel{Width=timeline?spacing:195};panel.Children.Add(new TextBlock{Text=name,Foreground=(Brush)FindResource("Gold"),FontSize=17,Margin=new(10)});
    foreach(var item in entries)
    {
       var text=new StackPanel();text.Children.Add(new TextBlock{Text=item.Name,TextWrapping=TextWrapping.Wrap,FontSize=16});
       text.Children.Add(new TextBlock{Text=timeline?$"{item.StartYear} — {item.EndYear}":item.Summary,TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Muted")});
       var button=new Button{Content=text,HorizontalContentAlignment=HorizontalAlignment.Left,Tag=item};panel.Children.Add(button);
       button.MouseDoubleClick+=(_,_)=>{Close();open(item);};Point start=default;button.PreviewMouseLeftButtonDown+=(_,e)=>start=e.GetPosition(button);
       button.PreviewMouseMove+=(_,e)=>{if(!timeline&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(button)-start).Length>7)DragDrop.DoDragDrop(button,item,DragDropEffects.Move);};
    }
    var column=new Border{Child=panel,Background=(Brush)FindResource("Panel"),CornerRadius=new(10),Margin=new(4),MinHeight=300,VerticalAlignment=VerticalAlignment.Top,AllowDrop=!timeline};board.Children.Add(column);
    column.Drop+=async(_,e)=>{if(e.Data.GetData(typeof(Entry)) is not Entry scene)return;var entry=scene.Copy();entry.Stage=name;entry.Position=items.Where(x=>x.Stage==name).Select(x=>x.Position).DefaultIfEmpty().Max()+1;try{await save(entry);scene.Stage=entry.Stage;scene.Position=entry.Position;Draw();}catch(Exception ex){MessageBox.Show(ex.Message,Title);}};
 }
}