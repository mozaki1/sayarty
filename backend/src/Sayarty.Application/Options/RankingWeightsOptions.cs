namespace Sayarty.Application.Options;

/// <summary>
/// Configurable weights for the closed 5-factor SayartyScore formula (OCP).
/// Tunable via configuration or ML optimization without recompiling ranker logic.
/// </summary>
public sealed class RankingWeightsOptions
{
    public const string SectionName = "SayartyRanking";

    public double IntentWeight { get; set; } = 0.32;
    public double DealValueWeight { get; set; } = 0.23;
    public double CleanlinessWeight { get; set; } = 0.22;
    public double ShowroomTrustWeight { get; set; } = 0.13;
    public double FreshnessWeight { get; set; } = 0.10;
}
