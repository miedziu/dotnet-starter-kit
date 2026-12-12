using System.Net;
using FSH.Framework.Core.Exceptions;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// The 30-second vote-change cooldown shared by ProposalVote, CandidateVote,
/// and Candidate sentiment votes. First casts are never cooled down; changing
/// or cancelling an existing vote within 30s of its last change is rejected.
/// </summary>
internal static class VoteCooldown
{
    public static readonly TimeSpan ChangeCooldown = TimeSpan.FromSeconds(30);

    public static void EnsureCanChange(DateTime? lastChangeAtUtc, DateTime utcNow)
    {
        DateTime? lastChange = lastChangeAtUtc;
        if (lastChange is null)
        {
            return;
        }

        TimeSpan remaining = lastChange.Value + ChangeCooldown - utcNow;
        if (remaining > TimeSpan.Zero)
        {
            int seconds = (int)Math.Ceiling(remaining.TotalSeconds);
            throw new CustomException(
                $"Twój głos możesz zmienić ponownie za {seconds} s.",
                (IEnumerable<string>?)null,
                HttpStatusCode.TooManyRequests);
        }
    }
}
