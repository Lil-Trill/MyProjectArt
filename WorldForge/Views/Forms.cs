using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WorldForge.Models;
using WorldForge.Services;
namespace WorldForge.Views;
public sealed class Form : Window
{
 private readonly StackPanel fields=new();
 public Form(string title)
 {
    Style=(Style)FindResource(typeof(Window));Title=title; Width=600;Height=690;MinWidth=420;MinHeight=300;Owner=Application.Current.MainWindow; WindowStartupLocation=WindowStartupLocation.CenterOwner;
    var root=new DockPanel{Margin=new Thickness(25)};
    var header=new TextBlock{Text=title,FontFamily=new("Georgia"),FontSize=26,Margin=new(0,0,0,16)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
    var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
    var cancel=new Button{Content="Отмена",IsCancel=true};var ok=new Button{Content="Сохранить",Style=(Style)FindResource("PrimaryButton")};ok.Click+=(_,_)=>DialogResult=true;
    buttons.Children.Add(cancel);buttons.Children.Add(ok);DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);
    root.Children.Add(new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Content=root;
    InputBindings.Add(new KeyBinding(new CommunityToolkit.Mvvm.Input.RelayCommand(()=>DialogResult=true),Key.S,ModifierKeys.Control));
 }
 public TextBox Text(string label,string value="",bool multi=false)
 {
    fields.Children.Add(new TextBlock{Text=label});
    var box=new TextBox{Text=value,AcceptsReturn=multi,MinHeight=multi?84:38,MaxHeight=multi?290:48,TextWrapping=multi?TextWrapping.Wrap:TextWrapping.NoWrap,VerticalScrollBarVisibility=multi?ScrollBarVisibility.Auto:ScrollBarVisibility.Hidden};fields.Children.Add(box);return box;
 }
 public ComboBox Choose<T>(string label,IEnumerable<T> choices,T current)
 {
    fields.Children.Add(new TextBlock{Text=label});
    var box=new ComboBox{ItemsSource=choices.ToList(),SelectedItem=current,Margin=new Thickness(0,3,0,12),Padding=new(6)};fields.Children.Add(box);return box;
 }
 public static bool Edit(Entry e,IEnumerable<Entry> parents)
 {
    var f=new Form(e.Name.Length==0?"Новая запись":"Свойства записи");
    var name=f.Text("Название",e.Name);
    var summary=f.Text("Краткое описание",e.Summary,true);
    var parent=e.Kind==Kind.World?null:f.Choose("Расположение",parents,parents.FirstOrDefault(x=>x.Id==e.ParentId));
    var type=e.Kind==Kind.Card?f.Choose("Шаблон",Catalog.Templates.Keys,e.Type):null;
    var body=f.Text("Описание",e.Body,true);
    var tags=f.Text("Теги",e.Tags); var notes=f.Text("Авторские заметки",e.Notes,true);
    var canon=f.Choose("Каноничность",Catalog.Canon,e.Canon); var stage=f.Choose("Готовность",Catalog.Stages,e.Stage);
    var custom=f.Text("Характеристики",e.Fields,true);
    if(type!=null)type.SelectionChanged+=(_,_)=>{if(string.IsNullOrEmpty(custom.Text)||Catalog.Templates.Keys.Any(k=>Catalog.Fields(k)==custom.Text))custom.Text=Catalog.Fields(type.SelectedItem?.ToString()??"");};
    var start=e.Kind==Kind.Event?f.Text("Год начала",e.StartYear?.ToString()??""):null;
    var birth=e.Type=="Персонаж"?f.Text("Год рождения",e.BirthYear?.ToString()??""):null;
    var calendar=e.Kind==Kind.World?f.Text("Название летоисчисления",e.Calendar):null;
    var tint=e.Kind==Kind.Category?f.Text("Цвет категории",e.Tint):null;
    var symbol=e.Kind==Kind.Category?f.Choose("Значок",new[]{"Категория","Главная","Избранное","Документы","Галерея","Хронология","Сюжет","Граф связей"},e.Symbol):null;
    var end=e.Kind==Kind.Event?f.Text("Год окончания",e.EndYear?.ToString()??""):null;
    if(f.ShowDialog()!=true)return false;
    e.Name=name.Text.Trim();e.Summary=summary.Text;e.Body=body.Text;e.Tags=tags.Text;e.Notes=notes.Text;e.Fields=custom.Text;e.Type=type?.SelectedItem?.ToString()??e.Type;e.Canon=(string)canon.SelectedItem;e.Stage=(string)stage.SelectedItem;
    if(parent?.SelectedItem is Entry p)e.ParentId=p.Id;
    if(start!=null)e.StartYear=string.IsNullOrWhiteSpace(start.Text)?null:long.Parse(start.Text);
    if(end!=null)e.EndYear=string.IsNullOrWhiteSpace(end.Text)?null:long.Parse(end.Text);
    if(birth!=null)e.BirthYear=string.IsNullOrWhiteSpace(birth.Text)?null:long.Parse(birth.Text);
    if(calendar!=null)e.Calendar=calendar.Text;
    if(tint!=null){_=System.Windows.Media.ColorConverter.ConvertFromString(tint.Text);e.Tint=tint.Text;e.Symbol=(string)symbol!.SelectedItem;}
    return true;
 }
}