using System.IO;
using System.Text.Json;

namespace IsolateEQ;

public sealed record EqProfile(Guid Id,string Name,string ProcessName,float[] Gains,float Preamp,bool Enabled)
{
    public EqSettings Settings()=>new(Gains,Preamp,Enabled);
    public override string ToString()=>string.IsNullOrEmpty(ProcessName)?Name:$"{Name}  ·  {ProcessName}.exe";
    public static EqProfile Create(string name,string process,EqSettings eq,Guid? id=null)
    {
        name=name.Trim();
        if(name.Length is <1 or >80)throw new ArgumentException(L.Bi("Nom du profil : 1 à 80 caractères.","Profile name: 1 to 80 characters."));
        process=NormalizeProcess(process);
        return new(id??Guid.NewGuid(),name,process,eq.Gains,eq.Preamp,eq.Enabled);
    }
    public static string NormalizeProcess(string? process)
    {
        string p=(process??"").Trim().Trim('"');
        p=p.Replace('\\','/');
        if(p.Contains('/'))p=p[(p.LastIndexOf('/')+1)..];
        if(p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))p=p[..^4];
        if(p.Length>150 || p.Any(c=>char.IsControl(c)||"<>:\"|?*".Contains(c)))throw new ArgumentException(L.Bi("Nom du processus invalide.","Invalid process name."));
        return p;
    }
}

public sealed class ProfileLibrary(string file)
{
    private static readonly JsonSerializerOptions JsonOptions=new(){WriteIndented=true,PropertyNameCaseInsensitive=true};
    public static string DefaultDirectory=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"IsolateEQ");
    public IReadOnlyList<EqProfile> Load(string? legacyFile=null)
    {
        if(File.Exists(file))
        {
            var data=JsonSerializer.Deserialize<List<EqProfile>>(File.ReadAllText(file),JsonOptions)??throw new InvalidDataException(L.Bi("Bibliothèque vide.","Empty profile library."));
            return Validate(data);
        }
        if(legacyFile!=null && File.Exists(legacyFile))
        {
            var parsed=ProfileImporter.Parse(File.ReadAllText(legacyFile));
            var migrated=new[]{EqProfile.Create(L.Bi("Profil précédent","Previous profile"),"",parsed.Settings)};
            Save(migrated); // Never touches the original single-profile file.
            return migrated;
        }
        return [];
    }
    public void Save(IEnumerable<EqProfile> profiles)
    {
        var safe=Validate(profiles);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            File.WriteAllText(temporary,JsonSerializer.Serialize(safe,JsonOptions));
            File.Move(temporary,file,true);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    public static IReadOnlyList<EqProfile> Validate(IEnumerable<EqProfile> entries)
    {
        List<EqProfile> result=[];
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var apps=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ids=new HashSet<Guid>();
        foreach(var p in entries)
        {
            if(p==null || p.Id==Guid.Empty || !ids.Add(p.Id))throw new InvalidDataException(L.Bi("Identifiant de profil invalide ou dupliqué.","Invalid or duplicate profile ID."));
            var normalized=EqProfile.Create(p.Name??"",p.ProcessName??"",p.Settings(),p.Id);
            if(!names.Add(normalized.Name))throw new InvalidDataException(L.Bi($"Le nom « {normalized.Name} » existe déjà.",$"The name “{normalized.Name}” already exists."));
            if(normalized.ProcessName.Length>0 && !apps.Add(normalized.ProcessName))throw new InvalidDataException(L.Bi($"Un profil est déjà associé à {normalized.ProcessName}.exe.",$"A profile is already assigned to {normalized.ProcessName}.exe."));
            result.Add(normalized);
        }
        return result;
    }
    public static EqProfile? Resolve(IEnumerable<EqProfile> profiles,IEnumerable<string> activeProcesses)
    {
        var names=activeProcesses.Select(EqProfile.NormalizeProcess).Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(names.Length!=1)return null;
        return profiles.SingleOrDefault(p=>p.ProcessName.Length>0 && p.ProcessName.Equals(names[0],StringComparison.OrdinalIgnoreCase));
    }
}
