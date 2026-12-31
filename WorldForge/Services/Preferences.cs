using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using WorldForge.Controls;

namespace WorldForge.Services;
public sealed class Preferences
{
 public int FontSize{get;set;}=14;
 public bool Animate{get;set;}=true;
 public bool Glass{get;set;}=true;
 public int AutosaveSeconds{get;set;}=30;
 public bool Light{get;set;}
 public double Width{get;set;}=210;
 public string Accent{get;set;}="#C9A96E";
 public int BackupDays{get;set;}=7;
 public string BackupFolder{get;set;}="";
 public DateTime LastBackup{get;set;}
 public static Preferences Read(Library lib)=>File.Exists(lib.Resolve("Settings/interface.json"))?JsonSerializer.Deserialize<Preferences>(File.ReadAllText(lib.Resolve("Settings/interface.json")))??new():new();
 public void Write(Library lib){string path=lib.Resolve("Settings/interface.json");File.WriteAllText(path+".tmp",JsonSerializer.Serialize(this));File.Move(path+".tmp",path,true);}

 public void Apply()
 {
    var resources = Application.Current.Resources;
    resources["BodyFontSize"] = (double)FontSize;
    resources["Animate"] = Animate;
    resources["Glass"] = Glass;
    resources["LightTheme"] = Light;

    string[] keys = ["Panel", "Card", "Hover", "Ink", "Muted", "Line", "Popup"];
    string[] colors = Light
        ? ["#C9FAF9F6", "#E6FFFFFF", "#F0E7E1D8", "#222632", "#5C6472", "#42666B76", "#FCFAF7"]
        : ["#A9202633", "#D4232B3A", "#EB344054", "#F0F1F4", "#ABB5C7", "#52677996", "#242C3B"];
    for (int i = 0; i < keys.Length; i++)
        resources[keys[i]] = new SolidColorBrush(Parse(colors[i]));

    resources["Ground"] = Gradient(Light ? "#F3F0ED" : "#101722", Light ? "#E3E8F0" : "#202A3A");
    resources["GlassGround"] = Gradient(Light ? "#A6F3F0ED" : "#85101722", Light ? "#9AE3E8F0" : "#70202A3A");

    var accent = Parse(Accent);
    var accentText = Light ? Blend(accent, Colors.Black, .35) : accent;
    resources["Gold"] = new SolidColorBrush(accentText);
    resources["AccentFill"] = new SolidColorBrush(Color.FromArgb(48, accent.R, accent.G, accent.B));
    resources["AmbientWarm"] = Glow(Color.FromArgb(Light ? (byte)43 : (byte)48, accent.R, accent.G, accent.B));
    resources["AmbientCool"] = Glow(Parse(Light ? "#3D7E9FCC" : "#325E83C5"));
    GlassWindow.Refresh();
 }

 private static Color Parse(string value) => (Color)ColorConverter.ConvertFromString(value);
 private static Color Blend(Color from, Color to, double amount) => Color.FromRgb(
     (byte)(from.R+(to.R-from.R)*amount), (byte)(from.G+(to.G-from.G)*amount), (byte)(from.B+(to.B-from.B)*amount));
 private static LinearGradientBrush Gradient(string start, string end) => new(Parse(start), Parse(end), 55);
 private static RadialGradientBrush Glow(Color color) => new(color, Color.FromArgb(0,color.R,color.G,color.B));
}
