using NAudio.CoreAudioApi;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using Forms=System.Windows.Forms;

namespace IsolateEQ;

public partial class MainWindow : Window
{
    private readonly MMDeviceEnumerator devices = new();
    private MMDevice? runningInput, runningOutput;
    private readonly Slider[] bands = new Slider[13];
    private readonly TextBlock[] bandValues = new TextBlock[13];
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private AudioEngine? engine;
    private bool ready, loading, closing, refreshing;
    private readonly ProfileLibrary library=new(Path.Combine(ProfileLibrary.DefaultDirectory,"profiles.json"));
    private readonly DispatcherTimer profileTimer=new(){Interval=TimeSpan.FromSeconds(2)};
    private List<EqProfile> profiles=[];
    private Preferences preferences=Preferences.Load();
    private Forms.NotifyIcon? trayIcon;
    private System.Drawing.Icon? trayImage;
    private bool guideOpen, exitRequested, sessionEnding;

    private EqProfile? selectedProfile;
    private bool switchingProfile,profileModal,scanBusy,libraryBlocked;
    public sealed record ProfileChoice(EqProfile? Profile) : System.ComponentModel.INotifyPropertyChanged
    {
        public string Label=>Profile?.ToString()??L.Get("T065");
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        public void RefreshLanguage()=>PropertyChanged?.Invoke(this,new(nameof(Label)));
        public override string ToString()=>Label;
    }
    private LocalizedText routeText=new("Prêt à configurer le routage.","Ready to configure routing.");
    private LocalizedText autoText=new("Sélection manuelle","Manual selection");
    private void SetRouteNotice(string fr,string en){routeText=new(fr,en);RouteNotice.Text=routeText.ToString();}
    private void SetAutoStatus(string fr,string en){autoText=new(fr,en);AutoStatus.Text=autoText.ToString();}
    private void SetManualStatus()
    {
        if(selectedProfile==null)SetAutoStatus("Sélection manuelle","Manual selection");
        else if(selectedProfile.ProcessName.Length==0)SetAutoStatus("Profil manuel","Manual profile");
        else SetAutoStatus($"Associé à {selectedProfile.ProcessName}.exe",$"Assigned to {selectedProfile.ProcessName}.exe");
    }


