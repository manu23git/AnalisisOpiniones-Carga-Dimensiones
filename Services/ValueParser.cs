using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace AnalisisOpiniones.Services;

public static partial class ValueParser
{
    public static string RequiredText(string? value, string field, int maxLength)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
            throw new RowValidationException(field, value, "El campo es obligatorio.");
        if (normalized.Length > maxLength)
            throw new RowValidationException(field, value, $"Excede la longitud máxima de {maxLength} caracteres.");
        return normalized;
    }

    public static string? OptionalText(string? value, string field, int maxLength)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
            return null;
        if (normalized.Length > maxLength)
            throw new RowValidationException(field, value, $"Excede la longitud máxima de {maxLength} caracteres.");
        return normalized;
    }

    public static int RequiredExternalId(string? value, string field)
    {
        var normalized = RequiredText(value, field, 50);
        var match = ExternalIdRegex().Match(normalized);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result <= 0)
        {
            throw new RowValidationException(
                field,
                value,
                "Debe ser un entero positivo o una clave con prefijo (por ejemplo C007 o P016).");
        }

        return result;
    }

    public static int? OptionalExternalId(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return RequiredExternalId(value, field);
    }

    public static DateOnly RequiredDate(string? value, string field)
    {
        var normalized = RequiredText(value, field, 10);
        if (!DateOnly.TryParseExact(normalized, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new RowValidationException(field, value, "La fecha debe tener formato ISO yyyy-MM-dd.");
        if (date > DateOnly.FromDateTime(DateTime.UtcNow.Date))
            throw new RowValidationException(field, value, "La fecha no puede estar en el futuro.");
        return date;
    }

    public static byte? OptionalScore(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!byte.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var score) || score is < 1 or > 5)
            throw new RowValidationException(field, value, "Debe ser un número entero entre 1 y 5.");
        return score;
    }

    public static string? OptionalEmail(string? value, string field)
    {
        var email = OptionalText(value, field, 255);
        if (email is null)
            return null;

        try
        {
            var parsed = new MailAddress(email);
            if (!string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase))
                throw new FormatException();
            return email.ToLowerInvariant();
        }
        catch (FormatException)
        {
            throw new RowValidationException(field, value, "No contiene un correo electrónico válido.");
        }
    }

    public static void ValidateClassification(string? classification, byte? score)
    {
        if (classification is null || score is null)
            return;

        var expected = score switch
        {
            <= 2 => "Negativa",
            3 => "Neutra",
            _ => "Positiva"
        };

        if (!string.Equals(classification, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new RowValidationException(
                "Clasificación",
                classification,
                $"No coincide con el puntaje {score}; se esperaba '{expected}'.");
        }
    }

    [GeneratedRegex("^[A-Za-z]*0*([0-9]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex ExternalIdRegex();
}

public sealed class RowValidationException(string field, string? value, string message) : Exception(message)
{
    public string Field { get; } = field;
    public string? Value { get; } = value;
}
