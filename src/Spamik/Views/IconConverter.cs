using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;
using Spamik.Services;

namespace Spamik.Views;

/// <summary>Converts the name of a DevExpress library icon to an image.</summary>
[MarkupExtensionReturnType(typeof(IValueConverter))]
internal sealed class IconConverter : MarkupExtension, IValueConverter
{
    public override object ProvideValue(IServiceProvider serviceProvider) => this;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string name ? Icons.Get(name) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
