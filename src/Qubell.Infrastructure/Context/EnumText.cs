using System.Text;

namespace Qubell.Infrastructure.Context;

/// <summary>Enum values are stored as readable text: <c>OrderStatusChanged</c> becomes <c>ORDER_STATUS_CHANGED</c>.</summary>
internal static class EnumText<T>
    where T : struct, Enum
{
    private static readonly Dictionary<T, string> ToDb = Enum.GetValues<T>().ToDictionary(value => value, Format);
    private static readonly Dictionary<string, T> FromDb = ToDb.ToDictionary(pair => pair.Value, pair => pair.Key);

    public static string ToText(T value) => ToDb[value];

    public static T FromText(string text) => FromDb[text];

    private static string Format(T value)
    {
        var name = value.ToString();
        var text = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]))
            {
                text.Append('_');
            }

            text.Append(char.ToUpperInvariant(name[i]));
        }

        return text.ToString();
    }
}
