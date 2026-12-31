using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WorldForge.Models;
using WorldForge.Services;
namespace WorldForge.Controls;
public sealed class Poster : FrameworkElement
{
 public static readonly DependencyProperty EntryProperty=DependencyProperty.Register(nameof(Entry),typeof(Entry),typeof(Poster),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender,Changed));
 public bool UseBanner{get;set;}
 public Entry? Entry {get=>(Entry?)GetValue(EntryProperty);set=>SetValue(EntryProperty,value);}
 private BitmapSource? bitmap;
 private static async void Changed(DependencyObject d,DependencyPropertyChangedEventArgs args)
 {
    var control=(Poster)d; var item=(Entry?)args.NewValue; control.bitmap=null;
    if(item==null || App.Library==null)return;
    var file=control.UseBanner&&item.Banner.Length>0?item.Banner:item.Cover.Length>0?item.Cover:Library.IsImage(item.Original)?item.FilePath:"";
    if(file.Length==0)return;
    try {var image=await Task.Run(()=>App.Library.Thumbnail(file)); if(control.Entry==item){control.bitmap=image;control.InvalidateVisual();}} catch(Exception ex) when(ex is IOException or NotSupportedException or ArgumentException or FormatException or UnauthorizedAccessException){}
 }
 protected override void OnRender(DrawingContext dc)
 {
    double w=ActualWidth,h=ActualHeight;
    if(w<=0||h<=0)return;
    dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h),12,12));
    if(bitmap!=null){double s=Math.Max(w/bitmap.PixelWidth,h/bitmap.PixelHeight)*Math.Clamp(Entry?.CropZoom??1,1,4);dc.DrawImage(bitmap,new Rect((w-bitmap.PixelWidth*s)*Math.Clamp(Entry?.CropX??.5,0,1),(h-bitmap.PixelHeight*s)*Math.Clamp(Entry?.CropY??.5,0,1),bitmap.PixelWidth*s,bitmap.PixelHeight*s));dc.Pop();return;}
    var rand=new Random(Entry?.Id.GetHashCode()??17);
    string[][] inks=[["#34494E","#AC9976","#546A68","#253B41","#172A32"],["#373348","#C59E82","#736776","#4B475D","#302F43"],["#314254","#BBBAA0","#677C84","#3B5365","#233548"]];
    var c=inks[rand.Next(3)].Select(s=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s))).ToArray();
    dc.DrawRectangle(c[0],null,new Rect(0,0,w,h));
    for(int i=0;i<36;i++)dc.DrawEllipse(c[1],null,new Point(rand.NextDouble()*w,rand.NextDouble()*h*.72),.7,.7);
    var center=new Point(w*(.3+rand.NextDouble()*.4),h*.40);
    dc.DrawEllipse(c[1],null,center,h*.23,h*.23);
    dc.DrawEllipse(null,new Pen(c[1],.6),center,h*.30,h*.30);
    for(int layer=0;layer<3;layer++)
    {
      var shape=new StreamGeometry(); using(var g=shape.Open()){g.BeginFigure(new Point(0,h),true,true);for(int i=0;i<=12;i++)g.LineTo(new Point(i*w/12,h*(.42+.12*layer+rand.NextDouble()*.24)),true,false);g.LineTo(new Point(w,h),true,false);}dc.DrawGeometry(c[layer+2],null,shape);
    }
    dc.Pop();
 }
}