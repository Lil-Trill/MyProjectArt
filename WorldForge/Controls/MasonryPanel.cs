using System.Windows;
using System.Windows.Controls;
namespace WorldForge.Controls;
public sealed class MasonryPanel:Panel
{
 private readonly List<Rect> bounds=[];
 protected override Size MeasureOverride(Size available)
 {
    bounds.Clear();double width=double.IsFinite(available.Width)?available.Width:650;int columns=Math.Max(1,(int)(width/215));double cell=width/columns;
    var bottoms=new double[columns];foreach(UIElement child in InternalChildren){int col=Array.IndexOf(bottoms,bottoms.Min());child.Measure(new Size(cell,double.PositiveInfinity));var rect=new Rect(cell*col,bottoms[col],cell,child.DesiredSize.Height);bounds.Add(rect);bottoms[col]+=rect.Height;}
    return new Size(width,bottoms.Max());
 }
 protected override Size ArrangeOverride(Size size){for(int i=0;i<bounds.Count;i++)InternalChildren[i].Arrange(bounds[i]);return size;}
}