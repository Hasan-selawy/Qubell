using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Context;

/// <summary>Stores <see cref="Language"/> as <c>ar</c> or <c>en</c>.</summary>
internal sealed class LanguageConverter()
    : ValueConverter<Language, string>(
        value => value == Language.Ar ? "ar" : "en",
        text => text == "ar" ? Language.Ar : Language.En);
