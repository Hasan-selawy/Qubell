using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Qubell.Infrastructure.Context;

/// <summary>Stores an enum as uppercase text (<c>PREPARING</c>, <c>ORDER_STATUS_CHANGED</c>).</summary>
internal sealed class EnumTextConverter<T>()
    : ValueConverter<T, string>(value => EnumText<T>.ToText(value), text => EnumText<T>.FromText(text))
    where T : struct, Enum;
