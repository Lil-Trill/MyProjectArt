using System.Windows;
using System.Windows.Media;
namespace WorldForge.Controls;
public sealed class NavIcon:FrameworkElement
{
 public static readonly DependencyProperty LabelProperty=DependencyProperty.Register(nameof(Label),typeof(string),typeof(NavIcon),new FrameworkPropertyMetadata("",FrameworkPropertyMetadataOptions.AffectsRender));
 public string Label{get=>(string)GetValue(LabelProperty);set=>SetValue(LabelProperty,value);}
 private static readonly Dictionary<string,Geometry> icons=new Dictionary<string,string>{
 ["Категория"]="M2,5 H7 L9,7 H16 V15 H2 Z",["Главная"]="M2,9 L9,3 16,9 M4,8 V16 H14 V8 M8,16 V11 H11 V16",["Мои вселенные"]="M2,4 L8,6 9,7 10,6 16,4 V14 L10,16 9,17 8,16 2,14 Z M9,7 V17",
 ["Избранное"]="M9,2 L11,7 17,7 12.5,10.5 14,16 9,13 4,16 5.5,10.5 1,7 7,7 Z",["Недавние"]="M9,2 A7,7 0 1 1 8.99,2 M9,5 V9 L12,11",
 ["Документы"]="M4,2 H11 L15,6 V16 H4 Z M11,2 V6 H15 M7,10 H12 M7,13 H11",["Галерея"]="M2,3 H16 V15 H2 Z M2,13 L7,8 11,12 13,10 16,13 M12,6 h1",
 ["Граф связей"]="M4,4 L14,9 5,15 Z M2,2 H6 V6 H2 Z M12,7 H16 V11 H12 Z M3,13 H7 V17 H3 Z",
 ["Хронология"]="M2,9 H16 M4,5 V13 M9,7 V11 M14,4 V14",["Сюжет"]="M2,3 H16 V15 H2 Z M7,3 V15 M12,3 V15",["Корзина"]="M3,5 H15 M5,5 L6,16 H12 L13,5 M7,5 V3 H11 V5",["Настройки"]="M2,5 H7 M11,5 H16 M7,3 H11 V7 H7 Z M2,12 H10 M14,12 H16 M10,10 H14 V14 H10 Z"
 }.ToDictionary(p=>p.Key,p=>Geometry.Parse(p.Value));
 protected override void OnRender(DrawingContext dc){if(icons.TryGetValue(Label,out var shape))dc.DrawGeometry(null,new Pen((Brush)FindResource("Muted"),1.25),shape);}
}