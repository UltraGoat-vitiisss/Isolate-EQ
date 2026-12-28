namespace IsolateEQ;

public sealed class EqSettings
{
    public static readonly int[] Frequencies = [31,63,125,250,500,1000,2000,3000,4000,6000,8000,12000,16000];
    public static readonly float[] Example = [-6,-5,-4,-2,2,1,3,4,3,1,1,-1,-2];
    public const float ExamplePreamp = -7.5f;
    private readonly float[] gains;
    public EqSettings(IEnumerable<float> db, float preamp = -6, bool enabled = true)
    {
        gains = db.ToArray();
        if (gains.Length != Frequencies.Length || gains.Any(v => !float.IsFinite(v) || v < -12 || v > 12))
            throw new ArgumentException("13 gains finis entre -12 et +12 dB requis.");
        if (!float.IsFinite(preamp) || preamp < -24 || preamp > 0) throw new ArgumentException("Préampli : -24 à 0 dB.");
        Preamp = preamp;
        Enabled = enabled;
    }
    public float[] Gains => (float[])gains.Clone();
    public float Preamp { get; }
    public bool Enabled { get; }
}

public sealed class Equalizer
{
    private EqSettings requested;
    private EqSettings active;
    private Bank bank;
    private Bank? previous;
    private int fade;
    private readonly int rate;
    private const int FadeFrames = 256;
    private long clipped;
    public Equalizer(int rate, EqSettings settings)
    {
        if (rate < 44100 || rate > 192000) throw new ArgumentException("Fréquence de 44,1 à 192 kHz requise.");
        this.rate = rate;
        requested = active = settings;
        bank = new Bank(rate, settings);
    }
    public long ClippedSamples => Interlocked.Read(ref clipped);
    public void Update(EqSettings settings) => Volatile.Write(ref requested, settings);
    // Stereo interleaved. Called by one audio thread only.
    public void Process(float[] samples, int offset, int count)
    {
        if ((count & 1) != 0) throw new ArgumentException("Trames stéréo incomplètes.");
        var next = Volatile.Read(ref requested);
        if (fade == 0 && !ReferenceEquals(next, active))
        {
            previous = bank;
            active = next;
            bank = new Bank(rate, active);
            fade = FadeFrames;
        }
        long clip = 0;
        for (int i = offset; i < offset + count; i += 2)
        {
            double l = bank.Tick(samples[i], 0), r = bank.Tick(samples[i+1], 1);
            if (fade > 0 && previous != null)
            {
                double a = 1.0 - (double)fade / FadeFrames;
                l = (1-a)*previous.Tick(samples[i],0)+a*l;
                r = (1-a)*previous.Tick(samples[i+1],1)+a*r;
                if (--fade == 0) previous = null;
            }
            samples[i] = Protect(l,ref clip); samples[i+1] = Protect(r,ref clip);
        }
        if (clip > 0) Interlocked.Add(ref clipped,clip);
    }
    private static float Protect(double v, ref long clip)
    {
        if (!double.IsFinite(v)) { clip++; return 0; }
        if (Math.Abs(v)>1) clip++;
        return (float)Math.Clamp(v,-1,1);
    }
    private sealed class Bank
    {
        private readonly Biquad[,] filters = new Biquad[2,13];
        private readonly bool enabled;
        private readonly double gain;
        public Bank(int rate, EqSettings settings)
        {
            enabled = settings.Enabled;
            gain = Math.Pow(10,settings.Preamp/20.0);
            float[] gains = settings.Gains;
            for (int c=0;c<2;c++)
                for(int i=0;i<13;i++)
                    filters[c,i] = new Biquad(rate,EqSettings.Frequencies[i],gains[i]);
        }
        public double Tick(double sample,int channel)
        {
            if (!double.IsFinite(sample)) return 0;
            if (!enabled) return sample;
            double v=sample*gain;
            for(int i=0;i<13;i++) v=filters[channel,i].Tick(v);
            return v;
        }
    }
    // RBJ peaking EQ, Q=1.4. Separate filter state for L/R.
    private sealed class Biquad
    {
        private readonly double b0,b1,b2,a1,a2;
        private double z1,z2;
        public Biquad(int rate,double freq,double db)
        {
            double a=Math.Pow(10,db/40), w=2*Math.PI*freq/rate;
            double alpha=Math.Sin(w)/(2*1.4), cos=Math.Cos(w), a0=1+alpha/a;
            b0=(1+alpha*a)/a0; b1=-2*cos/a0; b2=(1-alpha*a)/a0;
            a1=-2*cos/a0; a2=(1-alpha/a)/a0;
        }
        public double Tick(double x)
        {
            double y=b0*x+z1;
            z1=b1*x-a1*y+z2; z2=b2*x-a2*y;
            if(Math.Abs(z1)<1e-25) z1=0;
            if(Math.Abs(z2)<1e-25) z2=0;
            return y;
        }
    }
}
