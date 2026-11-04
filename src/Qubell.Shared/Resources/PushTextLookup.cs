using System.Globalization;
using System.Resources;

namespace Qubell.Shared.Resources;

public static class PushTextLookup
{
    private static readonly ResourceManager Manager = new("Qubell.Shared.Resources.PushTexts", typeof(PushTextLookup).Assembly);

    public static string OrderReadyBody(string language, int orderNumber)
    {
        var culture = string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.GetCultureInfo("ar")
            : CultureInfo.GetCultureInfo("en");
        var template = Manager.GetString("OrderReadyBody", culture) ?? Manager.GetString("OrderReadyBody", CultureInfo.GetCultureInfo("en"))!;
        return string.Format(culture, template, orderNumber);
    }
}
