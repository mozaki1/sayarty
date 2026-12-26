using System.Text;
using System.Text.RegularExpressions;
using Sayarty.Domain.Enums;

namespace Sayarty.Domain.ValueObjects;

public sealed record ModelDefinition(
    string MakeKey,
    string MakeAr,
    string MakeEn,
    string ModelKey,
    string ModelAr,
    string ModelEn,
    BodyType DefaultBodyType,
    string[] IraqiAliases
);

public sealed record ColorDefinition(string Key, string Ar, string En, string[] Aliases);

public sealed record PlateDefinition(string Key, string Ar, string En, string[] Aliases);

public static partial class ArabicTextNormalizer
{
    public static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (char ch in input.ToLowerInvariant())
        {
            if ((ch >= '\u064B' && ch <= '\u065F') || ch == '\u0640')
                continue;

            char mapped = ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                '٠' => '0',
                '١' => '1',
                '٢' => '2',
                '٣' => '3',
                '٤' => '4',
                '٥' => '5',
                '٦' => '6',
                '٧' => '7',
                '٨' => '8',
                '٩' => '9',
                '،' or '؟' or '«' or '»' or '"' or '\'' or '!' => ' ',
                _ => ch
            };
            sb.Append(mapped);
        }

        return MultiWhitespaceRegex().Replace(sb.ToString(), " ").Trim();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();
}
