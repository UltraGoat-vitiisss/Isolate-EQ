using IsolateEQ;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
const int rate=48000;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
float[] Tone(double freq,double amp=.08)
{
    var a=new float[rate*2];
    for(int i=0;i<rate;i++)a[i*2]=(float)(amp*Math.Sin(2*Math.PI*freq*i/rate));
    return a;
}
double Rms(float[] a)=>Math.Sqrt(a.Skip(rate).Where((_,i)=>i%2==0).Select(x=>(double)x*x).Average());
var flat=new EqSettings(new float[13],0);
var data=Tone(3000);var original=(float[])data.Clone();
new Equalizer(rate,flat).Process(data,0,data.Length);
Check(data.Zip(original,(a,b)=>Math.Abs(a-b)).Max()<1e-5,"neutral EQ");
var gains=new float[13];gains[7]=6;
var eq=new Equalizer(rate,new EqSettings(gains,0));
eq.Process(data,0,data.Length);
double db=20*Math.Log10(Rms(data)/Rms(original));
Check(Math.Abs(db-6)<.12,"3 kHz gain +6 dB ("+db.ToString("F3")+")");
Check(data.Where((_,i)=>i%2==1).All(x=>x==0),"stereo isolation");
var low=Tone(100);double lowBefore=Rms(low);
eq=new Equalizer(rate,new EqSettings(gains,0));eq.Process(low,0,low.Length);
Check(Math.Abs(20*Math.Log10(Rms(low)/lowBefore))<.1,"out-of-band response");
data=Tone(3000);eq=new Equalizer(rate,new EqSettings(gains,-12,false));
eq.Process(data,0,data.Length);
Check(data.SequenceEqual(original),"bypass ignores preamp and EQ");
data=Tone(3000,.9);eq=new Equalizer(rate,new EqSettings(gains,0));eq.Process(data,0,data.Length);
Check(eq.ClippedSamples>0 && data.All(x=>Math.Abs(x)<=1),"hard-clip guard and counter");
data=Tone(3000);eq=new Equalizer(rate,flat);eq.Update(new EqSettings(gains,0));eq.Process(data,0,data.Length);
Check(data.All(float.IsFinite) && Math.Abs(20*Math.Log10(Rms(data)/Rms(original))-6)<.12,"live transition");
foreach(int sr in new[]{44100,48000,96000,192000})
{
    eq=new Equalizer(sr,new EqSettings(Enumerable.Repeat(12f,13),-24));var impulse=new float[8192];impulse[0]=1;eq.Process(impulse,0,impulse.Length);
    Check(impulse.All(float.IsFinite),"finite impulse at "+sr);
}
var q=new StereoBuffer(3);q.Push([1,2,3,4],4);q.Push([5,6,7,8],4);
var read=new float[8];q.Pull(read,0,8);
Check(read.SequenceEqual(new float[]{3,4,5,6,7,8,0,0}) && q.DroppedFrames==1 && q.MissingFrames==1,"bounded buffer, under/overflow counters");
var combined=new EqSettings(EqSettings.Example,EqSettings.ExamplePreamp);
foreach(double freq in new[]{125.0,3000.0,8000.0})
{
    var t=Tone(freq);
    double before=Rms(t);
    new Equalizer(rate,combined).Process(t,0,t.Length);
    double measured=20*Math.Log10(Rms(t)/before);
    double theoretical=ResponseMath.GainDb(combined,rate,freq);
    Check(Math.Abs(measured-theoretical)<.12,$"response graph vs DSP at {freq} Hz ({measured:F3} vs {theoretical:F3} dB)");
}
Check(Math.Abs(ResponseMath.GainDb(new EqSettings(new float[13],-6),rate,1000)+6)<1e-10,"response graph includes preamp");
Check(ResponseMath.GainDb(new EqSettings(gains,-12,false),rate,3000)==0,"response graph bypass");
// Exact playback path, without requiring Windows audio devices.
var originalQueue=new StereoBuffer(8);
originalQueue.Push([.25f,-.5f,.75f,-.125f],4);
try
{
    var oldAdapter=new SampleToWaveProvider(new PlaybackSource(originalQueue,new Equalizer(rate,flat),rate));
    oldAdapter.Read(new byte[24],0,24);
    Console.WriteLine("NOTE: old adapter did not fail on this runtime");
}
catch(ArrayTypeMismatchException ex){Console.WriteLine("REPRODUCED: "+ex.Message);}
catch(InvalidCastException ex){Console.WriteLine("REPRODUCED: "+ex.Message);}

