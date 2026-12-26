using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;

namespace Sayarty.Api.Endpoints;

public static class ListingEndpoints
{
    public static RouteGroupBuilder MapListingEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/listings", async (ICarCatalogQueryUseCase queryUseCase, CancellationToken ct) =>
            Results.Ok(await queryUseCase.GetAllAsync(ct)));

        group.MapGet("/listings/{id}", async (string id, ICarCatalogQueryUseCase queryUseCase, CancellationToken ct) =>
        {
            var car = await queryUseCase.GetByIdAsync(id, ct);
            return car is null ? Results.NotFound() : Results.Ok(car);
        });

        group.MapPost("/listings", async (
            PublishListingRequest req,
            IVoiceListingUseCase listingUseCase,
            CancellationToken ct) =>
        {
            var published = await listingUseCase.PublishAsync(req, ct);
            return Results.Created($"/api/v1/listings/{published.Id}", published);
        });

        group.MapPost("/listings/{id}/contact-event", async (
            string id,
            ContactEventRequest req,
            ICarCatalogQueryUseCase queryUseCase,
            CancellationToken ct) =>
        {
            await queryUseCase.RecordContactEventAsync(id, req, ct);
            return Results.Ok(new { tracked = true, listingId = id, channel = req.Channel });
        });

        return group;
    }
}
