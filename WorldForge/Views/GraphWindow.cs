using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using WorldForge.Models;
using WorldForge.Services;
using System.Text.Json;
namespace WorldForge.Views;
public sealed class GraphWindow:Window
{
 private readonly Canvas canvas=new(){Width=1600,Height=1000,Background=new SolidColorBrush(Color.FromRgb(17,19,24))};
 private readonly ScrollViewer scroll=new(){HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 private readonly Dictionary<Guid,Point> positions=new();
 private readonly List<Entry> cards;private readonly List<Link> links;private readonly Action<Entry> open;private readonly string file;
 private readonly TextBox filter=new(){Width=190};private double zoom=1;
 public GraphWindow(List<Entry> cards,List<Link> links,Action<Entry> open,Library library)
 {
    this.cards=cards;this.links=links;this.open=open;file=library.Resolve("Settings/graph.json");
    Style=(Style)FindResource(typeof(Window));Title="Граф связей";Width=960;Height=690;Owner=Application.Current.MainWindow;WindowStartupLocation=WindowStartupLocation.CenterOwner;
    if(File.Exists(file))foreach(var pair in JsonSerializer.Deserialize<Dictionary<Guid,double[]>>(File.ReadAllText(file))??[])if(pair.Value.Length==2)positions[pair.Key]=new(pair.Value[0],pair.Value[1]);
    Layout(false);var root=new DockPanel();var bar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new(12)};DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
    bar.Children.Add(new TextBlock{Text="Фильтр",Margin=new(4,8,8,0)});bar.Children.Add(filter);
    void Button(string caption,Action action){var b=new Button{Content=caption};b.Click+=(_,_)=>action();bar.Children.Add(b);}
    Button("Компоновка",()=>{Layout(true);Draw();});Button("−",()=>Scale(.8));Button("+",()=>Scale(1.25));Button("Экспорт PNG",Export);
    scroll.Content=canvas;root.Children.Add(scroll);Content=root;filter.TextChanged+=(_,_)=>Draw();Draw();
    Closed+=(_,_)=>File.WriteAllText(file,JsonSerializer.Serialize(positions.ToDictionary(x=>x.Key,x=>new[]{x.Value.X,x.Value.Y})));
 }
 private void Layout(bool reset){for(int i=0;i<cards.Count;i++){double a=2*Math.PI*i/cards.Count;if(reset||!positions.ContainsKey(cards[i].Id))positions[cards[i].Id]=new(410+310*Math.Cos(a),250+185*Math.Sin(a));}}
 private void Scale(double ratio){zoom=Math.Clamp(zoom*ratio,.35,2.4);canvas.LayoutTransform=new ScaleTransform(zoom,zoom);}
 private void Draw()
 {
    canvas.Children.Clear();var show=cards.Where(c=>c.Name.Contains(filter.Text,StringComparison.CurrentCultureIgnoreCase)).ToDictionary(c=>c.Id);
    foreach(var l in links.Where(l=>show.ContainsKey(l.Source)&&show.ContainsKey(l.Target)))
    {
       var a=positions[l.Source]+new Vector(54,16);var b=positions[l.Target]+new Vector(54,16);
       canvas.Children.Add(new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=(Brush)new BrushConverter().ConvertFromString(l.Color)!,StrokeThickness=1.6});
       var label=new TextBlock{ToolTip=l.Description,Text=l.Relation+(l.Direction switch{"Обратная"=>" ←","Двусторонняя"=>" ↔","Без направления"=>"",_=>" →"}),Foreground=Brushes.Wheat,Background=canvas.Background};Place(label,(a.X+b.X)/2,(a.Y+b.Y)/2);
    }
    foreach(var c in show.Values)
    {
       var p=positions[c.Id];var node=new Border{Background=new SolidColorBrush(Color.FromRgb(40,46,57)),Padding=new(10,6,10,6),CornerRadius=new(8),Child=new TextBlock{Text=c.Name,Foreground=Brushes.White}};Place(node,p.X,p.Y);
       Point offset=default;node.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2){Close();open(c);return;}offset=e.GetPosition(node);node.CaptureMouse();};
       node.MouseMove+=(_,e)=>{if(!node.IsMouseCaptured)return;var at=e.GetPosition(canvas);Canvas.SetLeft(node,Math.Clamp(at.X-offset.X,0,canvas.Width-node.ActualWidth));Canvas.SetTop(node,Math.Clamp(at.Y-offset.Y,0,canvas.Height-node.ActualHeight));};
       node.MouseLeftButtonUp+=(_,_)=>{if(!node.IsMouseCaptured)return;positions[c.Id]=new(Canvas.GetLeft(node),Canvas.GetTop(node));node.ReleaseMouseCapture();Draw();};
    }
 }
 private void Place(UIElement ui,double x,double y){Canvas.SetLeft(ui,x);Canvas.SetTop(ui,y);canvas.Children.Add(ui);}
 private void Export(){var dlg=new SaveFileDialog{Filter="PNG|*.png",FileName="Граф связей"};if(dlg.ShowDialog()!=true)return;var image=new RenderTargetBitmap(1600,1000,96,96,PixelFormats.Pbgra32);var visual=new DrawingVisual();using(var dc=visual.RenderOpen())dc.DrawRectangle(new VisualBrush(canvas),null,new Rect(0,0,1600,1000));image.Render(visual);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using var stream=File.Create(dlg.FileName);encoder.Save(stream);}
}