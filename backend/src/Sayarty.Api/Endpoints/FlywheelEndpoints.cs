using Sayarty.Application.Abstractions;

namespace Sayarty.Api.Endpoints;

public static class FlywheelEndpoints
{
    public static RouteGroupBuilder MapFlywheelEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/flywheel/logs", async (IFlywheelQueryUseCase queryUseCase, CancellationToken ct) =>
            Results.Ok(await queryUseCase.GetRecentLogsAsync(50, ct)));

        return group;
    }
}
