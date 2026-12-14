using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates;

/// <summary>Shared loading of the caller's own candidate profile for the current election.</summary>
internal static class CandidateMine
{
    public static ElectionDefinition CurrentElectionOrThrow()
    {
        return CivicElections.CurrentAt(DateTimeOffset.UtcNow)
            ?? throw new CustomException(
                "Nie zaplanowano obecnie żadnych wyborów.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
    }

    public static async Task<CivicUserProfile> LoadRegisteredProfileAsync(
        CivicDbContext dbContext,
        ICivicProfileIntIdResolver profileResolver,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        Guid userId = currentUser.GetUserId();
        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        return profile;
    }

    public static async Task<Candidate> LoadMineAsync(
        CivicDbContext dbContext,
        CivicUserProfile profile,
        string electionId,
        bool includeDeleted,
        CancellationToken cancellationToken)
    {
        IQueryable<Candidate> query = dbContext.Candidates
            .Where(c => c.UserIntId == profile.Id && c.ElectionId == electionId);

        if (includeDeleted)
        {
            query = query.IgnoreQueryFilters();
        }

        return await query.FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException("Nie masz profilu kandydata w tej kadencji wyborczej.");
    }

    public static void ThrowIfElectionEnded(string electionId)
    {
        if (CivicElections.IsEnded(electionId, DateTimeOffset.UtcNow))
        {
            throw new CustomException(
                "Ta kadencja wyborcza dobiegła końca; kandydatury są zamrożone do celów retrospekcji.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }
    }
}
