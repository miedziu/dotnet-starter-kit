using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Candidates.UpdateAdminCandidateSentimentNote;

/// <summary>Admin-only note redaction/edit. No reputation penalty (ADR-0006).</summary>
public sealed class UpdateAdminCandidateSentimentNoteCommandHandler(
    CivicDbContext dbContext)
    : ICommandHandler<UpdateAdminCandidateSentimentNoteCommand, AdminCandidateSentimentDto>
{
    public async ValueTask<AdminCandidateSentimentDto> Handle(
        UpdateAdminCandidateSentimentNoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CandidateSentimentVote row = await AdminCandidateSentimentSupport
            .LoadRowAsync(dbContext, command.SentimentId, cancellationToken)
            .ConfigureAwait(false);

        row.UpdateNote(command.Note);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await AdminCandidateSentimentSupport
            .ToDtoAsync(dbContext, row, cancellationToken)
            .ConfigureAwait(false);
    }
}
