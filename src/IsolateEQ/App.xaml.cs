using System.Threading;
using System.Windows;

namespace IsolateEQ;
public partial class App : System.Windows.Application
{
    private Mutex? mutex;
    public const string InstanceMutex=@"Local\IsolateEQ.UltraGoat-vitiisss";
    protected override void OnStartup(StartupEventArgs e)
    {
        L.Language=Preferences.Load().Language;
        mutex=new Mutex(true,InstanceMutex,out bool first);
        if(!first)
        {
            MessageBox.Show(L.Bi("Isolate EQ est déjà ouvert. Vérifie la zone de notification.","Isolate EQ is already running. Check the system tray."),"Isolate EQ",MessageBoxButton.OK,MessageBoxImage.Information);
            mutex.Dispose();mutex=null;Shutdown();return;
        }
        base.OnStartup(e);
    }
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if(!e.Cancel&&MainWindow is MainWindow window)window.PrepareSessionEnd();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        if(mutex!=null){mutex.ReleaseMutex();mutex.Dispose();}
        base.OnExit(e);
    }
}
