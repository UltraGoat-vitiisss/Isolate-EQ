using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace IsolateEQ;

internal sealed class SettingsWindow : Window
{
    private readonly Preferences original;
    private readonly ComboBox language=new();
    private readonly CheckBox tray=new(),startup=new();
    private readonly TextBlock message=new();
    public Preferences? Result{get;private set;}
    public SettingsWindow(Preferences prefs)
    {
        original=prefs;
        Title=L.Bi("Paramètres","Settings");Width=470;SizeToContent=SizeToContent.Height;
        ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        Background=(System.Windows.Media.Brush)FindResource("Background");Foreground=(System.Windows.Media.Brush)FindResource("Text");
        var panel=new StackPanel{Margin=new Thickness(24)};
        Content=panel;
        panel.Children.Add(new TextBlock{Text=Title,FontSize=22,FontWeight=FontWeights.SemiBold});
        panel.Children.Add(new TextBlock{Text=L.Bi("Langue (appliquée à l’enregistrement)","Language (applied on save)"),Margin=new Thickness(0,20,0,8)});
        language.Items.Add("Français");language.Items.Add("English");language.SelectedIndex=prefs.Language=="fr"?0:1;panel.Children.Add(language);
        tray.Content=L.Bi("Réduire dans la zone de notification","Minimize to system tray");tray.IsChecked=prefs.MinimizeToTray;tray.Style=(Style)FindResource("Switch");tray.Margin=new Thickness(0,20,0,10);panel.Children.Add(tray);
        startup.Content=L.Bi("Lancer avec Windows (moteur arrêté)","Start with Windows (engine stopped)");startup.Style=(Style)FindResource("Switch");startup.IsChecked=StartupRegistration.IsEnabled();startup.Margin=new Thickness(0,0,0,10);panel.Children.Add(startup);
        panel.Children.Add(new TextBlock{Text=L.Bi("La croix masque Isolate EQ dans la zone de notification. Clic droit sur son icône → Quitter pour fermer vraiment.","Closing the window hides Isolate EQ in the system tray. Right-click its icon → Exit to quit."),TextWrapping=TextWrapping.Wrap,Style=(Style)FindResource("MutedText"),Margin=new Thickness(0,0,0,12)});
        message.TextWrapping=TextWrapping.Wrap;message.Foreground=(System.Windows.Media.Brush)FindResource("Error");panel.Children.Add(message);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        var cancel=new Button{Content=L.Bi("Annuler","Cancel"),IsCancel=true,Margin=new Thickness(0,0,8,0)};
        var save=new Button{Content=L.Bi("Enregistrer","Save"),Style=(Style)FindResource("PrimaryButton"),IsDefault=true};
        save.Click+=(_,_)=>Save();
        buttons.Children.Add(cancel);buttons.Children.Add(save);panel.Children.Add(buttons);
    }
    private void Save()
    {
        try
        {
            var next=original with{Language=language.SelectedIndex==0?"fr":"en",MinimizeToTray=tray.IsChecked==true};
            bool wanted=startup.IsChecked==true;
            bool before=StartupRegistration.IsEnabled();
            if(wanted!=before)StartupRegistration.Set(wanted);
            try{next.Save();}
            catch{if(wanted!=before)StartupRegistration.Set(before);throw;}
            Result=next;DialogResult=true;
        }
        catch(Exception ex){message.Text=ex.Message;}
    }
}

internal static class StartupRegistration
{
    private const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name="IsolateEQ";
    private static string Command
    {
        get
        {
            string? path=Environment.ProcessPath;
            if(path==null||Path.GetFileName(path).Equals("dotnet.exe",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(L.Bi("Lance l’exécutable installé pour activer le démarrage automatique.","Launch the installed executable to enable startup."));
            return "\""+path+"\"";
        }
    }
    public static bool IsEnabled()
    {
        try{using var key=Registry.CurrentUser.OpenSubKey(Key);return string.Equals(key?.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);}
        catch{return false;}
    }
    public static void Set(bool enabled)
    {
        using var key=Registry.CurrentUser.CreateSubKey(Key,true);
        if(enabled)key.SetValue(Name,Command,RegistryValueKind.String);
        else if(string.Equals(key.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase))key.DeleteValue(Name,false);
    }
}
