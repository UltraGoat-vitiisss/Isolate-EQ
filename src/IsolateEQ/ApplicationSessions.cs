using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Diagnostics;

namespace IsolateEQ;

internal sealed record SessionScan(string[] Processes,LocalizedText? Problem=null);
internal static class ApplicationSessions
{
    // One virtual endpoint pair; do not infer a process from other output devices.
    public static SessionScan Scan(string captureId)
    {
        using var e=new MMDeviceEnumerator();
        List<string> cableCapture=[], cableRender=[], auxiliaryRender=[];
        foreach(var flow in new[]{DataFlow.Capture,DataFlow.Render})
        {
            foreach(var d in e.EnumerateAudioEndPoints(flow,DeviceState.Active))
            {
                using(d)if(AudioEngine.IsCable(d.FriendlyName))
                {
                    if(flow==DataFlow.Capture)cableCapture.Add(d.ID);
                    else if(CableEndpointRules.IsAuxiliary16Channel(d.FriendlyName))auxiliaryRender.Add(d.ID);
                    else cableRender.Add(d.ID);
                }
            }
        }
        if(cableCapture.Count!=1 || cableRender.Count!=1 || auxiliaryRender.Count>1 || cableCapture[0]!=captureId)
            return new([], new LocalizedText("Auto indisponible : plusieurs câbles ou câble déconnecté.","Auto unavailable: multiple cables or cable disconnected."));
        foreach(string id in auxiliaryRender)
        {
            using var auxiliary=e.GetDevice(id);
            var am=auxiliary.AudioSessionManager;
            am.RefreshSessions();
            var active=am.Sessions;
            for(int i=0;i<active.Count;i++)
            {
                using var session=active[i];
                if(session.State==AudioSessionState.AudioSessionStateActive)
                    return new([],new LocalizedText("Auto en pause : audio sur CABLE In 16 Ch. Utilise CABLE Input.","Auto paused: audio on CABLE In 16 Ch. Use CABLE Input."));
            }
        }
        using var cable=e.GetDevice(cableRender[0]);
        var manager=cable.AudioSessionManager;
        manager.RefreshSessions();
        var sessions=manager.Sessions;
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<sessions.Count;i++)
        {
            using var session=sessions[i];
            if(session.State!=AudioSessionState.AudioSessionStateActive)continue;
            if(session.IsSystemSoundsSession || session.GetProcessID==0)return new([], new LocalizedText("Auto en pause : sons système sur le câble.","Auto paused: system sounds on the cable."));
            try
            {
                using var process=Process.GetProcessById((int)session.GetProcessID);
                names.Add(process.ProcessName);
            }
            catch {return new([], new LocalizedText("Auto en pause : processus audio non identifié.","Auto paused: unidentified audio process."));}
        }
        return new(names.ToArray());
    }
}
