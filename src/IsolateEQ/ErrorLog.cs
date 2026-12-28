using System.IO;

namespace IsolateEQ;

internal static class ErrorLog
{
    public static void Write(string stage,Exception exception)
    {
        try
        {
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"IsolateEQ","last-error.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path,$"{DateTimeOffset.Now:O}\nIsolate EQ 0.4 beta.4 – {stage}\n{exception}");
        }
        catch { /* Diagnostics must never break playback. */ }
    }
}
