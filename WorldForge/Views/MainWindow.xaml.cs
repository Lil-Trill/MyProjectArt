using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using WorldForge.Models;
using WorldForge.ViewModels;
namespace WorldForge.Views;
public partial class MainWindow:Window
{
 private readonly Workspace vm;private int layout;
 public MainWindow(Workspace vm)
 {
    InitializeComponent();
    this.vm=vm;
    DataContext=vm;
    vm.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(vm.Title))Controls.Motion.Reveal(Tiles);};
    InspectorPanel.IsVisibleChanged+=(_,_)=>{if(InspectorPanel.IsVisible)Controls.Motion.Reveal(InspectorPanel);};
    PreviewKeyDown+=Keys;
    Activated+=async(_,_)=>await vm.Run(vm.SyncFiles);
 }
 private void CreateClick(object sender,RoutedEventArgs args)
 {
    var menu=new ContextMenu{PlacementTarget=Create,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
    foreach(var label in new[]{"Новая вселенная","Категория","Карточка","Альбом","Эпоха","Событие","Произведение","Сюжетная арка","Глава","Сцена","Заметка","Раздел"})menu.Items.Add(new MenuItem{Header=label,Command=vm.Action,CommandParameter=label});
    menu.IsOpen=true;
 }
 private void ToggleNav(object sender,RoutedEventArgs args){Nav.Visibility=Nav.IsVisible?Visibility.Collapsed:Visibility.Visible;if(Nav.IsVisible)Controls.Motion.Reveal(Nav);}
 private void ToggleList(object sender,RoutedEventArgs args){layout=(layout+1)%3;Tiles.ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(layout switch{1=>typeof(StackPanel),2=>typeof(Controls.MasonryPanel),_=>typeof(WrapPanel)}));Controls.Motion.Reveal(Tiles);}
 private void OpenCategory(object sender,RoutedEventArgs args)=>vm.Open((((FrameworkElement)sender).DataContext as CategoryBranch)?.Record);
 private void OpenTile(object sender,MouseButtonEventArgs args)=>vm.Open(vm.Selected);
 private Point dragStart;private Entry? dragging;
 private void StartTileDrag(object sender,MouseButtonEventArgs e){dragStart=e.GetPosition(Tiles);dragging=(e.OriginalSource as FrameworkElement)?.DataContext as Entry;}
 private void DragTile(object sender,MouseEventArgs e){if(dragging==null||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(Tiles)-dragStart).Length<8)return;var entry=dragging;dragging=null;DragDrop.DoDragDrop(Tiles,entry,DragDropEffects.Move);}
 private async void CoverDrop(object sender,DragEventArgs args){if(vm.Inspector is Entry item&&args.Data.GetData(DataFormats.FileDrop) is string[] files&&files.Length==1&&Services.Library.IsImage(files[0])){args.Handled=true;await vm.Run(()=>vm.DropCover(item,files[0]));}}
 private async void Dropped(object sender,DragEventArgs args){var context=(args.OriginalSource as FrameworkElement)?.DataContext;var parent=context as Entry??(context as CategoryBranch)?.Record??vm.Current;if(args.Data.GetDataPresent(typeof(Entry))&&args.Data.GetData(typeof(Entry)) is Entry source&&parent!=null){await vm.Run(()=>vm.Move(source,parent,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)));return;}if(args.Data.GetData(DataFormats.FileDrop) is string[] files){await vm.Run(()=>vm.Import(files,parent));}}
 private void Keys(object sender,KeyEventArgs e)
 {
    if(e.Key==Key.F11){WindowStyle=WindowStyle==WindowStyle.None?WindowStyle.SingleBorderWindow:WindowStyle.None;WindowState=WindowStyle==WindowStyle.None?WindowState.Maximized:WindowState.Normal;e.Handled=true;return;}
    if(e.Key==Key.Escape){if(WindowStyle==WindowStyle.None){WindowStyle=WindowStyle.SingleBorderWindow;WindowState=WindowState.Normal;}else vm.Query="";return;}
    if(Keyboard.Modifiers==ModifierKeys.Control){if(e.Key==Key.K){vm.Action.Execute("Быстрый переход");e.Handled=true;return;}if(e.Key==Key.F){Search.Focus();Search.SelectAll();e.Handled=true;return;}var cmd=e.Key switch{Key.N=>"Карточка",Key.O=>"Импорт",_=>null};if(cmd!=null){vm.Action.Execute(cmd);e.Handled=true;}}
    if(e.Key==Key.Delete&&Keyboard.FocusedElement is not TextBox){vm.Action.Execute("В корзину");e.Handled=true;}
 }
}