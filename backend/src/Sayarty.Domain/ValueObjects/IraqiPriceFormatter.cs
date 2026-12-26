namespace Sayarty.Domain.ValueObjects;

public static class IraqiPriceFormatter
{
    public static string ToIraqiArabic(int priceUsd)
    {
        if (priceUsd <= 0) return "غير محدد";
        int shadda = priceUsd / 10000;
        int waraqa = (priceUsd % 10000) / 100;

        if (shadda == 0)
        {
            return waraqa switch
            {
                1 => "ورقة وحدة",
                2 => "ورقتين",
                _ => $"{waraqa} ورقة"
            };
        }

        string shaddaPart = shadda switch
        {
            1 => "شدة",
            2 => "شدتين",
            >= 3 and <= 10 => $"{shadda} شدات",
            _ => $"{shadda} شدة"
        };

        if (waraqa == 0) return shaddaPart;
        if (waraqa == 50) return $"{shaddaPart} ونص";

        return $"{shaddaPart} و {waraqa} ورقة";
    }

    public static string ToIraqiEnglish(int priceUsd)
    {
        if (priceUsd <= 0) return "N/A";
        int shadda = priceUsd / 10000;
        int waraqa = (priceUsd % 10000) / 100;
        if (shadda == 0) return $"{waraqa} Waraqa";
        if (waraqa == 0) return $"{shadda} Shadda";
        return $"{shadda} Shadda + {waraqa} Waraqa";
    }
}
