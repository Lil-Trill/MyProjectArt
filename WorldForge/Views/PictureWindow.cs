using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WorldForge.Services;
using WorldForge.Models;
namespace WorldForge.Views;
public sealed class PictureWindow:Window
{
 private readonly Image image=new(){Stretch=Stretch.Uniform};private int selected;private double zoom=1;
 public PictureWindow(Library library,List<Entry> gallery,Entry initial)
 {
    Title="Иллюстрация";Owner=Application.Current.MainWindow;WindowState=WindowState.Maximized;WindowStyle=WindowStyle.None;Background=Brushes.Black;selected=Math.Max(0,gallery.FindIndex(e=>e.Id==initial.Id));
    var bar=new DockPanel{Margin=new(12)};var title=new TextBlock{Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center};
    var grid=new DockPanel();DockPanel.SetDock(bar,Dock.Top);grid.Children.Add(bar);
    void Button(string caption,Action action){var b=new Button{Content=caption};b.Click+=(_,_)=>action();DockPanel.SetDock(b,Dock.Right);bar.Children.Add(b);}
    async Task LoadImage(){var item=gallery[selected];try{var picture=await Task.Run(()=>{using var f=File.OpenRead(library.Openable(item));var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=3200;b.StreamSource=f;b.EndInit();b.Freeze();return b;});if(gallery[selected]==item){image.Source=picture;zoom=1;image.LayoutTransform=Transform.Identity;title.Text=item.Name+"    "+(selected+1)+" / "+gallery.Count;}}catch(Exception ex){title.Text=ex.Message;image.Source=null;}}
    void Step(int n){selected=(selected+n+gallery.Count)%gallery.Count;_=LoadImage();}
    Button("Закрыть",Close);Button("Вперёд",()=>Step(1));Button("Назад",()=>Step(-1));bar.Children.Add(title);
    var view=new ScrollViewer{Content=image,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};grid.Children.Add(view);Content=grid;
    view.SizeChanged+=(_,_)=>{image.Width=Math.Max(1,view.ActualWidth-20);image.Height=Math.Max(1,view.ActualHeight-20);};
    view.PreviewMouseWheel+=(_,e)=>{zoom=Math.Clamp(zoom*(e.Delta>0?1.2:1/1.2),.2,6);image.LayoutTransform=new ScaleTransform(zoom,zoom);e.Handled=true;};KeyDown+=(_,e)=>{if(e.Key==Key.Escape)Close();if(e.Key==Key.Left)Step(-1);if(e.Key==Key.Right)Step(1);};Loaded+=async(_,_)=>await LoadImage();
 }
}