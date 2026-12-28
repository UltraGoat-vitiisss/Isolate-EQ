using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.Buffers.Binary;

namespace IsolateEQ;

internal sealed class AudioEngine : IDisposable
{
    private WasapiCapture? capture;
    private WasapiOut? output;
    private float[] conversion = [];
    private StereoBuffer? queue;
    private Equalizer? eq;
    private WaveFormat? format;
    private bool ieee;
    private int bits;
    private volatile bool stopping;
    private float peak;
    private long capturedFrames;
    public event Action<string>? Fault;
    public int CaptureRate => format?.SampleRate ?? 0;
    public int BufferedMs => CaptureRate==0 ? 0 : (queue?.Frames ?? 0)*1000/CaptureRate;
    public long Dropped => queue?.DroppedFrames ?? 0;
    public long Missing => queue?.MissingFrames ?? 0;
    public long Clipped => eq?.ClippedSamples ?? 0;
    public long Captured => Interlocked.Read(ref capturedFrames);
    public float Peak => Volatile.Read(ref peak);

    public void Start(MMDevice input, MMDevice destination, int latencyMs, EqSettings settings)
    {
        if (input.ID == destination.ID) throw new InvalidOperationException("Entrée et sortie identiques.");
        if (!IsCable(input.FriendlyName) || IsCable(destination.FriendlyName))
            throw new InvalidOperationException("Entrée VB-CABLE et sortie physique requises.");
        try
        {
            capture=new WasapiCapture(input,true,latencyMs);
            format=capture.WaveFormat;
            var target=destination.AudioClient.MixFormat;
            if(format.Channels!=2 || target.Channels!=2)
                throw new InvalidOperationException("Configure les deux périphériques en stéréo (2 canaux).");
            bits=format.BitsPerSample;
            var encoding=format.Encoding;
            if(format is WaveFormatExtensible ext)
            {
                if(ext.SubFormat==new Guid("00000003-0000-0010-8000-00aa00389b71")) encoding=WaveFormatEncoding.IeeeFloat;
                else if(ext.SubFormat==new Guid("00000001-0000-0010-8000-00aa00389b71")) encoding=WaveFormatEncoding.Pcm;
            }
            ieee=encoding==WaveFormatEncoding.IeeeFloat;
            if(!(ieee && bits==32) && !(encoding==WaveFormatEncoding.Pcm && bits is 16 or 24 or 32))
                throw new NotSupportedException($"Format non pris en charge : {format}");
            queue=new StereoBuffer(format.SampleRate*Math.Max(80,latencyMs*3)/1000);
            eq=new Equalizer(format.SampleRate,settings);
            ISampleProvider provider=new PlaybackSource(queue,eq,format.SampleRate);
            if(target.SampleRate!=format.SampleRate) provider=new WdlResamplingSampleProvider(provider,target.SampleRate);
            output=new WasapiOut(destination,AudioClientShareMode.Shared,true,latencyMs);
            output.Init(new PlaybackProvider(provider));
            capture.DataAvailable+=OnData;
            capture.RecordingStopped+=(_,e)=>ReportFault("Capture",e.Exception,"Capture arrêtée.");
            output.PlaybackStopped+=(_,e)=>ReportFault("Lecture",e.Exception,"Lecture arrêtée.");
            capture.StartRecording();
            output.Play();
        }
        catch { Dispose(); throw; }
    }
    public static bool IsCable(string name)=>name.Contains("CABLE",StringComparison.OrdinalIgnoreCase) && name.Contains("VB-Audio",StringComparison.OrdinalIgnoreCase);
    public void Update(EqSettings settings)=>eq?.Update(settings);
    private void OnData(object? sender,WaveInEventArgs e)
    {
        if(stopping || format==null || queue==null) return;
        try
        {
            int bytes=bits/8;
            int samples=(e.BytesRecorded/format.BlockAlign)*2;
            if(conversion.Length<samples) conversion=new float[samples];
            float max=0;
            for(int i=0,p=0;i<samples;i++,p+=bytes)
            {
                var b=e.Buffer.AsSpan(p,bytes);
                float v;
                if(ieee) v=BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(b));
                else if(bits==16) v=BinaryPrimitives.ReadInt16LittleEndian(b)/32768f;
                else if(bits==24) v=((b[0]|b[1]<<8|b[2]<<16)<<8>>8)/8388608f;
                else v=BinaryPrimitives.ReadInt32LittleEndian(b)/2147483648f;
                conversion[i]=float.IsFinite(v)?v:0;
                max=Math.Max(max,Math.Abs(conversion[i]));
            }
            Volatile.Write(ref peak,max);
            queue.Push(conversion,samples);
            Interlocked.Add(ref capturedFrames,samples/2);
        }
        catch(Exception ex){ReportFault("Conversion de capture",ex,"Capture arrêtée.");}
    }
    public void Dispose()
    {
        stopping=true;
        if(capture!=null){try{capture.StopRecording();}catch{} try{capture.Dispose();}catch{} capture=null;}
        if(output!=null){try{output.Stop();}catch{} try{output.Dispose();}catch{} output=null;}
    }
    private void ReportFault(string stage,Exception? ex,string fallback)
    {
        if(stopping)return;
        if(ex!=null)ErrorLog.Write(stage,ex);
        else ErrorLog.Write(stage,new InvalidOperationException(fallback));
        Fault?.Invoke(ex?.Message??fallback);
    }
}
