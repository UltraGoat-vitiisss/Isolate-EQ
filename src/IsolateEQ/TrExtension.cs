using System.Windows.Data;
using System.Windows.Markup;

namespace IsolateEQ;

[MarkupExtensionReturnType(typeof(object))]
public sealed class TrExtension(string key):MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider)=>
        new Binding($"[{key}]"){Source=L.Text,Mode=BindingMode.OneWay}.ProvideValue(serviceProvider);
}
