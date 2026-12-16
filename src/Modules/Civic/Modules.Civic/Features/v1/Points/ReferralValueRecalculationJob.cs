using FSH.Modules.Civic.Data;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Features.v1.Points;

/// <summary>
/// Daily Hangfire job that refreshes the stored rounded referral average in
/// CivicSettings. Readers only parse the stored value; this job owns the
/// (single) aggregation over all referral votes per day.
/// </summary>
public sealed class ReferralValueRecalculationJob(
    CivicDbContext dbContext,
    ILogger<ReferralValueRecalculationJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await CivicPointsCalculator
                .RecalculateStoredAverageAsync(dbContext, logger, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[Civic] daily referral average recalculation failed; the previous stored value stays in place.");
        }
    }
}
