using NAudio.Wave;

namespace IsolateEQ;

// ISampleProvider must receive a real float[]; NAudio's SampleToWaveProvider
// aliases a byte[] through WaveBuffer, which cannot be the target of Array.Copy.
internal sealed class PlaybackProvider : IWaveProvider
{
    private readonly ISampleProvider source;
    private float[] samples = [];
    public WaveFormat WaveFormat => source.WaveFormat;

    public PlaybackProvider(ISampleProvider source)
    {
        if(source.WaveFormat.Encoding!=WaveFormatEncoding.IeeeFloat || source.WaveFormat.BitsPerSample!=32)
            throw new ArgumentException("32-bit IEEE float source required.",nameof(source));
        this.source=source;
    }

    public int Read(byte[] buffer,int offset,int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if(offset<0 || count<0 || offset>buffer.Length-count) throw new ArgumentOutOfRangeException(nameof(count));
        int bytes=count-count%WaveFormat.BlockAlign;
        if(bytes==0)return 0;
        int requested=bytes/sizeof(float);
        if(samples.Length<requested)samples=new float[requested];
        int read=source.Read(samples,0,requested);
        if(read<0 || read>requested || read%WaveFormat.Channels!=0)
            throw new InvalidOperationException("Invalid sample count from audio source.");
        int written=read*sizeof(float);
        Buffer.BlockCopy(samples,0,buffer,offset,written);
        return written;
    }
}

internal sealed class PlaybackSource(StereoBuffer queue, Equalizer eq,int rate):ISampleProvider
{
    public WaveFormat WaveFormat {get;}=WaveFormat.CreateIeeeFloatWaveFormat(rate,2);
    public int Read(float[] buffer,int offset,int count)
    {
        int even=count&~1;
        queue.Pull(buffer,offset,even);
        eq.Process(buffer,offset,even);
        return even;
    }
}
