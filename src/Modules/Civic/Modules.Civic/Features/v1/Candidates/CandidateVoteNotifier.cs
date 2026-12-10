using System.Collections.ObjectModel;
using FSH.Framework.Mailing;
using FSH.Framework.Mailing.Services;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Features.v1.Candidates;

/// <summary>
/// Best-effort email to voters when their candidate becomes unavailable
/// (withdrawn or deleted): their vote is retained but uncounted and released,
/// so they may choose another candidate. Failures are logged, never thrown —
/// a mail outage must not break the lifecycle write that already committed.
/// Push notifications are deferred future work.
/// </summary>
public sealed class CandidateVoteNotifier(
    CivicDbContext dbContext,
    IUserService userService,
    IMailService mailService,
    ILogger<CandidateVoteNotifier> logger)
{
    public async Task NotifyCandidateUnavailableAsync(
        Candidate candidate,
        string reason,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        List<int> voterIntIds = await dbContext.CandidateVotes
            .AsNoTracking()
            .Where(v => v.CandidateId == candidate.Id)
            .Select(v => v.UserIntId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (voterIntIds.Count == 0)
        {
            return;
        }

        List<Guid> voterUserIds = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => voterIntIds.Contains(p.IntId))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        string subject = "Your candidate vote was released";
        string textBody =
            $"The candidate you supported ({candidate.FullName}) is no longer available: {reason}. " +
            "Your vote for them is no longer counted. You may now cast your points for another candidate.";
        string htmlBody =
            $"<p>{System.Net.WebUtility.HtmlEncode($"The candidate you supported ({candidate.FullName}) is no longer available: {reason}.")}</p>" +
            "<p>Your vote for them is no longer counted. You may now cast your points for another candidate.</p>";

        foreach (Guid voterUserId in voterUserIds)
        {
            try
            {
                var user = await userService.GetAsync(voterUserId.ToString(), cancellationToken)
                    .ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(user.Email))
                {
                    continue;
                }

                await mailService.SendAsync(
                        new MailRequest(
                            new Collection<string> { user.Email },
                            subject,
                            body: htmlBody,
                            textBody: textBody),
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(
                    ex,
                    "[Civic] could not email voter {VoterUserId} about released candidate vote for {CandidateId}",
                    voterUserId,
                    candidate.Id);
            }
        }
    }
}
