using System.Windows.Markup;

namespace IsolateEQ;

[MarkupExtensionReturnType(typeof(string))]
public sealed class TrExtension(string key):MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider)=>L.Get(key);
}
