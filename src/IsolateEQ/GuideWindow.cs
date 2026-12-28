using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace IsolateEQ;

internal sealed class GuideWindow : Window
{
    public GuideWindow()
    {
        Title=L.Bi("Configuration rapide","Quick setup");Width=570;SizeToContent=SizeToContent.Height;MaxHeight=690;
        ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        Background=(System.Windows.Media.Brush)FindResource("Background");Foreground=(System.Windows.Media.Brush)FindResource("Text");
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Content=scroll;
        var panel=new StackPanel{Margin=new Thickness(24)};scroll.Content=panel;
        panel.Children.Add(new TextBlock{Text=L.Bi("Bienvenue dans Isolate EQ","Welcome to Isolate EQ"),FontSize=23,FontWeight=FontWeights.SemiBold});
        void Step(string title,string body)
        {
            panel.Children.Add(new TextBlock{Text=title,FontSize=15,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,18,0,5)});
            panel.Children.Add(new TextBlock{Text=body,Style=(Style)FindResource("MutedText"),TextWrapping=TextWrapping.Wrap});
        }
        Step(L.Bi("1. Installer VB-CABLE","1. Install VB-CABLE"),L.Bi("Pilote tiers VB-Audio, distribué en donationware. Le setup Isolate EQ permet de l’installer en option. S’il manque, utilise le setup ou le site officiel puis redémarre Windows. Toutes les contributions à VB-Audio sont bienvenues.","Third-party donationware driver by VB-Audio. Isolate EQ Setup offers optional installation. If missing, use setup or the official website, then restart Windows. All contributions to VB-Audio are welcome."));
        Button driver=new(){Content=L.Bi("Site officiel VB-Audio","Official VB-Audio website"),Margin=new Thickness(0,9,0,0),HorizontalAlignment=HorizontalAlignment.Left};
        driver.Click+=(_,_)=>Open("https://vb-audio.com/Cable/");panel.Children.Add(driver);
        Step(L.Bi("2. Router une seule application","2. Route one application"),L.Bi("Dans le mélangeur Windows, assigne CABLE Input (pas CABLE In 16 Ch) à l’application cible uniquement. Garde tes écouteurs comme sortie par défaut.","In Windows volume mixer, assign CABLE Input (not CABLE In 16 Ch) only to the target app. Keep your headphones as the default output."));
        Button mixer=new(){Content=L.Bi("Ouvrir le mélangeur Windows","Open Windows volume mixer"),Margin=new Thickness(0,9,0,0),HorizontalAlignment=HorizontalAlignment.Left};
        mixer.Click+=(_,_)=>Open("ms-settings:apps-volume");panel.Children.Add(mixer);
        Step(L.Bi("3. Démarrer à faible volume","3. Start at low volume"),L.Bi("Sélectionne CABLE Output en entrée et tes écouteurs en sortie. Clique Démarrer et règle l’EQ. Pour revenir au son direct, remets la sortie de l’application sur Par défaut avant d’arrêter le moteur.","Select CABLE Output as input and your headphones as output. Start and adjust the EQ. To restore direct sound, set the target app output back to Default before stopping the engine."));
        panel.Children.Add(new TextBlock{Text=L.Bi("Bêta gratuite · MIT · UltraGoat-vitiisss\nAucun enregistrement audio ou transfert de données.","Free beta · MIT · UltraGoat-vitiisss\nNo audio recording or data transfer."),Margin=new Thickness(0,17,0,0),Style=(Style)FindResource("MutedText"),TextWrapping=TextWrapping.Wrap});
        var done=new Button{Content=L.Bi("Compris","Got it"),Style=(Style)FindResource("PrimaryButton"),IsDefault=true,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};
        done.Click+=(_,_)=>DialogResult=true;panel.Children.Add(done);
    }
    private void Open(string target)
    {
        try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
}
