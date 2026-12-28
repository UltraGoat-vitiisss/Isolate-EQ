namespace IsolateEQ;

// Bounded buffer: never builds up seconds of delay. All counts are stereo frames.
public sealed class StereoBuffer
{
    private readonly float[] data;
    private readonly object gate = new();
    private int read, write, used;
    private long dropped, missing;
    public StereoBuffer(int capacityFrames) => data = new float[capacityFrames*2];
    public int Frames { get { lock(gate) return used/2; } }
    public long DroppedFrames { get { lock(gate) return dropped; } }
    public long MissingFrames { get { lock(gate) return missing; } }
    public void Push(float[] source,int count)
    {
        if((count&1)!=0 || count<0 || count>source.Length) throw new ArgumentException();
        lock(gate)
        {
            int start=0;
            if(count>data.Length) { start=count-data.Length; dropped+=start/2; count=data.Length; }
            int excess=Math.Max(0,used+count-data.Length);
            if(excess>0){read=(read+excess)%data.Length;used-=excess;dropped+=excess/2;}
            int first=Math.Min(count,data.Length-write);
            Array.Copy(source,start,data,write,first);
            Array.Copy(source,start+first,data,0,count-first);
            write=(write+count)%data.Length;used+=count;
        }
    }
    public void Pull(float[] target,int offset,int count)
    {
        if((count&1)!=0 || count<0) throw new ArgumentException();
        lock(gate)
        {
            int take=Math.Min(count,used);
            int first=Math.Min(take,data.Length-read);
            Array.Copy(data,read,target,offset,first);
            Array.Copy(data,0,target,offset+first,take-first);
            Array.Clear(target,offset+take,count-take);
            read=(read+take)%data.Length;used-=take;missing+=(count-take)/2;
        }
    }
}
