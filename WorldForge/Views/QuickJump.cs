using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WorldForge.Models;
namespace WorldForge.Views;

public sealed class QuickJump : Window
{
    private readonly ListBox results = new();
    public Entry? Selection => results.SelectedItem as Entry;
    public QuickJump(IEnumerable<Entry> cards)
    {
        Style = (Style)FindResource(typeof(Window));
        Owner = Application.Current.MainWindow;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Title = "Переход к карточке"; Width = 560; Height = 410;
        var panel = new DockPanel { Margin = new(18) };
        var query = new TextBox { ToolTip = "Название или тег" };
        DockPanel.SetDock(query,Dock.Top); panel.Children.Add(query);
        results.Background = (System.Windows.Media.Brush)FindResource("Card");
        results.Foreground = (System.Windows.Media.Brush)FindResource("Ink");
        results.DisplayMemberPath = "Name"; panel.Children.Add(results); Content = panel;
        var available = cards.OrderBy(c=>c.Name).ToList();
        void Filter()
        {
            results.ItemsSource = available.Where(c => (c.Name + " " + c.Tags).Contains(query.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)).Take(150).ToList();
            results.SelectedIndex = 0;
        }
        query.TextChanged += (_,_)=>Filter();
        query.PreviewKeyDown += (_,args)=>{
            if (args.Key is Key.Down or Key.Up && results.Items.Count > 0) {
                results.SelectedIndex=Math.Clamp(results.SelectedIndex+(args.Key==Key.Down?1:-1),0,results.Items.Count-1);
                results.ScrollIntoView(results.SelectedItem); args.Handled=true;
            }
        };
        PreviewKeyDown += (_,args)=>{if(args.Key==Key.Escape)DialogResult=false;else if(args.Key==Key.Enter && Selection!=null)DialogResult=true;};
        results.MouseDoubleClick += (_,_)=>{if(Selection!=null)DialogResult=true;}; Loaded += (_,_)=>query.Focus(); Filter();
    }
}