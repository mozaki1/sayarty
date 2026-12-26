using System.Net.Http.Json;
using System.Text.Json;

namespace Sayarty.Core.Services;

public interface IMultimodalVoiceProvider
{
    Task<string> TranscribeIraqiAudioAsync(string audioBase64, string mimeType, CancellationToken ct = default);
}

/// <summary>
/// Server-side Gemini Multimodal Audio transcription provider tuned for Iraqi Arabic automotive dialect.
/// API key lives strictly in server environment / Azure Key Vault — NEVER inside the mobile app!
/// </summary>
public sealed class GeminiVoiceProvider(HttpClient httpClient, string? apiKey, string model = "gemini-2.5-flash")
    : IMultimodalVoiceProvider
{
    private const string IraqiCarTranscriptionInstruction =
        "أنت خبير لهجة عراقية وسوق سيارات العراق. استمع للتسجيل الصوتي باللهجة العراقية واكتب النص العربي بدقة كما نُطق بالضبط دون ترجمة إلى الفصحى. " +
        "انتبه لمصطلحات سوق السيارات العراقي: أكو، ماكو، شدة، شدتين، دفتر، ورقة، أوراق، وارد خليجي، وارد أمريكي، بدون صبغ، دعامية لدعامية، جاملغ، شاصي سليم، مو غركانة، بيها مجال، قفل، مراوس، مونيكا، أوباما، توسان، سبورتج، سانتافي، رقم بغداد، رقم أربيل، رقم شمالي. " +
        "أرجع النص المفرّغ فقط بدون أي شرح إضافي.";

    public async Task<string> TranscribeIraqiAudioAsync(string audioBase64, string mimeType, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Server voice AI key (GEMINI_API_KEY) is not configured yet. Supply transcriptText for local testing or configure GEMINI_API_KEY on the server.");
        }

        string cleanMime = string.IsNullOrWhiteSpace(mimeType) ? "audio/mp4" : mimeType;
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = IraqiCarTranscriptionInstruction },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = cleanMime,
                                data = audioBase64
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.0,
                maxOutputTokens = 256
            }
        };

        using var response = await httpClient.PostAsJsonAsync(url, payload, ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return (text ?? string.Empty).Trim();
    }
}
