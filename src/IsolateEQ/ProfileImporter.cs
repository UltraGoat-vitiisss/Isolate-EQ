using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IsolateEQ;

public sealed record ProfileImportResult(EqSettings Settings,string? Warning);
public static class ProfileImporter
{
    private const string Number=@"[+-]?(?:\d+(?:[.,]\d+)?|[.,]\d+)";
    private static double Num(string value)
    {
        if(!double.TryParse(value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double n)||!double.IsFinite(n))
            throw new FormatException(L.Bi("Nombre invalide : ","Invalid number: ")+value);
        return n;
    }
    public static ProfileImportResult Parse(string input)
    {
        if(string.IsNullOrWhiteSpace(input))throw new FormatException(L.Bi("Colle un profil ou choisis un fichier.","Paste a profile or choose a file."));
        if(input.Length>100_000)throw new FormatException(L.Bi("Profil trop volumineux (100 000 caractères maximum).","Profile too large (100,000 characters maximum)."));
        string text=input.Trim().TrimStart('\uFEFF');
        if(text.StartsWith('{'))
        {
            var p=JsonSerializer.Deserialize<NativeProfile>(text,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})
                ??throw new FormatException(L.Bi("Profil JSON vide.","Empty JSON profile."));
            if(p.Gains==null)throw new FormatException(L.Bi("Le JSON doit avoir 13 Gains.","The JSON must contain 13 Gains."));
            return new(new EqSettings(p.Gains,p.Preamp,p.Enabled??true),null);
        }
        double preamp=0;
        bool seen=false,seenPreamp=false;
        List<(double F,double G,double Q)> filters=[];
        List<(double F,double G)> graphic=[];
        foreach(string original in text.Split('\n'))
        {
            string line=original.Split('#',2)[0].Trim();
            if(line.Length==0)continue;
            var pre=Regex.Match(line,$@"^Preamp\s*:\s*({Number})\s*dB\s*$",RegexOptions.IgnoreCase);
            if(pre.Success){if(seenPreamp)throw new FormatException(L.Bi("Plusieurs lignes Preamp.","Multiple Preamp lines."));preamp=Num(pre.Groups[1].Value);seen=seenPreamp=true;continue;}
            if(line.StartsWith("GraphicEQ:",StringComparison.OrdinalIgnoreCase))
            {
                if(graphic.Count>0)throw new FormatException(L.Bi("Plusieurs lignes GraphicEQ ne sont pas prises en charge.","Multiple GraphicEQ lines are not supported."));
                foreach(var pair in line[(line.IndexOf(':')+1)..].Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
                {
                    var m=Regex.Match(pair,$@"^({Number})\s+({Number})$");
                    if(!m.Success)throw new FormatException(L.Bi("Paire GraphicEQ invalide : ","Invalid GraphicEQ pair: ")+pair);
                    graphic.Add((Num(m.Groups[1].Value),Num(m.Groups[2].Value)));
                }
                if(graphic.Count<2 || graphic.Count>512 || graphic.Any(p=>p.F<1||p.F>24000||Math.Abs(p.G)>60) || graphic.Zip(graphic.Skip(1)).Any(p=>p.First.F>=p.Second.F))
                    throw new FormatException(L.Bi("GraphicEQ : 2 à 512 fréquences croissantes de 1 à 24 000 Hz, gains entre ±60 dB.","GraphicEQ: 2 to 512 ascending frequencies, 1–24,000 Hz, gains within ±60 dB."));
                seen=true;continue;
            }
            if(Regex.IsMatch(line,@"^Filter(?:\s+\d+)?\s*:\s*OFF\b",RegexOptions.IgnoreCase)){seen=true;continue;}
            var filter=Regex.Match(line,$@"^Filter(?:\s+\d+)?\s*:\s*ON\s+PK\s+Fc\s+({Number})\s*Hz\s+Gain\s+({Number})\s*dB\s+Q\s+({Number})\s*$",RegexOptions.IgnoreCase);
            if(filter.Success)
            {
                var f=(F:Num(filter.Groups[1].Value),G:Num(filter.Groups[2].Value),Q:Num(filter.Groups[3].Value));
                if(f.F<1||f.F>=24000||Math.Abs(f.G)>60||f.Q<.05||f.Q>50||filters.Count>=128)throw new FormatException(L.Bi("Filtre PK hors limites.","PK filter outside limits."));
                filters.Add(f);seen=true;continue;
            }
            throw new FormatException(L.Bi("Ligne non prise en charge : ","Unsupported line: ")+line+L.Bi(" (formats: JSON, GraphicEQ, Preamp, Filter ON PK)."," (formats: JSON, GraphicEQ, Preamp, Filter ON PK)."));
        }
        if(!seen)throw new FormatException(L.Bi("Aucun réglage reconnu.","No recognized settings."));
        if(preamp< -24||preamp>0)throw new FormatException(L.Bi("Préampli non représentable : Isolate EQ accepte -24 à 0 dB.","Preamp not representable: Isolate EQ supports -24 to 0 dB."));
        if(graphic.Count>0&&filters.Count>0)throw new FormatException(L.Bi("Le mélange GraphicEQ + filtres PK n’est pas pris en charge.","Mixing GraphicEQ and PK filters is not supported."));
        var centers=EqSettings.Frequencies;
        if(graphic.Count==0 && filters.All(f=>centers.Contains((int)f.F)&&f.F==(int)f.F&&Math.Abs(f.Q-1.4)<1e-6&&Math.Abs(f.G)<=12)
            &&filters.Select(f=>f.F).Distinct().Count()==filters.Count)
        {
            float[] direct=new float[13];
            foreach(var f in filters)direct[Array.IndexOf(centers,(int)f.F)]=(float)f.G;
            return new(new EqSettings(direct,(float)preamp),null);
        }
        double Desired(double freq)
        {
            if(graphic.Count>0)
            {
                if(freq<=graphic[0].F)return graphic[0].G;
                if(freq>=graphic[^1].F)return graphic[^1].G;
                for(int i=1;i<graphic.Count;i++)if(freq<=graphic[i].F)
                {
                    var a=graphic[i-1];var b=graphic[i];
                    return a.G+(b.G-a.G)*Math.Log(freq/a.F)/Math.Log(b.F/a.F);
                }
            }
            return filters.Sum(p=>PeakDb(p.F,p.G,p.Q,freq));
        }
        double[] freqList=Enumerable.Range(0,100).Select(i=>20*Math.Pow(1000,i/99.0)).Concat(centers.Select(f=>(double)f)).ToArray();
        double[] target=freqList.Select(Desired).ToArray();
        // Coordinate descent on the actual 13-band theoretical response (48 kHz).
        var gains=new float[13];
        double[] current=new double[target.Length];
        double[][][] table=centers.Select(fc=>Enumerable.Range(0,241).Select(n=>freqList.Select(f=>PeakDb(fc,(n-120)/10.0,1.4,f)).ToArray()).ToArray()).ToArray();
        for(int pass=0;pass<6;pass++)
        {
            for(int j=0;j<13;j++)
            {
                int old=(int)Math.Round(gains[j]*10)+120;
                int best=old;double errBest=double.PositiveInfinity;
                for(int candidate=0;candidate<=240;candidate++)
                {
                    double err=0;
                    for(int i=0;i<target.Length;i++){double d=current[i]-table[j][old][i]+table[j][candidate][i]-target[i];err+=d*d;}
                    if(err<errBest){errBest=err;best=candidate;}
                }
                for(int i=0;i<target.Length;i++)current[i]+=table[j][best][i]-table[j][old][i];
                gains[j]=(best-120)/10f;
            }
        }
        double rms=Math.Sqrt(current.Zip(target,(a,b)=>(a-b)*(a-b)).Average());
        return new(new EqSettings(gains,(float)preamp),L.Bi($"Conversion approximative vers 13 bandes fixes (Q=1,4, 48 kHz ; écart RMS théorique {rms:0.0} dB).",$"Approximation using 13 fixed bands (Q=1.4, 48 kHz; theoretical RMS error {rms:0.0} dB)."));
    }
    private static double PeakDb(double fc,double gain,double q,double frequency)
    {
        if(gain==0)return 0;
        const double rate=48000;
        double a=Math.Pow(10,gain/40),w=2*Math.PI*fc/rate;
        double alpha=Math.Sin(w)/(2*q), c=-2*Math.Cos(w);
        var z=Complex.FromPolarCoordinates(1,-2*Math.PI*frequency/rate);var z2=z*z;
        return 20*Math.Log10(((1+alpha*a)+c*z+(1-alpha*a)*z2).Magnitude/((1+alpha/a)+c*z+(1-alpha/a)*z2).Magnitude);
    }
    private sealed record NativeProfile(float[]? Gains,float Preamp,bool? Enabled);
}
