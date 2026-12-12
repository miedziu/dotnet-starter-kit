using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentimentNote;

/// <summary>
/// Admin-only: clear a sentiment note for abuse, charging the author −5
/// reputation once per row (ADR-0006). Returns the candidate id.
/// </summary>
public sealed class DeleteAdminCandidateSentimentNoteCommandHandler(
    CivicDbContext dbContext)
    : ICommandHandler<DeleteAdminCandidateSentimentNoteCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        DeleteAdminCandidateSentimentNoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CandidateSentimentVote row = await AdminCandidateSentimentSupport
            .LoadRowAsync(dbContext, command.SentimentId, cancellationToken)
            .ConfigureAwait(false);

        if (row.ClearNote())
        {
            await AdminCandidateSentimentSupport
                .ApplyPenaltyOnceAsync(dbContext, row, cancellationToken)
                .ConfigureAwait(false);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return row.CandidateId;
    }
}
