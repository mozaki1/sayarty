using System.Buffers.Binary;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Sayarty.Application.Abstractions;

namespace Sayarty.Infrastructure.VoiceAi;

/// <summary>
/// Server-side Gemini Native Iraqi Dialect TTS adapter (gemini-3.8-flash-tts).
/// Directs the model to speak in warm, natural colloquial Baghdadi Iraqi street accent — never formal MSA!
/// API key stays strictly on the server (.NET User Secrets / Azure Key Vault).
/// </summary>
public sealed partial class GeminiIraqiTtsProvider(
    IHttpClientFactory httpClientFactory,
    string? apiKey,
    string model = "gemini-3.8-flash-tts",
    string voiceName = "Charon") : IIraqiVoiceSynthesizer
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(apiKey);

    public async Task<SynthesizedAudio?> SynthesizeIraqiAudioAsync(string iraqiText, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(iraqiText))
            return null;

        string spokenBaghdadi = PrepareBaghdadiScript(iraqiText);
        // Gemini 3.8 TTS treats [...] tags as silent style/accent stage directions — zero English is spoken aloud!
        string directedPrompt = $"[warm casual Baghdadi Iraqi Arabic street accent] {spokenBaghdadi}";

        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey!)}";

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = directedPrompt } }
                }
            },
            generationConfig = new
            {
                responseModalities = new[] { "AUDIO" },
                speechConfig = new
                {
                    voiceConfig = new
                    {
                        prebuiltVoiceConfig = new { voiceName }
                    }
                }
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

        if (response is null) return null;
        using (response)
        {
            if (!response.IsSuccessStatusCode) return null;

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var parts = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts");
            foreach (var part in parts.EnumerateArray())
            {
                if (!part.TryGetProperty("inlineData", out var inlineData)) continue;

                string mime = inlineData.GetProperty("mimeType").GetString() ?? "audio/wav";
                string rawBase64 = inlineData.GetProperty("data").GetString() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(rawBase64)) continue;

                if (mime.StartsWith("audio/L16", StringComparison.OrdinalIgnoreCase) ||
                    mime.Contains("pcm", StringComparison.OrdinalIgnoreCase))
                {
                    byte[] pcmBytes = Convert.FromBase64String(rawBase64);
                    byte[] wavBytes = WrapPcm16MonoAsWav(pcmBytes, sampleRate: 24000);
                    return new SynthesizedAudio(Convert.ToBase64String(wavBytes), "audio/wav", "Gemini Iraqi (Baghdadi)");
                }

                return new SynthesizedAudio(rawBase64, mime, "Gemini Iraqi (Baghdadi)");
            }

            return null;
        }
    }

    private static string PrepareBaghdadiScript(string input)
    {
        string text = input
            .Replace("2018", "ألفين وثمنطعش")
            .Replace("2019", "ألفين وتسعطش")
            .Replace("2020", "ألفين وعشرين")
            .Replace("2021", "ألفين وواحد وعشرين")
            .Replace("2022", "ألفين وثنين وعشرين")
            .Replace("2023", "ألفين وثلاثة وعشرين")
            .Replace("2024", "ألفين وأربعة وعشرين")
            .Replace("2025", "ألفين وخمسة وعشرين")
            .Replace("2026", "ألفين وستة وعشرين")
            .Replace("أي أكو وتدلل خوية", "إي أكو وتدلل خويه")
            .Replace("وهذي", "وهاي")
            .Replace("لكيتلك", "لگيتلك")
            .Replace("كولّي", "گولّي")
            .Replace("لقطة", "لگطة");

        text = ShaddaCountRegex().Replace(text, m => int.Parse(m.Groups[1].Value) switch
        {
            3 => "تلت شدات",
            4 => "أربع شدات",
            5 => "خمس شدات",
            6 => "ست شدات",
            7 => "سبع شدات",
            8 => "ثمن شدات",
            9 => "تسع شدات",
            10 => "عشر شدات",
            _ => m.Value
        });

        return text;
    }

    private static byte[] WrapPcm16MonoAsWav(byte[] pcmData, int sampleRate)
    {
        const short channels = 1;
        const short bitsPerSample = 16;
        int byteRate = sampleRate * channels * bitsPerSample / 8;
        short blockAlign = (short)(channels * bitsPerSample / 8);

        var wav = new byte[44 + pcmData.Length];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 36 + pcmData.Length);
        Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(20), 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(22), channels);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24), sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28), byteRate);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(32), blockAlign);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(34), bitsPerSample);
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40), pcmData.Length);
        pcmData.CopyTo(wav, 44);
        return wav;
    }

    [GeneratedRegex(@"\b([3-9]|10)\s+شدات\b")]
    private static partial Regex ShaddaCountRegex();
}
