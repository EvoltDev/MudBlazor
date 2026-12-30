// Copyright (c) MudBlazor 2026
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using MudBlazor.Resources;
using MudBlazor.Utilities.Exceptions;

namespace MudBlazor;

/// <summary>
/// Converts the text of a <see cref="MudNumericField{T}"/>, accepting both a comma and a dot as the decimal separator.
/// </summary>
/// <remarks>
/// .NET number parsing ignores group separators wherever they stand, so a decimal typed with the other separator
/// ("12,50" in a field that uses a dot) would otherwise become 1250 without a warning.
/// Text that cannot be read safely is a conversion error.
/// </remarks>
internal sealed class NumericInputConverter<T> : IReversibleConverter<T?, string?>, ICultureAwareConverter
{
    private static readonly bool _isWholeNumber = Type.GetTypeCode(Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T))
        is >= TypeCode.SByte and <= TypeCode.UInt64;

    private readonly DefaultConverter<T> _converter = new();

    public Func<CultureInfo> Culture
    {
        get => _converter.Culture;
        set => _converter.Culture = value;
    }

    public Func<string?> Format
    {
        get => _converter.Format;
        set => _converter.Format = value;
    }

    public string? Convert(T? input) => _converter.Convert(input);

    public T? ConvertBack(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return _converter.ConvertBack(input);
        }

        return _converter.ConvertBack(
            Normalize(input) ?? throw new ConversionException(LanguageResource.Converter_InvalidNumber));
    }

    /// <summary>
    /// Rewrites the separators to the ones of the field's culture, or returns <c>null</c> when the text is ambiguous.
    /// </summary>
    private string? Normalize(string text)
    {
        // Data grid cells pass a null culture, which .NET parsing reads as the current one.
        var numberFormat = NumberFormatInfo.GetInstance(Culture());
        if (numberFormat.NumberDecimalSeparator is not ("," or "."))
        {
            return text;
        }

        // Only the number itself is inspected, so signs and currency symbols from Format stay where they are.
        var start = text.AsSpan().IndexOfAnyInRange('0', '9');
        var end = text.AsSpan().LastIndexOfAnyInRange('0', '9');
        if (start < 0)
        {
            return text;
        }

        if (start > 0 && text[start - 1] is ',' or '.')
        {
            start--;
        }

        if (end < text.Length - 1 && text[end + 1] is ',' or '.')
        {
            end++;
        }

        var number = text[start..(end + 1)];
        if (number.Any(c => !char.IsAsciiDigit(c) && c is not (',' or '.')))
        {
            return text;
        }

        var normalized = NormalizeNumber(number, numberFormat);
        return normalized is null ? null : string.Concat(text.AsSpan(0, start), normalized, text.AsSpan(end + 1));
    }

    private string? NormalizeNumber(string number, NumberFormatInfo numberFormat)
    {
        var decimalSeparator = numberFormat.NumberDecimalSeparator[0];
        var otherSeparator = decimalSeparator == ',' ? '.' : ',';
        var decimalCount = number.Count(c => c == decimalSeparator);
        var otherCount = number.Count(c => c == otherSeparator);

        if (decimalCount + otherCount == 0)
        {
            return number;
        }

        if (decimalCount > 0 && otherCount > 0)
        {
            return NormalizeBothSeparators(number, decimalSeparator, otherSeparator);
        }

        var separator = decimalCount > 0 ? decimalSeparator : otherSeparator;
        var isGrouped = IsGrouped(number, separator);

        if (decimalCount + otherCount > 1)
        {
            return isGrouped ? Remove(number, separator) : null;
        }

        if (isGrouped && (_isWholeNumber || (separator == otherSeparator && IsGroupSeparator(separator, numberFormat))))
        {
            return Remove(number, separator);
        }

        return number.Replace(separator, decimalSeparator);
    }

    private static string? NormalizeBothSeparators(string number, char decimalSeparator, char otherSeparator)
    {
        if (number.LastIndexOf(decimalSeparator) > number.LastIndexOf(otherSeparator))
        {
            // The field's own notation. Groups may be uneven while a formatted value such as "1.234,50" is being edited.
            return number.Count(c => c == decimalSeparator) == 1 ? Remove(number, otherSeparator) : null;
        }

        var integerPart = number[..number.LastIndexOf(otherSeparator)];
        return IsGrouped(integerPart, decimalSeparator)
            ? Remove(number, decimalSeparator).Replace(otherSeparator, decimalSeparator)
            : null;
    }

    /// <summary>
    /// Whether the field reads this separator as a group separator when it is followed by three digits.
    /// </summary>
    /// <remarks>
    /// A field that displays groups has to read them back. Otherwise the user's own decimal separator wins,
    /// because a field without a <c>Culture</c> uses the invariant culture whatever the user's language is.
    /// </remarks>
    private bool IsGroupSeparator(char separator, NumberFormatInfo numberFormat) =>
        numberFormat.NumberGroupSeparator == separator.ToString()
        && (DisplaysGroups(Format())
            || CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator != separator.ToString());

    private static bool DisplaysGroups(string? format) =>
        !string.IsNullOrEmpty(format) && (format[0] is 'N' or 'n' or 'C' or 'c' || format.Contains(','));

    private static bool IsGrouped(string number, char separator)
    {
        var groups = number.Split(separator);
        return groups.Length > 1
            && groups[0].Length is >= 1 and <= 3
            && groups[0][0] != '0'
            && groups.All(group => group.All(char.IsAsciiDigit))
            && groups.Skip(1).All(group => group.Length == 3);
    }

    private static string Remove(string number, char separator) => number.Replace(separator.ToString(), string.Empty);
}
