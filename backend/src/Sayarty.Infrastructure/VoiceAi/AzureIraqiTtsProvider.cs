using System.Security;
using System.Text;
using Sayarty.Application.Abstractions;

namespace Sayarty.Infrastructure.VoiceAi;

/// <summary>
/// Server-side Azure Cognitive Services Speech Neural TTS adapter for authentic Iraqi Arabic voice!
/// Uses Microsoft's native Iraqi Arabic voices: ar-IQ-BasselNeural (Male) or ar-IQ-RanaNeural (Female).
/// Keys live strictly on the server (AZURE_SPEECH_KEY & AZURE_SPEECH_REGION) — never inside the mobile app.
/// </summary>
public sealed class AzureIraqiTtsProvider(
    HttpClient httpClient,
    string? speechKey,
    string? speechRegion,
    string voiceName = "ar-IQ-BasselNeural") : IIraqiVoiceSynthesizer
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(speechKey) && !string.IsNullOrWhiteSpace(speechRegion);

    public async Task<string?> SynthesizeIraqiMp3Base64Async(string iraqiText, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(iraqiText))
            return null;

        string endpoint = $"https://{speechRegion!.Trim()}.tts.speech.microsoft.com/cognitiveservices/v1";
        string safeText = SecurityElement.Escape(iraqiText) ?? iraqiText;
        string ssml =
            $"<speak version='1.0' xml:lang='ar-IQ'>" +
            $"<voice xml:lang='ar-IQ' name='{voiceName}'>{safeText}</voice>" +
            $"</speak>";

        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        req.Headers.Add("Ocp-Apim-Subscription-Key", speechKey);
        req.Headers.Add("X-Microsoft-OutputFormat", "audio-16khz-64kbitrate-mono-mp3");
        req.Headers.Add("User-Agent", "SayartyClosedEngine/1.0");
        req.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");

        using var res = await httpClient.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return null;

        byte[] audioBytes = await res.Content.ReadAsByteArrayAsync(ct);
        return audioBytes.Length > 0 ? Convert.ToBase64String(audioBytes) : null;
    }
}
