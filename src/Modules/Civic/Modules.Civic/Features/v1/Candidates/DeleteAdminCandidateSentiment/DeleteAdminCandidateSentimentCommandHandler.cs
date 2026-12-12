using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentiment;

/// <summary>
/// Admin-only: delete a whole sentiment vote for abuse, charging the author
/// −5 reputation once per row (ADR-0006). Returns the candidate id.
/// </summary>
public sealed class DeleteAdminCandidateSentimentCommandHandler(
    CivicDbContext dbContext)
    : ICommandHandler<DeleteAdminCandidateSentimentCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        DeleteAdminCandidateSentimentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CandidateSentimentVote row = await AdminCandidateSentimentSupport
            .LoadRowAsync(dbContext, command.SentimentId, cancellationToken)
            .ConfigureAwait(false);

        Guid candidateId = row.CandidateId;
        bool actionable = row.Sentiment != CandidateSentiment.None || row.Note is not null;
        if (actionable)
        {
            await AdminCandidateSentimentSupport
                .ApplyPenaltyOnceAsync(dbContext, row, cancellationToken)
                .ConfigureAwait(false);
        }

        dbContext.CandidateSentimentVotes.Remove(row);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return candidateId;
    }
}
