using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Sayarty.Application.Abstractions;

namespace Sayarty.Infrastructure.VoiceAi;

/// <summary>
/// Server-side Azure Speech Neural TTS adapter for Iraqi Arabic (ar-IQ-BasselNeural / ar-IQ-RanaNeural).
/// Converts numeric years/amounts and key Iraqi words into phonetic Baghdadi pronunciation
/// so Azure does not slip into Modern Standard Arabic ("ألفان وعشرون") when reading numbers!
/// </summary>
public sealed partial class AzureIraqiTtsProvider(
    HttpClient httpClient,
    string? speechKey,
    string? speechRegion,
    string voiceName = "ar-IQ-BasselNeural") : IIraqiVoiceSynthesizer
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(speechKey) && !string.IsNullOrWhiteSpace(speechRegion);

    public async Task<SynthesizedAudio?> SynthesizeIraqiAudioAsync(string iraqiText, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(iraqiText))
            return null;

        string phoneticIraqi = ConvertToBaghdadiPhonetics(iraqiText);
        string endpoint = $"https://{speechRegion!.Trim()}.tts.speech.microsoft.com/cognitiveservices/v1";
        string safeText = SecurityElement.Escape(phoneticIraqi) ?? phoneticIraqi;

        string ssml =
            $"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='ar-IQ'>" +
            $"<voice xml:lang='ar-IQ' name='{voiceName}'>" +
            $"<prosody rate='+4%' pitch='-1%'>{safeText}</prosody>" +
            $"</voice></speak>";

        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        req.Headers.Add("Ocp-Apim-Subscription-Key", speechKey);
        req.Headers.Add("X-Microsoft-OutputFormat", "audio-16khz-64kbitrate-mono-mp3");
        req.Headers.Add("User-Agent", "SayartyClosedEngine/1.0");
        req.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");

        using var res = await httpClient.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return null;

        byte[] audioBytes = await res.Content.ReadAsByteArrayAsync(ct);
        return audioBytes.Length > 0
            ? new SynthesizedAudio(Convert.ToBase64String(audioBytes), "audio/mpeg", "Azure Iraqi (Bassel)")
            : null;
    }

    /// <summary>
    /// Tunes text for authentic Baghdadi pronunciation:
    /// - Replaces raw Western digits with colloquial Iraqi spoken numbers (avoids formal "ألفان وعشرون")
    /// - Uses Iraqi "گ" (hard G) and colloquial vowel hints where Arabic orthography is ambiguous
    /// </summary>
    private static string ConvertToBaghdadiPhonetics(string input)
    {
        string text = input;

        // 1. Model years in natural spoken Iraqi (2018–2026)
        text = text
            .Replace("2018", "ألفين وْثْمُنْطَعَش")
            .Replace("2019", "ألفين وْتْسَعْطَعَش")
            .Replace("2020", "ألفين وْعِشْرين")
            .Replace("2021", "ألفين وْواحِد وْعِشْرين")
            .Replace("2022", "ألفين وْثْنين وْعِشْرين")
            .Replace("2023", "ألفين وْثْلاثَة وْعِشْرين")
            .Replace("2024", "ألفين وْأَرْبَعَة وْعِشْرين")
            .Replace("2025", "ألفين وْخَمْسَة وْعِشْرين")
            .Replace("2026", "ألفين وْسِتَّة وْعِشْرين");

        // 2. Spoken Iraqi Shaddat & Waraqa numbers so Bassel never switches into formal MSA grammar
        text = ShaddaCountRegex().Replace(text, m => int.Parse(m.Groups[1].Value) switch
        {
            3 => "تْلَث شدّات",
            4 => "أَرْبَع شدّات",
            5 => "خَمِس شدّات",
            6 => "سِت شدّات",
            7 => "سَبِع شدّات",
            8 => "ثْمَن شدّات",
            9 => "تِسِع شدّات",
            10 => "عَشِر شدّات",
            _ => m.Value
        });

        text = WaraqaCountRegex().Replace(text, m =>
        {
            int n = int.Parse(m.Groups[1].Value);
            return $"{IraqiNumberWords(n)} وَرْقَة";
        });

        // 3. Baghdadi colloquial vowel & consonant hints
        text = text
            .Replace("أي أكو وتدلل خوية", "إي أَكو تِدَلَّل خويَة")
            .Replace("أي أكو وتدلل", "إي أَكو تِدَلَّل")
            .Replace("لكيتلك", "لِگيتْلَك")
            .Replace("كولّي", "گولّي")
            .Replace("لقطة", "لَگْطَة")
            .Replace("كلش نظيفة", "كُلِّش نَظيفَة")
            .Replace("بدون صبغ", "بِدون صُبُغ")
            .Replace("هسه", "هَسَّه")
            .Replace("بلكي تعجبك", "بَلْكي تِعِجْبَك")
            .Replace("ماكو", "ماكو")
            .Replace("أكو", "أَكو");

        return text;
    }

    private static string IraqiNumberWords(int n)
    {
        if (n <= 0 || n >= 100) return n.ToString();
        string[] ones = ["", "واحِد", "ثْنين", "تْلاثَة", "أَرْبَعَة", "خَمْسَة", "سِتَّة", "سَبْعَة", "ثْمانْيَة", "تِسْعَة"];
        string[] teens = ["عَشْرَة", "إحْدَعَش", "ثْنَعَش", "تْلَطَّعَش", "أَرْبَعْطَعَش", "خْمُسْطَعَش", "سِطَّعَش", "سْبَعْطَعَش", "ثْمُنْطَعَش", "تْسَعْطَعَش"];
        string[] tens = ["", "عَشْرَة", "عِشْرين", "ثْلاثين", "أَرْبَعين", "خَمْسين", "سِتّين", "سَبْعين", "ثْمانين", "تِسْعين"];

        if (n < 10) return ones[n];
        if (n < 20) return teens[n - 10];
        int o = n % 10;
        int t = n / 10;
        return o == 0 ? tens[t] : $"{ones[o]} وْ{tens[t]}";
    }

    [GeneratedRegex(@"\b([3-9]|10)\s+شدات\b")]
    private static partial Regex ShaddaCountRegex();

    [GeneratedRegex(@"\b(\d{1,2})\s+ورقة\b")]
    private static partial Regex WaraqaCountRegex();
}
