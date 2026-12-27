using System.Net.Http.Json;
using System.Text.Json;
using Sayarty.Application.Abstractions;

namespace Sayarty.Infrastructure.VoiceAi;

/// <summary>
/// Server-side Gemini Multimodal Audio adapter implementing IMultimodalVoiceProvider.
/// API key stays strictly on the server (Env / Azure Key Vault) — NEVER inside the mobile app!
/// </summary>
public sealed class GeminiVoiceProvider(IHttpClientFactory httpClientFactory, string? apiKey, string model = "gemini-flash-latest")
    : IMultimodalVoiceProvider
{
    private const string IraqiCarTranscriptionInstruction =
        "أنت خبير لهجة عراقية وسوق سيارات العراق. استمع للتسجيل الصوتي باللهجة العراقية واكتب النص العربي بدقة كما نُطق بالضبط دون ترجمة إلى الفصحى. " +
        "انتبه لمصطلحات سوق السيارات العراقي: أكو، ماكو، شدة، شدتين، دفتر، ورقة، أوراق، وارد خليجي، وارد أمريكي، بدون صبغ، دعامية لدعامية، جاملغ، شاصي سليم، مو غركانة، بيها مجال، قفل، مراوس، مونيكا، أوباما، توسان، سبورتج، سانتافي، رقم بغداد، رقم أربيل، رقم شمالي. " +
        "أرجع النص المفرّغ فقط بدون أي شرح إضافي.";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(apiKey);

    public async Task<string> TranscribeIraqiAudioAsync(string audioBase64, string mimeType, CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "Server voice AI key (GEMINI_API_KEY) is not configured yet. Supply transcriptText for local testing or configure GEMINI_API_KEY on the server.");
        }

        string cleanMime = string.IsNullOrWhiteSpace(mimeType) ? "audio/mp4" : mimeType.Split(';')[0].Trim();
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey!)}";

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
                maxOutputTokens = 1024,
                thinkingConfig = new { thinkingBudget = 0 }
            }
        };

        HttpResponseMessage? response = null;
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                var httpClient = httpClientFactory.CreateClient("GeminiApi");
                response = await httpClient.PostAsJsonAsync(url, payload, ct);
                break;
            }
            catch (HttpRequestException) when (attempt == 1)
            {
                await Task.Delay(250, ct);
            }
            catch (IOException) when (attempt == 1)
            {
                await Task.Delay(250, ct);
            }
        }

        if (response is null)
            throw new HttpRequestException($"Gemini STT ({model}) failed to receive an HTTP response.");

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                string errBody = await response.Content.ReadAsStringAsync(ct);
                string snippet = errBody.Length > 260 ? errBody[..260] : errBody;
                throw new HttpRequestException($"Gemini STT ({model}) returned {(int)response.StatusCode}: {snippet}");
            }

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var candidates = doc.RootElement.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
                return string.Empty;

            var parts = candidates[0].GetProperty("content").GetProperty("parts");
            var chunks = new List<string>();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("thought", out var thoughtProp) && thoughtProp.ValueKind == JsonValueKind.True)
                    continue;
                if (part.TryGetProperty("text", out var tProp))
                {
                    var piece = tProp.GetString();
                    if (!string.IsNullOrWhiteSpace(piece))
                        chunks.Add(piece);
                }
            }

            return string.Join(' ', chunks).Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
