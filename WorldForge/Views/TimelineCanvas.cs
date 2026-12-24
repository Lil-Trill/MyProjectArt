using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WorldForge.Models;
namespace WorldForge.Views;

internal sealed class TimelineCanvas : Canvas
{
    internal TimelineCanvas(IReadOnlyCollection<Entry> events, double width, Action<Entry> open)
    {
        Width = width; Height = 100;
        var dated = events.Where(e => e.StartYear.HasValue).OrderBy(e => e.StartYear).ToList();
        if (dated.Count == 0) { Place(new TextBlock{Text="События с указанным годом появятся на шкале"},12,12); return; }
        decimal first = dated.Min(e=>e.StartYear!.Value);
        decimal last = dated.Max(e=>e.EndYear ?? e.StartYear!.Value);
        decimal span = Math.Max(1,last-first);
        double Position(decimal year) => 18 + (double)((year-first)/span)*(width-164);
        var accent=(Brush)Application.Current.FindResource("Gold");
        for (int tick=0;tick<=6;tick++)
        {
            decimal year = decimal.Round(first+span*tick/6);
            if(tick>0 && year==decimal.Round(first+span*(tick-1)/6))continue;
            Place(new TextBlock{Text=year.ToString("N0"),Foreground=accent},Position(year),8);
        }
        var laneEnds=new List<double>();
        foreach(var item in dated)
        {
            var start=Position(item.StartYear!.Value);
            var extent=Math.Max(4,Position(item.EndYear??item.StartYear.Value)-start);
            var labelWidth=Math.Clamp(item.Name.Length*8+24,110,220);
            var row=laneEnds.FindIndex(x=>x+8<start);
            if(row<0){row=laneEnds.Count;laneEnds.Add(0);}
            laneEnds[row]=start+Math.Max(extent,labelWidth);
            double y=44+row*62;
            Place(new Border{Background=accent,Width=extent,Height=4,CornerRadius=new(2)},start,y);
            var button=new Button{Content=new TextBlock{Text=item.Name,TextTrimming=TextTrimming.CharacterEllipsis},Width=labelWidth,HorizontalContentAlignment=HorizontalAlignment.Left,ToolTip=$"{item.StartYear} — {item.EndYear??item.StartYear} · {item.Summary}"};
            button.Click+=(_,_)=>open(item);Place(button,start,y+4);
        }
        Width=Math.Max(width,laneEnds.Max()+12);Height=60+laneEnds.Count*62;
    }
    private void Place(UIElement ui,double x,double y){SetLeft(ui,x);SetTop(ui,y);Children.Add(ui);}
}