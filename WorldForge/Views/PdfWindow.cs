using System.Windows;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
namespace WorldForge.Views;
public sealed class PdfWindow:Window
{
 public PdfWindow(string document,string cache)
 {
    Owner=Application.Current.MainWindow;Title="Предпросмотр PDF";Width=900;Height=740;WindowStartupLocation=WindowStartupLocation.CenterOwner;
    var browser=new WebView2();Content=browser;
    Loaded+=async(_,_)=>{try{
       var env=await CoreWebView2Environment.CreateAsync(null,cache);await browser.EnsureCoreWebView2Async(env);
       var uri=new Uri(document);browser.CoreWebView2.Settings.AreDevToolsEnabled=false;browser.CoreWebView2.Settings.IsScriptEnabled=false;
       browser.NavigationStarting+=(_,e)=>{if(!string.Equals(e.Uri,uri.AbsoluteUri,StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
       browser.CoreWebView2.NewWindowRequested+=(_,e)=>e.Handled=true;
       browser.Source=uri;
    }catch(Exception ex){MessageBox.Show(ex.Message,Title);Close();}};
    Closed+=(_,_)=>browser.Dispose();
 }
}