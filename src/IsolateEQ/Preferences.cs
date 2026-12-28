using System.Globalization;
using System.ComponentModel;
using System.IO;
using System.Text.Json;

namespace IsolateEQ;

public sealed record Preferences(string Language,bool GuideSeen,bool MinimizeToTray)
{
    public static Preferences Default()=>new(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="fr"?"fr":"en",false,true);
    public static string FilePath=>Path.Combine(ProfileLibrary.DefaultDirectory,"settings.json");
    public static Preferences Load(string? path=null)
    {
        try
        {
            var p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path??FilePath));
            if(p!=null&&(p.Language is "fr" or "en"))return p;
        }
        catch { }
        return Default();
    }
    public void Save(string? path=null)
    {
        string file=path??FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temporary,JsonSerializer.Serialize(this));File.Move(temporary,file,true);}
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
}

public static partial class L
{
    private static string language=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="fr"?"fr":"en";
    public static TranslationSource Text {get;}=new();
    public static string Language
    {
        get=>language;
        set
        {
            if(language==value)return;
            language=value;
            Text.Refresh();
        }
    }
    public static string Bi(string fr,string en)=>Language=="fr"?fr:en;
}

// WPF binds to this indexer; a language change refreshes existing text bindings.
public sealed class TranslationSource : INotifyPropertyChanged
{
    public string this[string key]=>L.Get(key);
    public event PropertyChangedEventHandler? PropertyChanged;
    internal void Refresh()=>PropertyChanged?.Invoke(this,new PropertyChangedEventArgs("Item[]"));
}

internal readonly record struct LocalizedText(string Fr,string En)
{
    public override string ToString()=>L.Bi(Fr,En);
}
