using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;

namespace Sayarty.Api.Endpoints;

public static class VoiceEndpoints
{
    public static RouteGroupBuilder MapVoiceEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/voice/search", async (
            VoiceSearchRequest req,
            IVoiceSearchUseCase useCase,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await useCase.SearchAsync(req, ct));
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(title: "Voice AI Configuration Required", detail: ex.Message, statusCode: 503);
            }
            catch (HttpRequestException ex)
            {
                return Results.Problem(title: "Voice AI Upstream Error", detail: ex.Message, statusCode: 502);
            }
        });

        group.MapPost("/voice/refine", async (
            VoiceSearchRequest req,
            IVoiceSearchUseCase useCase,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await useCase.RefineAsync(req, ct));
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(title: "Voice AI Configuration Required", detail: ex.Message, statusCode: 503);
            }
            catch (HttpRequestException ex)
            {
                return Results.Problem(title: "Voice AI Upstream Error", detail: ex.Message, statusCode: 502);
            }
        });

        group.MapPost("/voice/listing-draft", async (
            VoiceListingDraftRequest req,
            IVoiceListingUseCase useCase,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await useCase.CreateDraftAsync(req, ct));
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(title: "Voice AI Configuration Required", detail: ex.Message, statusCode: 503);
            }
            catch (HttpRequestException ex)
            {
                return Results.Problem(title: "Voice AI Upstream Error", detail: ex.Message, statusCode: 502);
            }
        });

        group.MapPost("/voice/speak", async (
            VoiceSpeakRequest req,
            IIraqiVoiceSynthesizer synthesizer,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.TextAr) || !synthesizer.IsConfigured)
                return Results.Ok(new VoiceSpeakResponse(null, null, null));

            try
            {
                var audio = await synthesizer.SynthesizeIraqiAudioAsync(req.TextAr, ct);
                return Results.Ok(new VoiceSpeakResponse(audio?.Base64Data, audio?.MimeType, audio?.EngineLabel));
            }
            catch (HttpRequestException ex)
            {
                return Results.Problem(title: "Voice TTS Upstream Error", detail: ex.Message, statusCode: 502);
            }
        });

        return group;
    }
}