    public MainWindow()
    {
        InitializeComponent();
        InitTray();
        BuildBands();
        LatencyBox.SelectedIndex = 0;
        ready = true;
        UpdateEq();
        LoadLibrary();
        profileTimer.Tick+=async (_,_)=>await AutoScan();
        profileTimer.Start();
        timer.Tick += (_,_) => UpdateStats();
        Loaded += async (_,_) => { timer.Start(); await RefreshDevices(); if(!closing&&!preferences.GuideSeen)ShowGuide(); };
        SourceInitialized += (_,_) => UseDarkTitleBar();
        Closing += OnClosing;
        StateChanged+=(_,_)=>{if(WindowState==WindowState.Minimized&&preferences.MinimizeToTray&&trayIcon!=null)HideToTray();};
    }
    private void InitTray()
    {
        try
        {
            using var stream=System.Windows.Application.GetResourceStream(new Uri("Assets/isolate.ico",UriKind.Relative))!.Stream;
            using var ico=new System.Drawing.Icon(stream);
            trayImage=(System.Drawing.Icon)ico.Clone();
            trayIcon=new Forms.NotifyIcon{Icon=trayImage,Text="Isolate EQ",Visible=false};
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add(new Forms.ToolStripMenuItem(L.Bi("Ouvrir Isolate EQ","Open Isolate EQ"),null,(_,_)=>Dispatcher.BeginInvoke(new Action(ShowFromTray))));
            menu.Items.Add(new Forms.ToolStripMenuItem(L.Bi("Mélangeur Windows","Open Windows mixer"),null,(_,_)=>Dispatcher.BeginInvoke(new Action(()=>MixerClick(this,new RoutedEventArgs())))));
            menu.Items.Add(new Forms.ToolStripMenuItem(L.Bi("Quitter","Exit"),null,(_,_)=>Dispatcher.BeginInvoke(new Action(RequestExit))));
            trayIcon.ContextMenuStrip=menu;
            trayIcon.DoubleClick+=(_,_)=>Dispatcher.BeginInvoke(new Action(ShowFromTray));
        }
        catch(Exception ex){ErrorLog.Write("Tray",ex);trayIcon?.Dispose();trayIcon=null;trayImage?.Dispose();trayImage=null;}
    }
    private void HideToTray()
    {
        if(trayIcon==null)return;
        trayIcon.Visible=true;
        Hide();
    }
    private void RequestExit()
    {
        ShowFromTray();
        exitRequested=true;
        Close();
    }
    internal void PrepareSessionEnd(){sessionEnding=true;}
    private void ShowFromTray(){Show();WindowState=WindowState.Normal;Activate();if(trayIcon!=null)trayIcon.Visible=false;}
    private void OnClosing(object? sender,System.ComponentModel.CancelEventArgs e)
    {
        if(closing)return;
        if(!exitRequested&&!sessionEnding&&trayIcon!=null)
        {
            e.Cancel=true;
            Dispatcher.BeginInvoke(new Action(()=>{if(!closing)HideToTray();}));
            return;
        }
        if(engine!=null&&!sessionEnding)
        {
            var result=MessageBox.Show(this,L.Bi(
                "Le moteur est actif. Si tu quittes, l’application routée vers CABLE Input peut devenir silencieuse.\n\nOui : ouvrir le mélangeur et garder Isolate EQ actif.\nNon : quitter sans restaurer le routage.\nAnnuler : rester ici.",
                "The engine is running. Exiting may silence the app routed to CABLE Input.\n\nYes: open the mixer and keep Isolate EQ running.\nNo: exit without restoring routing.\nCancel: stay here."),
                L.Bi("Routage audio","Audio routing"),MessageBoxButton.YesNoCancel,MessageBoxImage.Warning);
            if(result!=MessageBoxResult.No){exitRequested=false;e.Cancel=true;if(result==MessageBoxResult.Yes)MixerClick(this,new RoutedEventArgs());return;}
        }
        closing=true;timer.Stop();profileTimer.Stop();Stop(false);devices.Dispose();
        if(trayIcon!=null){trayIcon.Visible=false;trayIcon.ContextMenuStrip?.Dispose();trayIcon.Dispose();}
        trayImage?.Dispose();
    }
    private void SettingsClick(object sender,RoutedEventArgs e)
    {
        var dialog=new SettingsWindow(preferences){Owner=this};
        profileModal=true;
        try
        {
            if(dialog.ShowDialog()!=true||dialog.Result==null)return;
            preferences=dialog.Result;
            if(preferences.Language!=L.Language)ApplyLanguage(preferences.Language);
            Notify(L.Bi("Paramètres enregistrés.","Settings saved."));
        }
        finally{profileModal=false;}
    }
    private void ApplyLanguage(string language)
    {
        // Only presentation changes: no device refresh, profile reload or DSP update.
        L.Language=language;
        EngineState.Text=L.Get(engine!=null?"T003":"T002");
        RunLabel.Text=L.Get(engine!=null?"T005":"T004");
        EqEnabled.Content=EqEnabled.IsChecked==true?L.Get("T022"):"Bypass";
        RouteNotice.Text=routeText.ToString();
        AutoStatus.Text=autoText.ToString();
        foreach(var choice in ProfileBox.Items.OfType<ProfileChoice>())
            if(choice.Profile==null)choice.RefreshLanguage();
        for(int i=0;i<bands.Length;i++)
            bands[i].ToolTip=BandTooltip(EqSettings.Frequencies[i]);
        if(trayIcon?.ContextMenuStrip is { } menu)
        {
            menu.Items[0].Text=L.Bi("Ouvrir Isolate EQ","Open Isolate EQ");
            menu.Items[1].Text=L.Bi("Mélangeur Windows","Open Windows mixer");
            menu.Items[2].Text=L.Bi("Quitter","Exit");
        }
        Graph.InvalidateVisual();
        if(engine!=null)UpdateStats();
        else CapturedValue.Text=L.Get("T049");
    }
    private static string BandTooltip(int freq)=>L.Bi($"{freq:N0} Hz · double-clic pour réinitialiser",$"{freq:N0} Hz · double-click to reset");
    private void GuideClick(object sender,RoutedEventArgs e)=>ShowGuide();
    private void ShowGuide()
    {
        if(guideOpen||closing)return;
        guideOpen=true;profileModal=true;
        try
        {
            if(new GuideWindow{Owner=this}.ShowDialog()==true)
            {preferences=preferences with{GuideSeen=true};preferences.Save();}
        }
        catch(Exception ex){Notify(ex.Message,true);}
        finally{guideOpen=false;profileModal=false;}
    }
    private void RestoreClick(object sender,RoutedEventArgs e)
    {
        MessageBox.Show(this,L.Bi("Dans le mélangeur, remets la sortie de l’application cible sur Par défaut ou tes écouteurs. Ensuite seulement, arrête le moteur. Isolate EQ ne modifie pas les sorties automatiquement.","In the mixer, set the target app output back to Default or your headphones. Only then stop the engine. Isolate EQ does not change outputs automatically."),
            L.Bi("Restaurer le son direct","Restore direct sound"),MessageBoxButton.OK,MessageBoxImage.Information);
        MixerClick(this,new RoutedEventArgs());
    }
    private void BuildBands()
    {
        for(int i=0;i<bands.Length;i++)
        {
            int k = i;
            int freq = EqSettings.Frequencies[i];
            var column = new Grid { Margin = new Thickness(1,0,1,0) };
            column.RowDefinitions.Add(new RowDefinition { Height=new GridLength(25) });
            column.RowDefinitions.Add(new RowDefinition { Height=new GridLength(106,GridUnitType.Star),MinHeight=95 });
            column.RowDefinitions.Add(new RowDefinition { Height=new GridLength(24) });
            var value = new TextBlock { Text="0",FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=Brush("Accent"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top };
            bandValues[i]=value;
            column.Children.Add(value);
            var slider = new Slider {Style=(Style)FindResource("Fader"),Margin=new Thickness(0,4,0,4),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Stretch,ToolTip=BandTooltip(freq)};
            AutomationProperties.SetName(slider,$"Gain {freq} Hz");
            slider.ValueChanged += (_,_) => { bandValues[k].Text=Signed(slider.Value); UpdateEq(); };
            slider.MouseDoubleClick += (_,e) => { if(e.ChangedButton==MouseButton.Left){slider.Value=0;e.Handled=true;} };
            Grid.SetRow(slider,1);column.Children.Add(slider);bands[i]=slider;
            var freqText = new TextBlock {Text=freq>=1000?$"{freq/1000}k":freq.ToString(),FontSize=11,Foreground=Brush("Muted"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom};
            Grid.SetRow(freqText,2);column.Children.Add(freqText);
            BandGrid.Children.Add(column);
        }
    }
    private Brush Brush(string name) => (Brush)FindResource(name);
    private static string Signed(double v) => v>0 ? $"+{v:0.#}" : v<0 ? $"−{Math.Abs(v):0.#}" : "0";
    private EqSettings CurrentSettings() => new(bands.Select(b=>(float)b.Value),(float)Preamp.Value,EqEnabled.IsChecked==true);
    private void UpdateEq()
    {
        if(!ready || loading) return;
        var s=CurrentSettings();
        PreampValue.Text=Signed(s.Preamp)+" dB";
        EqEnabled.Content=s.Enabled?L.Bi("Actif","On"):"Bypass";
        Graph.SetResponse(s,engine?.CaptureRate??48000);
        engine?.Update(s);
        for(int i=0;i<bands.Length;i++)
        {
            double v=bands[i].Value;
            bandValues[i].Foreground=Brush(!s.Enabled || v==0?"Muted":"Accent");
        }
        if(!switchingProfile && selectedProfile!=null)
        {
            if(IsDirty())SetAutoStatus("Modifications non sauvegardées.","Unsaved changes.");
            else if(AutoProfile.IsChecked!=true)SetManualStatus();
        }
    }
    private void EqToggle(object sender,RoutedEventArgs e)=>UpdateEq();
    private void PreampChanged(object sender,RoutedPropertyChangedEventArgs<double> e)=>UpdateEq();
    private void SetValues(float[] gains,float gain,bool on)
    {
        var s=new EqSettings(gains,gain,on);
        loading=true;
        try
        {
            for(int i=0;i<13;i++) bands[i].Value=s.Gains[i];
            Preamp.Value=s.Preamp;EqEnabled.IsChecked=s.Enabled;
        }
        finally{loading=false;}
        UpdateEq();
    }
    private void NeutralClick(object sender,RoutedEventArgs e){SetValues(new float[13],0,true);Notify(L.Bi("Réglages neutres.","Flat settings."));}
    private void ExampleClick(object sender,RoutedEventArgs e){SetValues(EqSettings.Example,EqSettings.ExamplePreamp,true);Notify(L.Bi("Profil FPS indicatif chargé.","Example FPS profile loaded."));}
    private async void RefreshClick(object sender,RoutedEventArgs e)=>await RefreshDevices();
    private async Task RefreshDevices()
    {
        if(engine!=null || refreshing || closing)return;
        refreshing=true;
        InputBox.IsEnabled=OutputBox.IsEnabled=RefreshButton.IsEnabled=RunButton.IsEnabled=false;
        Notify(L.Bi("Recherche des périphériques…","Finding devices…"));
        string? oldIn=(InputBox.SelectedItem as Endpoint)?.Id,oldOut=(OutputBox.SelectedItem as Endpoint)?.Id;
        try
        {
            // COM enumeration and property reads are done off the UI thread;
            // only plain immutable names and IDs return to WPF.
            var result=await Task.Run(ReadEndpoints);
            if(closing)return;
            InputBox.ItemsSource=result.Input;
            OutputBox.ItemsSource=result.Output;
            Select(InputBox,oldIn);
            Select(OutputBox,oldOut??result.DefaultId);
            if(result.Input.Count==0)
            {
                SetRouteNotice("VB-CABLE non détecté. Installe le pilote puis actualise.","VB-CABLE not detected. Install the driver, then refresh.");
                Notify(L.Bi("Entrée virtuelle indisponible.","Virtual input unavailable."),true);
            }
            else
            {
                SetRouteNotice("Vérifie que CABLE Input est réservé à l’application cible.","Make sure CABLE Input is reserved for the target application.");
                Notify(L.Bi("Périphériques prêts.","Devices ready."));
            }
        }
        catch(Exception ex){if(!closing){ErrorLog.Write("Périphériques",ex);Notify(L.Bi("Périphériques : ","Devices: ")+ex.Message,true);}}
        finally
        {
            refreshing=false;
            if(!closing)InputBox.IsEnabled=OutputBox.IsEnabled=RefreshButton.IsEnabled=RunButton.IsEnabled=true;
        }
    }
    private static EndpointList ReadEndpoints()
    {
        using var enumerator=new MMDeviceEnumerator();
        List<Endpoint> input=[],output=[];
        foreach(var flow in new[]{DataFlow.Capture,DataFlow.Render})
        {
            foreach(var d in enumerator.EnumerateAudioEndPoints(flow,DeviceState.Active))
            {
                using(d)
                {
                    string name=d.FriendlyName;
                    bool cable=AudioEngine.IsCable(name);
                    if(flow==DataFlow.Capture && cable)input.Add(new Endpoint(d.ID,name));
                    else if(flow==DataFlow.Render && !cable)output.Add(new Endpoint(d.ID,name));
                }
            }
        }
        string? defaultId=null;
        if(enumerator.HasDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia))
        {
            using var def=enumerator.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            defaultId=def.ID;
        }
        return new EndpointList(input,output,defaultId);
    }
    private static void Select(ComboBox box,string? id)
    {
        for(int i=0;i<box.Items.Count;i++)if(box.Items[i] is Endpoint item && item.Id==id){box.SelectedIndex=i;return;}
        if(box.Items.Count>0)box.SelectedIndex=0;
    }
    private void RunClick(object sender,RoutedEventArgs e)
    {
        if(refreshing)return;
        if(engine!=null){Stop();return;}
        if(InputBox.SelectedItem is not Endpoint source || OutputBox.SelectedItem is not Endpoint dest)
        {Notify(L.Bi("Sélectionne le câble virtuel et tes écouteurs.","Select the virtual cable and your headphones."),true);return;}
        try
        {
            foreach(var role in new[]{Role.Multimedia,Role.Console,Role.Communications})
            {
                if(!devices.HasDefaultAudioEndpoint(DataFlow.Render,role))continue;
                using var def=devices.GetDefaultAudioEndpoint(DataFlow.Render,role);
                if(AudioEngine.IsCable(def.FriendlyName))throw new InvalidOperationException(L.Bi("Ne mets pas VB-CABLE comme sortie Windows par défaut.","Do not set VB-CABLE as the default Windows output."));
            }
            var candidate=new AudioEngine();
            engine=candidate;
            candidate.Fault+=msg=>
            {
                if(closing || Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(new Action(()=>
                {
                    if(!closing && ReferenceEquals(engine,candidate)){Stop(false);Notify("Audio : "+msg,true);}
                }));
            };
            runningInput=devices.GetDevice(source.Id);
            runningOutput=devices.GetDevice(dest.Id);
            candidate.Start(runningInput,runningOutput,20*(LatencyBox.SelectedIndex+1),CurrentSettings());
            InputBox.IsEnabled=OutputBox.IsEnabled=LatencyBox.IsEnabled=RefreshButton.IsEnabled=false;
            EngineState.Text=L.Bi("Moteur actif","Engine running"); StatusDot.Fill=Brush("Accent");
            RunLabel.Text=L.Bi("Arrêter","Stop");RunIcon.Data=Geometry.Parse("M 0 0 H 10 V 10 H 0 Z");
            UpdateEq();UpdateStats();
            SetRouteNotice("Câble traité. Les autres applications restent sur leur propre sortie.","Cable processing active. Other apps remain on their own outputs.");
            Notify(L.Bi("Traitement audio démarré.","Audio processing started."));
            _=AutoScan();
        }
        catch(Exception ex){ErrorLog.Write("Démarrage",ex);Stop(false);Notify(L.Bi("Démarrage : ","Start: ")+ex.Message,true);}
    }
    private void Stop(bool notify=true)
    {
        var old=engine;engine=null;old?.Dispose();
        runningInput?.Dispose();runningInput=null;
        runningOutput?.Dispose();runningOutput=null;
        InputBox.IsEnabled=OutputBox.IsEnabled=LatencyBox.IsEnabled=RefreshButton.IsEnabled=true;
        EngineState.Text=L.Bi("Moteur arrêté","Engine stopped");StatusDot.Fill=Brush("Muted");
        RunLabel.Text=L.Bi("Démarrer","Start");RunIcon.Data=Geometry.Parse("M 0 0 L 9 5.5 L 0 11 Z");
        InputMeter.Value=0; MeterText.Text="−∞ dBFS";
        RateValue.Text=QueueValue.Text=MissingValue.Text=DroppedValue.Text=ClippedValue.Text="—";
        MissingValue.ToolTip=DroppedValue.ToolTip=ClippedValue.ToolTip=null;
        ClippedValue.Foreground=Brush("Text");DroppedValue.Foreground=Brush("Text");
        CapturedValue.Text=L.Bi("WASAPI · Stéréo","WASAPI · Stereo");
        if(AutoProfile.IsChecked==true)SetAutoStatus("Auto : moteur arrêté.","Auto: engine stopped.");
        if(!closing)UpdateEq();
        if(notify)
        {
            SetRouteNotice("La cible reste routée vers le câble. Remets sa sortie sur Par défaut pour retrouver le son direct.","The target remains routed to the cable. Set its output to Default to restore direct sound.");
            Notify(L.Bi("Traitement audio arrêté.","Audio processing stopped."));
        }
    }
    private void UpdateStats()
    {
        if(engine is not { } e)return;
        double peak=Math.Clamp(e.Peak,0,1);
        double db=peak>0?20*Math.Log10(peak):double.NegativeInfinity;
        InputMeter.Value=double.IsFinite(db)?Math.Clamp((db+60)/60,0,1):0;
        MeterText.Text=double.IsFinite(db)?$"{db:0.0} dBFS":"−∞ dBFS";
        RateValue.Text=$"{e.CaptureRate/1000.0:0.#} kHz";
        QueueValue.Text=$"{e.BufferedMs} ms";
        MissingValue.Text=e.Missing.ToString("N0");MissingValue.ToolTip=L.Bi($"{e.Missing:N0} trames remplacées par silence (dont démarrage)",$"{e.Missing:N0} frames replaced with silence (including startup)");
        DroppedValue.Text=e.Dropped.ToString("N0");DroppedValue.ToolTip=L.Bi($"{e.Dropped:N0} trames perdues",$"{e.Dropped:N0} dropped frames");
        ClippedValue.Text=e.Clipped.ToString("N0");ClippedValue.ToolTip=L.Bi($"{e.Clipped:N0} échantillons écrêtés",$"{e.Clipped:N0} clipped samples");
        DroppedValue.Foreground=Brush(e.Dropped>0?"Error":"Text");
        ClippedValue.Foreground=Brush(e.Clipped>0?"Error":"Text");
        CapturedValue.Text=L.Bi($"{e.Captured:N0} trames reçues · Stéréo",$"{e.Captured:N0} received frames · Stereo");
    }
    private void MixerClick(object sender,RoutedEventArgs e)
    {
        try{Process.Start(new ProcessStartInfo("ms-settings:apps-volume"){UseShellExecute=true});}
        catch(Exception ex){Notify(ex.Message,true);}
    }
    private void Notify(string msg,bool error=false){Message.Text=msg;Message.Foreground=Brush(error?"Error":"Muted");Message.ToolTip=msg;}
    private void LoadLibrary()
    {
        try
        {
            profiles=library.Load(Path.Combine(ProfileLibrary.DefaultDirectory,"profile.json")).ToList();
            RebuildProfiles(null);
        }
        catch(Exception ex)
        {
            libraryBlocked=true; RebuildProfiles(null);
            SetAutoStatus("Bibliothèque inaccessible ; fichier conservé.","Profile library unavailable; file preserved.");
            ErrorLog.Write("Chargement de profils",ex);
            AutoStatus.ToolTip=ex.Message;
        }
    }
    private bool IsDirty()
    {
        if(selectedProfile==null)return false;
        var s=CurrentSettings();
        return s.Enabled!=selectedProfile.Enabled||Math.Abs(s.Preamp-selectedProfile.Preamp)>0.0001||s.Gains.Zip(selectedProfile.Gains).Any(p=>Math.Abs(p.First-p.Second)>.0001);
    }
    private bool ConfirmDiscard()=>!IsDirty()||MessageBox.Show(this,L.Bi("Les modifications du profil courant ne sont pas sauvegardées. Les abandonner ?","Discard unsaved changes to this profile?"),L.Bi("Profil modifié","Modified profile"),MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes;
    private void RebuildProfiles(Guid? id)
    {
        switchingProfile=true;
        try
        {
            var choices=new[]{new ProfileChoice(null)}.Concat(profiles.OrderBy(p=>p.Name,StringComparer.CurrentCultureIgnoreCase).Select(p=>new ProfileChoice(p))).ToList();
            ProfileBox.ItemsSource=choices;
            var choice=choices.FirstOrDefault(c=>c.Profile?.Id==id)??choices[0];
            ProfileBox.SelectedItem=choice; selectedProfile=choice.Profile;
            EditProfileButton.IsEnabled=DeleteProfileButton.IsEnabled=selectedProfile!=null;
            if(selectedProfile!=null)SetValues(selectedProfile.Gains,selectedProfile.Preamp,selectedProfile.Enabled);
            if(AutoProfile.IsChecked!=true)SetManualStatus();
        }
        finally{switchingProfile=false;}
    }
    private void ProfileSelectionChanged(object sender,SelectionChangedEventArgs e)
    {
        if(!ready||switchingProfile||ProfileBox.SelectedItem is not ProfileChoice choice)return;
        if(!ConfirmDiscard())
        {
            switchingProfile=true;
            ProfileBox.SelectedItem=ProfileBox.Items.OfType<ProfileChoice>().FirstOrDefault(c=>c.Profile?.Id==selectedProfile?.Id);
            switchingProfile=false;return;
        }
        // Explicit manual selection overrides the automatic mode.
        AutoProfile.IsChecked=false;
        selectedProfile=choice.Profile;
        EditProfileButton.IsEnabled=DeleteProfileButton.IsEnabled=selectedProfile!=null;
        if(selectedProfile!=null){SetValues(selectedProfile.Gains,selectedProfile.Preamp,selectedProfile.Enabled);Notify(L.Bi($"Profil « {selectedProfile.Name} » chargé.",$"Profile “{selectedProfile.Name}” loaded."));}
        SetManualStatus();
    }
    private bool SaveLibrary(IEnumerable<EqProfile> next,Guid? selected)
    {
        if(libraryBlocked){Notify(L.Bi("Bibliothèque inaccessible ; aucun fichier écrasé.","Profile library unavailable; no file overwritten."),true);return false;}
        try
        {
            var validated=ProfileLibrary.Validate(next).ToList();
            library.Save(validated);
            profiles=validated;
            RebuildProfiles(selected);
            return true;
        }
        catch(Exception ex){Notify(ex.Message,true);return false;}
    }
    private void NewProfileClick(object sender,RoutedEventArgs e)=>OpenProfileDialog(false,null);
    private void ImportProfileClick(object sender,RoutedEventArgs e)=>OpenProfileDialog(true,null);
    private void EditProfileClick(object sender,RoutedEventArgs e){if(selectedProfile!=null)OpenProfileDialog(false,selectedProfile);}
    private void OpenProfileDialog(bool import,EqProfile? edit)
    {
        if(libraryBlocked){Notify(L.Bi("Bibliothèque inaccessible.","Profile library unavailable."),true);return;}
        // Creating from the current sliders is a way to KEEP unsaved changes.
        if((import||edit!=null)&&!ConfirmDiscard())return;
        profileModal=true;
        try
        {
            var dialog=new ProfileDialog(profiles,CurrentSettings(),import,edit){Owner=this};
            if(dialog.ShowDialog()!=true||dialog.Result is not EqProfile result)return;
            AutoProfile.IsChecked=false;
            if(SaveLibrary(profiles.Where(p=>p.Id!=result.Id).Append(result),result.Id))
            {
                Notify(dialog.ImportWarning is null?L.Bi($"Profil « {result.Name} » enregistré.",$"Profile “{result.Name}” saved."):L.Bi($"Profil « {result.Name} » importé. {dialog.ImportWarning}",$"Profile “{result.Name}” imported. {dialog.ImportWarning}"));
            }
        }
        finally{profileModal=false;}
    }
    private void SaveClick(object sender,RoutedEventArgs e)
    {
        if(selectedProfile==null){OpenProfileDialog(false,null);return;}
        var p=EqProfile.Create(selectedProfile.Name,selectedProfile.ProcessName,CurrentSettings(),selectedProfile.Id);
        if(SaveLibrary(profiles.Where(x=>x.Id!=p.Id).Append(p),p.Id))Notify(L.Bi($"Profil « {p.Name} » sauvegardé.",$"Profile “{p.Name}” saved."));
    }
    private void DeleteProfileClick(object sender,RoutedEventArgs e)
    {
        if(selectedProfile is not EqProfile p)return;
        profileModal=true;
        try
        {
            if(MessageBox.Show(this,L.Bi($"Supprimer le profil « {p.Name} » ?",$"Delete profile “{p.Name}”?"),L.Bi("Profils","Profiles"),MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            AutoProfile.IsChecked=false;
            if(SaveLibrary(profiles.Where(x=>x.Id!=p.Id),null))Notify(L.Bi("Profil supprimé. Les curseurs actuels sont conservés.","Profile deleted. Current sliders kept."));
        }
        finally{profileModal=false;}
    }
    private void ExportClick(object sender,RoutedEventArgs e)
    {
        var s=CurrentSettings();
        string filename=new string((selectedProfile?.Name??"IsolateEQ-profile").Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray()).TrimEnd(' ','.');
        var dialog=new SaveFileDialog {Filter=L.Bi("Profil Isolate EQ (*.json)|*.json","Isolate EQ profile (*.json)|*.json"),FileName=filename.Length>0?filename:"IsolateEQ-profile",AddExtension=true,DefaultExt=".json"};
        if(dialog.ShowDialog(this)!=true)return;
        try
        {
            File.WriteAllText(dialog.FileName,JsonSerializer.Serialize(new{Gains=s.Gains,Preamp=s.Preamp,Enabled=s.Enabled},new JsonSerializerOptions{WriteIndented=true}));
            Notify(L.Bi("Profil exporté.","Profile exported."));
        }
        catch(Exception ex){Notify(ex.Message,true);}
    }
    private void AutoProfileChanged(object sender,RoutedEventArgs e)
    {
        if(!ready)return;
        if(AutoProfile.IsChecked==true)SetAutoStatus("Recherche d’une application sur le câble…","Looking for an application on the cable…");
        else SetAutoStatus("Sélection manuelle","Manual selection");
        if(AutoProfile.IsChecked==true)_=AutoScan();
    }
    private async Task AutoScan()
    {
        if(closing||profileModal||scanBusy||AutoProfile.IsChecked!=true)return;
        if(engine is not {} activeEngine||InputBox.SelectedItem is not Endpoint input)
        {SetAutoStatus("Auto : démarre le moteur.","Auto: start the engine.");return;}
        if(IsDirty()){SetAutoStatus("Auto en pause : sauvegarde les modifications.","Auto paused: save changes.");return;}
        if(!profiles.Any(p=>p.ProcessName.Length>0)){SetAutoStatus("Auto : associe un profil à une application.","Auto: associate a profile with an application.");return;}
        scanBusy=true;
        try
        {
            var result=await Task.Run(()=>ApplicationSessions.Scan(input.Id));
            if(closing||profileModal||AutoProfile.IsChecked!=true||!ReferenceEquals(engine,activeEngine)||IsDirty())return;
            if(result.Problem is {} problem){SetAutoStatus(problem.Fr,problem.En);return;}
            if(result.Processes.Length==0){SetAutoStatus("Auto : aucune application active sur le câble.","Auto: no active application on the cable.");return;}
            if(result.Processes.Length>1){SetAutoStatus("Auto en pause : plusieurs applications sur le câble ; profil conservé.","Auto paused: multiple apps on the cable; current profile kept.");return;}
            var match=ProfileLibrary.Resolve(profiles,result.Processes);
            if(match==null)
            {
                if(selectedProfile!=null||EqEnabled.IsChecked==true)
                {
                    RebuildProfiles(null);SetValues(new float[13],0,false);
                    Notify(L.Bi($"Aucun profil pour {result.Processes[0]}.exe : EQ en bypass.",$"No profile for {result.Processes[0]}.exe: EQ bypassed."));
                }
                SetAutoStatus($"Auto : {result.Processes[0]}.exe · bypass (aucun profil)",$"Auto: {result.Processes[0]}.exe · bypass (no profile)");return;
            }
            if(match.Id!=selectedProfile?.Id){RebuildProfiles(match.Id);Notify(L.Bi($"Profil « {match.Name} » activé automatiquement.",$"Profile “{match.Name}” activated automatically."));}
            SetAutoStatus($"Auto : {result.Processes[0]}.exe → {match.Name}",$"Auto: {result.Processes[0]}.exe → {match.Name}");
        }
        catch(Exception ex)
        {
            if(!closing&&AutoProfile.IsChecked==true){SetAutoStatus("Auto indisponible : "+ex.Message,"Auto unavailable: "+ex.Message);AutoStatus.ToolTip=ex.Message;}
        }
        finally{scanBusy=false;}
    }
    private sealed record Endpoint(string Id,string Name){public override string ToString()=>Name;}
    private sealed record EndpointList(List<Endpoint> Input,List<Endpoint> Output,string? DefaultId);
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    private void UseDarkTitleBar()
    {
        try {int enabled=1;DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,20,ref enabled,4);}
        catch(DllNotFoundException){} catch(EntryPointNotFoundException){}
    }
}
