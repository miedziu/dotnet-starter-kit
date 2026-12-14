using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.GetProposalPublicVoters;

/// <summary>Lists only publicly attributed ProposalVotes (private votes never appear).</summary>
public sealed class GetProposalPublicVotersQueryHandler(
    CivicDbContext dbContext)
    : IQueryHandler<GetProposalPublicVotersQuery, IReadOnlyList<ProposalPublicVoterDto>>
{
    public async ValueTask<IReadOnlyList<ProposalPublicVoterDto>> Handle(
        GetProposalPublicVotersQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        bool published = await dbContext.Proposals
            .AsNoTracking()
            .Where(p => p.Id == query.ProposalId && p.IsPublished)
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!published)
        {
            throw new NotFoundException($"Nie znaleziono propozycji {query.ProposalId}.");
        }

        List<ProposalPublicVoterDto> voters = await (
            from vote in dbContext.ProposalVotes.AsNoTracking()
            where vote.ProposalId == query.ProposalId && vote.IsPublic
            join profile in dbContext.UserProfiles.AsNoTracking()
                on vote.UserIntId equals profile.Id into profiles
            from profile in profiles.DefaultIfEmpty()
            orderby vote.CreatedAtUtc
            select new ProposalPublicVoterDto(
                profile.UserName ?? profile.DisplayName ?? "Użytkownik"))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return voters;
    }
}
