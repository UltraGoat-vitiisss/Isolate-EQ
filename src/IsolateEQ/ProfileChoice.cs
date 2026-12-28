using System.ComponentModel;

namespace IsolateEQ;

// ComboBox selection caches item identity. A record would hash its mutable
// PropertyChanged delegate, which changes when WPF attaches/detaches bindings.
// Keep reference identity and let only the displayed label change.
public sealed class ProfileChoice(EqProfile? profile) : INotifyPropertyChanged
{
    public EqProfile? Profile {get;}=profile;
    public string Label=>Profile?.ToString()??L.Get("T065");
    public event PropertyChangedEventHandler? PropertyChanged;
    public void RefreshLanguage()=>PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(nameof(Label)));
    public override string ToString()=>Label;
}
