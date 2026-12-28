using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace IsolateEQ;

internal static class ApplicationDiscovery
{
    // All reads run off the UI thread, no application is started and no whole-drive scan is used.
    public static IReadOnlyList<ApplicationChoice> Scan(CancellationToken cancellation)
    {
        var result=new List<ApplicationChoice>();
        var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var steamRoots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string? path,string? label=null,bool running=false)
        {
            if(cancellation.IsCancellationRequested||string.IsNullOrWhiteSpace(path))return;
            try
            {
                path=Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
                if(!LocalPath(path)||!File.Exists(path))return;
                string exe=Path.GetFileName(path);
                if(!exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||ApplicationDiscoveryRules.Ignore(exe))return;
                string name=ApplicationDiscoveryRules.KnownName(exe)??label??"";
                if(string.IsNullOrWhiteSpace(name))
                {
                    try{name=FileVersionInfo.GetVersionInfo(path).ProductName??"";}catch{}
                }
                if(string.IsNullOrWhiteSpace(name))name=Path.GetFileNameWithoutExtension(exe);
                result.Add(new(name.Trim(),exe,running));
            }catch{}
        }
        void Root(string? p,HashSet<string> set)
        {
            if(string.IsNullOrWhiteSpace(p))return;
            try{p=Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'));if(LocalPath(p)&&Directory.Exists(p))set.Add(p);}catch{}
        }
        foreach(var p in Process.GetProcesses())
        {
            using(p)
            {
                if(cancellation.IsCancellationRequested)continue;
                try
                {
                    string exe=p.ProcessName+".exe";
                    string? known=ApplicationDiscoveryRules.KnownName(exe);
                    if(ApplicationDiscoveryRules.Ignore(exe)||(known==null&&p.MainWindowHandle==IntPtr.Zero))continue;
                    string? path=null;
                    try{path=p.MainModule?.FileName;}catch{}
                    if(path!=null)Add(path,known,true);
                    else result.Add(new(known??p.ProcessName,exe,true)); // access-denied running application
                }catch{}
            }
        }
        foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
        foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
        {
            if(cancellation.IsCancellationRequested)break;
            try
            {
                using var key=RegistryKey.OpenBaseKey(hive,view);
                using(var paths=key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths"))
                if(paths!=null)foreach(string n in paths.GetSubKeyNames())
                {
                    if(cancellation.IsCancellationRequested)break;
                    try{using var sub=paths.OpenSubKey(n);Add(sub?.GetValue(null) as string);}catch{}
                }
                using(var steam=key.OpenSubKey(@"Software\Valve\Steam"))
                {Root(steam?.GetValue("InstallPath") as string,steamRoots);Root(steam?.GetValue("SteamPath") as string,steamRoots);}
                using(var uninstall=key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall"))
                if(uninstall!=null)foreach(string n in uninstall.GetSubKeyNames())
                {
                    if(cancellation.IsCancellationRequested)break;
                    try
                    {
                        using var sub=uninstall.OpenSubKey(n);
                        string name=sub?.GetValue("DisplayName") as string??"";
                        if(name.Contains("Apex Legends",StringComparison.OrdinalIgnoreCase)||name.Contains("League of Legends",StringComparison.OrdinalIgnoreCase)
                            ||name.Contains("VALORANT",StringComparison.OrdinalIgnoreCase)||name.Contains("Counter-Strike",StringComparison.OrdinalIgnoreCase))
                            Root(sub?.GetValue("InstallLocation") as string,roots);
                    }catch{}
                }
            }catch{}
        }
        // Common installs, plus Riot's registered locations (custom drives).
        foreach(string parent in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"C:\"})
        {
            if(string.IsNullOrEmpty(parent))continue;
            Root(Path.Combine(parent,"Steam"),steamRoots);
            foreach(string sub in new[]{"Riot Games/League of Legends","Riot Games/VALORANT","EA Games/Apex Legends","EA Games/Apex","Origin Games/Apex","Origin Games/Apex Legends"})Root(Path.Combine(parent,sub),roots);
        }
        try
        {
            foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed))
            {
                string disk=drive.RootDirectory.FullName;
                foreach(string sub in new[]{"Riot Games/League of Legends","Riot Games/VALORANT","EA Games/Apex Legends","EA Games/Apex","Origin Games/Apex"})Root(Path.Combine(disk,sub),roots);
            }
        }catch{}
        try
        {
            string riot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"Riot Games","RiotClientInstalls.json");
            if(File.Exists(riot)&&new FileInfo(riot).Length<2_000_000)
            {
                using var j=JsonDocument.Parse(File.ReadAllText(riot));
                if(j.RootElement.TryGetProperty("associated_client",out var a)&&a.ValueKind==JsonValueKind.Object)
                foreach(var prop in a.EnumerateObject())
                {
                    string path=prop.Name.Replace('/','\\');
                    if(LocalPath(path))Root(Directory.Exists(path)?path:Path.GetDirectoryName(path),roots);
                }
            }
        }catch{}
        foreach(string steam in steamRoots.ToArray())
        {
            try
            {
                string vdf=Path.Combine(steam,"steamapps","libraryfolders.vdf");
                if(File.Exists(vdf)&&new FileInfo(vdf).Length<2_000_000)
                    foreach(string library in ApplicationDiscoveryRules.SteamLibraries(File.ReadAllText(vdf)))Root(library,steamRoots);
            }catch{}
        }
        foreach(string steam in steamRoots)
        {
            foreach(var game in new[]{("1172470","Apex Legends"),("730","Counter-Strike Global Offensive")})
            {
                try
                {
                    string apps=Path.Combine(steam,"steamapps");
                    string manifest=Path.Combine(apps,"appmanifest_"+game.Item1+".acf");
                    string? folder=File.Exists(manifest)&&new FileInfo(manifest).Length<1_000_000?ApplicationDiscoveryRules.SteamInstallDirectory(File.ReadAllText(manifest)):null;
                    Root(Path.Combine(apps,"common",folder??game.Item2),roots);
                }catch{}
            }
        }
        foreach(string root in roots)
            foreach(string path in ApplicationDiscoveryRules.GameExecutablePaths(root))Add(path);
        try
        {
            string discord=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Discord");
            if(Directory.Exists(discord))
                foreach(string dir in Directory.EnumerateDirectories(discord,"app-*").Take(20))Add(Path.Combine(dir,"Discord.exe"),"Discord");
        }catch{}
        // Existing Start menu shortcuts to actual EXEs (not URI or launch arguments).
        object? shell=null;
        try
        {
            if(!cancellation.IsCancellationRequested)
            {
                var type=Type.GetTypeFromProgID("WScript.Shell");
                if(type!=null)shell=Activator.CreateInstance(type);
            }
            if(shell!=null)
            foreach(string folder in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)})
            {
                if(string.IsNullOrEmpty(folder)||!Directory.Exists(folder))continue;
                try
                {
                    foreach(string link in Directory.EnumerateFiles(folder,"*.lnk",new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint,MaxRecursionDepth=5}).Take(400))
                    {
                        if(cancellation.IsCancellationRequested)break;
                        object? shortcut=null;
                        try
                        {
                            shortcut=((dynamic)shell).CreateShortcut(link);
                            string target=((dynamic)shortcut).TargetPath;
                            Add(target,Path.GetFileNameWithoutExtension(link));
                        }catch{}
                        finally{if(shortcut!=null&&Marshal.IsComObject(shortcut))Marshal.FinalReleaseComObject(shortcut);}
                    }
                }catch{}
            }
        }catch{}
        finally{if(shell!=null&&Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell);}
        return ApplicationDiscoveryRules.Merge(result);
    }
    private static bool LocalPath(string p)=>p.Length>2&&char.IsLetter(p[0])&&p[1]==':'&&(p[2]=='\\'||p[2]=='/');
}