var playQueue=new StereoBuffer(8);
playQueue.Push([.25f,-.5f,.75f,-.125f],4);
var playback=new PlaybackProvider(new PlaybackSource(playQueue,new Equalizer(rate,flat),rate));
var bytes=Enumerable.Repeat((byte)0xAD,32).ToArray();
int written=playback.Read(bytes,4,24);
Check(written==24 && BitConverter.ToSingle(bytes,4)==.25f && BitConverter.ToSingle(bytes,8)==-.5f
    && BitConverter.ToSingle(bytes,12)==.75f && BitConverter.ToSingle(bytes,16)==-.125f
    && BitConverter.ToSingle(bytes,20)==0 && BitConverter.ToSingle(bytes,24)==0
    && bytes.Take(4).Concat(bytes.Skip(28)).All(x=>x==0xAD),"playback adapter stereo float format, offset and silence padding");
Check(playQueue.MissingFrames==1,"playback adapter underflow counter");
playQueue.Push([.125f,.25f],2);
Check(playback.Read(bytes,0,15)==8 && BitConverter.ToSingle(bytes,0)==.125f && BitConverter.ToSingle(bytes,4)==.25f,"playback adapter returns whole stereo frames");
var resampleQueue=new StereoBuffer(44100);
var resampleData=new float[88200];
for(int i=0;i<44100;i++) {resampleData[i*2]=(float)(.1*Math.Sin(2*Math.PI*1000*i/44100));resampleData[i*2+1]=0;}
resampleQueue.Push(resampleData,resampleData.Length);
var converted=new PlaybackProvider(new WdlResamplingSampleProvider(new PlaybackSource(resampleQueue,new Equalizer(44100,flat),44100),48000));
var block=new byte[4096];
int count=converted.Read(block,0,block.Length);
var floats=new float[count/4];Buffer.BlockCopy(block,0,floats,0,count);
Check(count==block.Length && converted.WaveFormat.SampleRate==48000 && floats.All(float.IsFinite) && floats.Any(x=>Math.Abs(x)>.01f),"resampled 44.1 to 48 kHz via playback adapter");
Check(floats.Where((_,i)=>i%2==1).All(x=>x==0),"resample stereo separation");
Console.WriteLine("All DSP, response and playback checks passed.");


// Profile import and persistence.
var json=System.Text.Json.JsonSerializer.Serialize(new{Gains=EqSettings.Example,Preamp=-7.5,Enabled=false});
var native=ProfileImporter.Parse(json);
Check(native.Settings.Gains.SequenceEqual(EqSettings.Example)&&native.Settings.Preamp==-7.5f&&!native.Settings.Enabled&&native.Warning==null,"native JSON profile exact");
var pk=ProfileImporter.Parse("Preamp: -6.5 dB\nFilter 1: ON PK Fc 3000 Hz Gain 4.2 dB Q 1.4\nFilter 2: OFF PK Fc 6000 Hz Gain 12 dB Q 1.4");
Check(pk.Settings.Gains[7]==4.2f&&pk.Settings.Gains[9]==0&&pk.Settings.Preamp==-6.5f&&pk.Warning==null,"equalizer APO matching PK exact");
var other=ProfileImporter.Parse("Preamp: -4 dB\nFilter: ON PK Fc 3100 Hz Gain 3 dB Q 1.2");
Check(other.Warning!=null&&other.Settings.Gains.Any(v=>v!=0)&&Math.Abs(ResponseMath.GainDb(other.Settings,48000,3100)-(-1))<.8,"approximate arbitrary PK conversion");
var graphic=ProfileImporter.Parse("Preamp: -4 dB\nGraphicEQ: 20 0; 100 0; 1000 2; 3000 3; 6000 0; 20000 0");
Check(graphic.Warning!=null&&graphic.Settings.Gains.Any(v=>v>0)&&graphic.Settings.Preamp==-4,"GraphicEQ conversion");
void Reject(Action a,string name){try{a();}catch(Exception){Check(true,name);return;}Check(false,name);}
Reject(()=>ProfileImporter.Parse("Include: another-file.txt"),"import rejects unsupported commands");
Reject(()=>ProfileImporter.Parse("Preamp: 10 dB"),"import rejects unsupported preamp");
Reject(()=>ProfileImporter.Parse("{\"Gains\":[1,2],\"Preamp\":0}"),"import rejects wrong band count");

