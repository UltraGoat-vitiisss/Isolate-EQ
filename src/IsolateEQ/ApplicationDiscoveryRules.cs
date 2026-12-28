using System.IO;
using System.Text.RegularExpressions;

namespace IsolateEQ;

// Pure rules shared with offline regression checks.
public sealed record ApplicationChoice(string Name,string Executable,bool Running=false)
{
    public override string ToString()=>Running
        ? $"{Name} · {Executable} · {L.Bi("en cours","running")}"
        : $"{Name} · {Executable}";
}
public static class ApplicationDiscoveryRules
{
    private static readonly Dictionary<string,string> Known=new(StringComparer.OrdinalIgnoreCase)
    {
        ["r5apex.exe"]="Apex Legends",["r5apex_dx12.exe"]="Apex Legends",
        ["League of Legends.exe"]="League of Legends",
        ["VALORANT-Win64-Shipping.exe"]="VALORANT",
        ["cs2.exe"]="Counter-Strike 2",["csgo.exe"]="Counter-Strike: Global Offensive"
    };
    public static string? KnownName(string exe)=>Known.GetValueOrDefault(exe);
    public static bool IsKnown(string exe)=>Known.ContainsKey(exe);
    public static bool Ignore(string exe)
    {
        string n=exe.ToLowerInvariant();
        return n is "isolateeq.exe" or "explorer.exe" or "systemsettings.exe" or "applicationframehost.exe"
            or "riotclientservices.exe" or "leagueclient.exe" or "leagueclientux.exe"
            or "valorant.exe" or "steam.exe" or "eadesktop.exe" or "ealauncher.exe"
            or "epicgameslauncher.exe" or "msiexec.exe" or "cmd.exe" or "powershell.exe" or "update.exe" or "updater.exe"
            || n.Contains("uninstall")||n.StartsWith("unins")||n.Contains("crashreport")||n.EndsWith("setup.exe")||n.EndsWith("installer.exe");
    }
    public static IReadOnlyList<ApplicationChoice> Merge(IEnumerable<ApplicationChoice> choices)=>
        choices.Where(c=>!string.IsNullOrWhiteSpace(c.Name)&&c.Executable.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!Ignore(c.Executable))
            .GroupBy(c=>c.Executable,StringComparer.OrdinalIgnoreCase)
            .Select(g=>{
                var first=g.First();
                var name=KnownName(first.Executable)??g.OrderByDescending(c=>c.Name!=Path.GetFileNameWithoutExtension(c.Executable)).First().Name;
                return new ApplicationChoice(name,first.Executable,g.Any(c=>c.Running));
            })
            .OrderByDescending(c=>c.Running).ThenBy(c=>c.Name,StringComparer.CurrentCultureIgnoreCase).ThenBy(c=>c.Executable,StringComparer.OrdinalIgnoreCase).ToArray();

    public static IEnumerable<string> SteamLibraries(string vdf)
    {
        foreach(Match m in Regex.Matches(vdf,"(?im)^\\s*\"(?:path|[0-9]+)\"\\s+\"([^\"]+)\""))
        {
            string p=m.Groups[1].Value.Replace(@"\\",@"\");
            if(p.Length>2&&char.IsLetter(p[0])&&p[1]==':'&&(p[2]=='\\'||p[2]=='/'))yield return p;
        }
    }
    public static string? SteamInstallDirectory(string manifest)
    {
        var match=Regex.Match(manifest,"(?im)^\\s*\"installdir\"\\s+\"([^\"]+)\"");
        string value=match.Success?match.Groups[1].Value:"";
        return value.Length>0&&value!="."&&value!=".."&&value.IndexOfAny(['\\','/',':'])<0?value:null;
    }
    public static IEnumerable<string> GameExecutablePaths(string root)
    {
        foreach(string relative in new[]{
            "r5apex.exe","r5apex_dx12.exe","Game/League of Legends.exe","League of Legends.exe",
            "ShooterGame/Binaries/Win64/VALORANT-Win64-Shipping.exe","live/ShooterGame/Binaries/Win64/VALORANT-Win64-Shipping.exe",
            "game/bin/win64/cs2.exe","bin/win64/cs2.exe","csgo.exe"})
            yield return Path.Combine(root,relative);
    }
}
