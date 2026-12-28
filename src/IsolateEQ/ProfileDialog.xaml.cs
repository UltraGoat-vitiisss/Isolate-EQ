using Microsoft.Win32;
using System.IO;
using System.Windows;

namespace IsolateEQ;

public partial class ProfileDialog : Window
{
    private readonly IReadOnlyList<EqProfile> existing;
    private readonly EqSettings working;
    private readonly EqProfile? edit;
    private readonly bool import;
    private readonly CancellationTokenSource discoveryCancellation=new();
    private bool updatingApps, dialogClosed, scanning;
    public EqProfile? Result { get; private set; }
    public string? ImportWarning { get; private set; }
    public ProfileDialog(IReadOnlyList<EqProfile> existing,EqSettings working,bool import=false,EqProfile? edit=null)
    {
        this.existing=existing;this.working=working;this.import=import;this.edit=edit;
        InitializeComponent();
        if(import)
        {
            Heading.Text=Title=L.Bi("Importer un profil","Import profile");
            ImportPanel.Visibility=Visibility.Visible;Confirm.Content=L.Bi("Importer","Import");
        }
        else if(edit!=null)
        {
            Heading.Text=Title=L.Bi("Modifier le profil","Edit profile"); Confirm.Content=L.Bi("Enregistrer","Save");
            ProfileName.Text=edit.Name;
            ProcessName.Text=edit.ProcessName.Length>0?edit.ProcessName+".exe":"";
        }
        else Heading.Text=Title=L.Bi("Nouveau profil","New profile");
        MaxHeight=Math.Max(320,SystemParameters.WorkArea.Height-35);
        Loaded+=async (_,_)=>{ProfileName.Focus();await RefreshApplications();};
        Closed+=(_,_)=>{dialogClosed=true;discoveryCancellation.Cancel();if(!scanning)discoveryCancellation.Dispose();};
    }
    private async Task RefreshApplications()
    {
        if(scanning||dialogClosed)return;
        scanning=true;
        RefreshApps.IsEnabled=false;
        DiscoveryStatus.Text=L.Bi("Recherche des applications installées et ouvertes…","Finding installed and running applications…");
        try
        {
            var results=await Task.Run(()=>ApplicationDiscovery.Scan(discoveryCancellation.Token));
            if(dialogClosed)return;
            updatingApps=true;
            var choices=new List<object>{L.Bi("Choisir une application…","Choose an application…")};
            choices.AddRange(results);
            DetectedApps.ItemsSource=choices;
            SelectMatchingApp();
            DetectedApps.IsEnabled=results.Count>0;
            DiscoveryStatus.Text=results.Count==0
                ?L.Bi("Aucune application détectée. Lance ton application ou choisis un .exe.","No applications found. Launch your app or choose an .exe.")
                :L.Bi($"{results.Count} application(s) détectée(s) · sélection manuelle possible.",$"{results.Count} application(s) found · manual selection available.");
        }
        catch(Exception ex)
        {
            if(!dialogClosed){DiscoveryStatus.Text=L.Bi("Recherche indisponible. Choisis un .exe manuellement.","Discovery unavailable. Choose an .exe manually.");ErrorLog.Write("Application discovery",ex);}
        }
        finally
        {
            updatingApps=false;scanning=false;
            if(dialogClosed)discoveryCancellation.Dispose();else RefreshApps.IsEnabled=true;
        }
    }
    private async void RefreshAppsClick(object sender,RoutedEventArgs e)=>await RefreshApplications();
    private void SelectMatchingApp()
    {
        var match=DetectedApps.Items.OfType<ApplicationChoice>().FirstOrDefault(c=>c.Executable.Equals(ProcessName.Text.Trim(),StringComparison.OrdinalIgnoreCase));
        if(match!=null)DetectedApps.SelectedItem=match;
        else if(DetectedApps.Items.Count>0)DetectedApps.SelectedIndex=0;
    }
    private void DetectedAppChanged(object sender,System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if(updatingApps||ProcessName==null)return;
        updatingApps=true;
        try
        {
            if(DetectedApps.SelectedItem is ApplicationChoice app)
            {
                ProcessName.Text=app.Executable;
                if(string.IsNullOrWhiteSpace(ProfileName.Text))ProfileName.Text=app.Name;
            }
            else if(DetectedApps.SelectedIndex==0)ProcessName.Clear();
        }
        finally{updatingApps=false;}
    }
    private void ProcessNameChanged(object sender,System.Windows.Controls.TextChangedEventArgs e)
    {
        if(updatingApps||DetectedApps==null||ProcessName==null)return;
        updatingApps=true;
        try{SelectMatchingApp();}finally{updatingApps=false;}
    }
    private void BrowseExe(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Title=L.Bi("Sélectionner l’exécutable de l’application","Select the application executable"),Filter=L.Bi("Application Windows (*.exe)|*.exe","Windows application (*.exe)|*.exe")};
        if(dialog.ShowDialog(this)==true)ProcessName.Text=Path.GetFileName(dialog.FileName);
    }
    private void BrowseProfile(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Title=L.Bi("Sélectionner un profil","Select a profile"),Filter=L.Bi("Profils texte et JSON|*.json;*.txt;*.cfg;*.conf|Tous les fichiers|*.*","Text and JSON profiles|*.json;*.txt;*.cfg;*.conf|All files|*.*")};
        if(dialog.ShowDialog(this)==true)ReadFile(dialog.FileName);
    }
    private void ReadFile(string path)
    {
        try
        {
            if(new FileInfo(path).Length>400_000)throw new FormatException(L.Bi("Fichier trop volumineux.","File too large."));
            string content=File.ReadAllText(path);
            if(content.Length>100_000)throw new FormatException(L.Bi("Profil trop volumineux.","Profile too large."));
            ImportText.Text=content;
            if(string.IsNullOrWhiteSpace(ProfileName.Text))ProfileName.Text=Path.GetFileNameWithoutExtension(path);
            Error.Text="";
        }
        catch(Exception ex){Error.Text=ex.Message;}
    }
    private void ImportDragOver(object sender,DragEventArgs e)
    {
        e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(DataFormats.UnicodeText)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;
    }
    private void ImportDrop(object sender,DragEventArgs e)
    {
        if(e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length==1)ReadFile(files[0]);
        else if(e.Data.GetDataPresent(DataFormats.FileDrop))Error.Text=L.Bi("Dépose un seul fichier à la fois.","Drop one file at a time.");
        else if(e.Data.GetData(DataFormats.UnicodeText) is string text)
        {
            if(text.Length<=100_000){ImportText.Text=text;Error.Text="";}else Error.Text=L.Bi("Texte trop volumineux.","Text too large.");
        }
        e.Handled=true;
    }
    private async void ConfirmClick(object sender,RoutedEventArgs e)
    {
        Confirm.IsEnabled=false;
        try
        {
            string name=ProfileName.Text, process=ProcessName.Text, raw=ImportText.Text;
            var parsed=import?await Task.Run(()=>ProfileImporter.Parse(raw)):new ProfileImportResult(edit?.Settings()??working,null);
            var proposed=EqProfile.Create(name,process,parsed.Settings,edit?.Id);
            ProfileLibrary.Validate(existing.Where(p=>p.Id!=proposed.Id).Append(proposed));
            if(parsed.Warning!=null && MessageBox.Show(this,parsed.Warning+L.Bi("\n\nImporter cette approximation ?","\n\nImport this approximation?"), L.Bi("Conversion du profil","Profile conversion"),MessageBoxButton.YesNo,MessageBoxImage.Information)!=MessageBoxResult.Yes)return;
            Result=proposed;ImportWarning=parsed.Warning;DialogResult=true;
        }
        catch(Exception ex){Error.Text=ex.Message;}
        finally{Confirm.IsEnabled=true;}
    }
}