string storeDir=Path.Combine(Path.GetTempPath(),"isolate-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(storeDir);
try
{
    var legacy=Path.Combine(storeDir,"profile.json");File.WriteAllText(legacy,json);
    var store=new ProfileLibrary(Path.Combine(storeDir,"profiles.json"));
    var migrated=store.Load(legacy);
    Check(migrated.Count==1&&migrated[0].Gains.SequenceEqual(EqSettings.Example)&&File.ReadAllText(legacy)==json,"legacy profile migrated non-destructively");
    var apex=EqProfile.Create("Apex competitive",@"C:\Games\r5apex.exe",pk.Settings);
    var spotify=EqProfile.Create("Musique","SPOTIFY.EXE",native.Settings);
    store.Save(new[]{apex,spotify});
    var list=store.Load();
    Check(list.Count==2&&list[0].Id==apex.Id&&list[0].Gains.SequenceEqual(pk.Settings.Gains),"named profile persistence");
    Check(ProfileLibrary.Resolve(list,new[]{"R5APEX","r5apex.exe"})?.Id==apex.Id,"automatic process matching, case insensitive");
    Check(ProfileLibrary.Resolve(list,new[]{"r5apex","spotify"})==null,"automatic ambiguity prevents switching");
    Check(ProfileLibrary.Resolve(list,new[]{"brave"})==null,"unassociated app no matching profile");
    Reject(()=>store.Save(new[]{apex,EqProfile.Create("Other","r5apex",flat)}),"duplicate application rejected");
    Reject(()=>store.Save(new[]{apex,EqProfile.Create("APEX COMPETITIVE","other",flat)}),"duplicate profile name rejected");
    Check(store.Load().Count==2,"failed validation preserves library");
}finally{Directory.Delete(storeDir,true);}
// WPF selector item identity must not change as bindings subscribe/unsubscribe.
var manualChoice=new ProfileChoice(null);
var namedChoice=new ProfileChoice(EqProfile.Create("Test profile","r5apex",flat));
var selectedChoices=new HashSet<ProfileChoice>{manualChoice,namedChoice};
int manualHash=manualChoice.GetHashCode(),namedHash=namedChoice.GetHashCode();
int labelEvents=0;
System.ComponentModel.PropertyChangedEventHandler labelChanged=(_,e)=>{if(e.PropertyName=="Label")labelEvents++;};
string previousLanguage=L.Language;
try
{
    manualChoice.PropertyChanged+=labelChanged;
    namedChoice.PropertyChanged+=labelChanged;
    Check(manualChoice.GetHashCode()==manualHash&&namedChoice.GetHashCode()==namedHash
        &&selectedChoices.Contains(manualChoice)&&selectedChoices.Contains(namedChoice),"profile selector identity stable after binding subscription");
    L.Language="fr";manualChoice.RefreshLanguage();
    Check(manualChoice.Label=="Réglages manuels","manual option translates to French");
    L.Language="en";manualChoice.RefreshLanguage();
    Check(manualChoice.Label=="Manual settings"&&labelEvents==2&&namedChoice.Label=="Test profile  ·  r5apex.exe","manual option translates without replacing selected item");
    manualChoice.PropertyChanged-=labelChanged;
    namedChoice.PropertyChanged-=labelChanged;
    Check(selectedChoices.Contains(manualChoice)&&selectedChoices.Contains(namedChoice)
        &&manualChoice.GetHashCode()==manualHash&&namedChoice.GetHashCode()==namedHash,"profile selector identity stable after binding removal");
    Check(!manualChoice.Equals(new ProfileChoice(null))&&!namedChoice.Equals(new ProfileChoice(namedChoice.Profile)),"profile selector items retain distinct reference identity");
}
finally
{
    manualChoice.PropertyChanged-=labelChanged;
    namedChoice.PropertyChanged-=labelChanged;
    L.Language=previousLanguage;
}
Console.WriteLine("All profile checks passed.");
var prefsPath=Path.Combine(Path.GetTempPath(),"isolate-prefs-"+Guid.NewGuid().ToString("N"),"settings.json");
try
{
    var preferences=new Preferences("fr",true,false);
    preferences.Save(prefsPath);
    Check(Preferences.Load(prefsPath)==preferences,"preferences persist language, guide and tray");
    File.WriteAllText(prefsPath,"invalid");
    Check(Preferences.Load(prefsPath)==Preferences.Default(),"corrupt preferences fall back safely");
    File.WriteAllText(prefsPath,"{\"Language\":\"xx\",\"GuideSeen\":true,\"MinimizeToTray\":false}");
    Check(Preferences.Load(prefsPath)==Preferences.Default(),"invalid language falls back");
    L.Language="fr";Check(L.Get("T004")=="Démarrer"&&L.Bi("oui","yes")=="oui","French localization");
    L.Language="en";Check(L.Get("T004")=="Start"&&L.Bi("oui","yes")=="yes","English localization");
    int translationUpdates=0;
    System.ComponentModel.PropertyChangedEventHandler handler=(_,e)=>{if(e.PropertyName=="Item[]")translationUpdates++;};
    L.Text.PropertyChanged+=handler;
    try
    {
        var status=new LocalizedText("Moteur actif","Engine running");
        L.Language="fr";
        Check(L.Text["T138"]=="Paramètres"&&status.ToString()=="Moteur actif","live localization French");
        L.Language="en";
        Check(L.Text["T138"]=="Settings"&&status.ToString()=="Engine running","live localization English");
        L.Language="en";
        Check(translationUpdates==2,"language change notifies bindings once per actual change");
    }
    finally{L.Text.PropertyChanged-=handler;}

}finally{Directory.Delete(Path.GetDirectoryName(prefsPath)!,true);}

// App discovery: real game identities, duplicate names and Steam custom locations.
var discovered=ApplicationDiscoveryRules.Merge(new[]{
    new ApplicationChoice("Apex","r5apex.exe"),new ApplicationChoice("Another name","R5APEX.EXE",true),
    new ApplicationChoice("Riot launcher","RiotClientServices.exe"),new ApplicationChoice("League client","LeagueClient.exe"),
    new ApplicationChoice("League","League of Legends.exe"),new ApplicationChoice("Valorant","VALORANT-Win64-Shipping.exe"),
    new ApplicationChoice("CS","cs2.exe"),new ApplicationChoice("Steam","steam.exe"),new ApplicationChoice("Uninstall","unins000.exe"),
    new ApplicationChoice("Discord","Discord.exe"),new ApplicationChoice("Discord","Update.exe")
});
Check(discovered.Count==5,"discovery de-duplicates and excludes known launcher/updater/uninstaller executables");
Check(discovered[0].Name=="Apex Legends"&&discovered[0].Running,"discovery prioritizes running game and canonical display name");
Check(discovered.Any(x=>x.Name=="League of Legends"&&x.Executable=="League of Legends.exe")&&
      discovered.Any(x=>x.Name=="VALORANT"&&x.Executable=="VALORANT-Win64-Shipping.exe")&&
      discovered.Any(x=>x.Name=="Counter-Strike 2"&&x.Executable=="cs2.exe"),"known game playback executable mapping");
Check(EqProfile.Create("Test",discovered[0].Executable,flat).ProcessName.Equals("r5apex",StringComparison.OrdinalIgnoreCase),"discovery selection compatible with existing profile resolver");
Check(ApplicationDiscoveryRules.SteamLibraries("""
"libraryfolders"
{
    "0"
    {
        "path"  "D:\\SteamLibrary"
    }
    "1"    "E:\\Other Library"
}
""").SequenceEqual(new[]{@"D:\SteamLibrary",@"E:\Other Library"}),"Steam library parsing including non-default drives");
Check(ApplicationDiscoveryRules.SteamInstallDirectory("\"installdir\" \"Apex Legends\"")=="Apex Legends"&&
      ApplicationDiscoveryRules.SteamInstallDirectory("\"installdir\" \"../bad\"")==null,"Steam manifest folder parsing and traversal rejection");
Check(ApplicationDiscoveryRules.GameExecutablePaths("root").Any(p=>p.EndsWith("ShooterGame/Binaries/Win64/VALORANT-Win64-Shipping.exe")),"installed Valorant candidate path");
// Pack 46 adds a secondary 16-channel render endpoint to the standard cable.
Check(CableEndpointRules.IsAuxiliary16Channel("CABLE In 16 Ch (VB-Audio Virtual Cable)"),"Pack 46 secondary endpoint recognized");
Check(CableEndpointRules.IsAuxiliary16Channel("2- CABLE In 16 Ch (VB-Audio Virtual Cable)"),"Windows-numbered secondary endpoint recognized");
Check(!CableEndpointRules.IsAuxiliary16Channel("CABLE Input (VB-Audio Virtual Cable)") &&
      !CableEndpointRules.IsAuxiliary16Channel("CABLE-A Input (VB-Audio Cable A)") &&
      !CableEndpointRules.IsAuxiliary16Channel("CABLE In 16 Ch (Another Driver)"),"standard and other cables are not ignored");

// FPS preset change: boosts only the original zero bands, conservatively adjusts preamp.
var oldFps=new EqSettings([-6,-5,-4,-2,0,1,3,4,3,1,0,-1,-2],-7);
var newFps=new EqSettings(EqSettings.Example,EqSettings.ExamplePreamp);
Check(newFps.Gains.SequenceEqual(new float[]{-6,-5,-4,-2,2,1,3,4,3,1,1,-1,-2}),"FPS preset preserves all previous cuts/boosts and raises 500 Hz / 8 kHz");
Check(ResponseMath.GainDb(newFps,48000,500)>ResponseMath.GainDb(oldFps,48000,500)+1.4 &&
      ResponseMath.GainDb(newFps,48000,8000)>ResponseMath.GainDb(oldFps,48000,8000)+.4,"FPS actual response increases at former zero bands including preamp");
foreach(int sr in new[]{44100,48000,88200,96000,176400,192000})
{
    double peak=Enumerable.Range(0,4097).Max(i=>ResponseMath.GainDb(newFps,sr,20*Math.Pow(sr/40.0,i/4096.0)));
    Check(peak<0,$"FPS theoretical steady-state peak below 0 dB at {sr} Hz ({peak:F2} dB)");
}
