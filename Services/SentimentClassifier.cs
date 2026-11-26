using System.Globalization;
using System.Text;

namespace AnalisisOpiniones.Services;

public static class SentimentClassifier
{
    private static readonly string[] NegativeTerms =
    [
        "mala calidad", "pesima", "no cumple", "no funciona",
        "danado", "decepcionado", "insatisfecho", "se rompio", "envio tardio"
    ];

    private static readonly string[] PositiveTerms =
    [
        "excelente", "muy satisfecho", "lo recomiendo", "muy contento",
        "me encanta", "funciona perfecto", "calidad-precio", "cumple su funcion",
        "calidad superior"
    ];

    public static string FromScore(byte? score) => score switch
    {
        <= 2 => "Negativa",
        3 => "Neutra",
        >= 4 => "Positiva",
        _ => "No clasificada"
    };

    public static string FromSocialComment(string comment)
    {
        var normalized = Normalize(comment);
        if (NegativeTerms.Any(normalized.Contains))
            return "Negativa";
        if (PositiveTerms.Any(normalized.Contains))
            return "Positiva";
        return "Neutra";
    }

    private static string Normalize(string value)
    {
        var decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
