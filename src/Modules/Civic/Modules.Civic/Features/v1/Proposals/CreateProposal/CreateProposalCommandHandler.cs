using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using FSH.Modules.Civic.Features.v1.Territories;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;

public sealed class CreateProposalCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<CreateProposalCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        CreateProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        ProposalScopeLevel scopeLevel;
        try
        {
            scopeLevel = ProposalScope.ParseLevel(command.ScopeLevel);
        }
        catch (ArgumentException)
        {
            throw new CustomException($"Nieprawidłowy poziom zakresu propozycji: '{command.ScopeLevel}'.", (IEnumerable<string>?)null, HttpStatusCode.BadRequest);
        }

        if (scopeLevel == ProposalScopeLevel.City)
        {
            throw new CustomException(
                "Propozycje ograniczone do miasta nie są jeszcze dostępne.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        ProposalType proposalType;
        if (string.Equals(
                command.ProposalType,
                nameof(ProposalType.Dated),
                StringComparison.OrdinalIgnoreCase))
        {
            proposalType = ProposalType.Dated;
        }
        else if (string.Equals(
                     command.ProposalType,
                     nameof(ProposalType.Perpetual),
                     StringComparison.OrdinalIgnoreCase))
        {
            proposalType = ProposalType.Perpetual;
        }
        else
        {
            throw new CustomException(
                $"Nieznany typ propozycji '{command.ProposalType}'.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        if (proposalType == ProposalType.Dated && command.EndDateUtc is null)
        {
            throw new CustomException(
                "Propozycja „Do określonej daty końcowej” wymaga daty zakończenia.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        bool scopeExists = await TerritoryValidator
            .ScopeExistsAsync(dbContext, scopeLevel, command.ScopeId, cancellationToken)
            .ConfigureAwait(false);
        if (!scopeExists)
        {
            throw new CustomException(
                "Wybrane terytorium nie istnieje.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        string normalizedTitle = NormalizeTitle(command.Title);
        List<string> existingTitles = await dbContext.Proposals
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(p => p.ScopeLevel == scopeLevel && p.ScopeId == command.ScopeId)
            .Select(p => p.Title)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        bool titleTaken = existingTitles.Any(t =>
            string.Equals(NormalizeTitle(t), normalizedTitle, StringComparison.Ordinal));
        if (titleTaken)
        {
            throw new CustomException(
                "W tym terytorium istnieje już propozycja o tym tytule.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }

        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);
        Proposal proposal;

        if (isAdmin)
        {
            // Admin creations act as system/seed: published, no author saved.
            proposal = Proposal.Create(
                command.Title,
                command.Description,
                scopeLevel,
                command.ScopeId,
                proposalType,
                proposalType == ProposalType.Dated ? command.EndDateUtc : null,
                authorUserIntId: null,
                creatorReputationWeight: 0,
                isPublished: true,
                bodyMarkdown: command.BodyMarkdown);
        }
        else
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

            if (!ProposalScope.Includes(
                    scopeLevel,
                    command.ScopeId,
                    profile.VoivodeshipCode,
                    profile.DistrictCode,
                    profile.CommuneCode))
            {
                throw new ForbiddenException("Możesz tworzyć propozycje wyłącznie we własnym obszarze terytorialnym.");
            }

            DateTime utcNow = DateTime.UtcNow;
            DateTime accountAnchor = profile.RegistrationCompletedAtUtc ?? profile.CreatedAtUtc;
            if (utcNow < accountAnchor.AddHours(24))
            {
                DateTime ageAllowedAt = accountAnchor.AddHours(24);
                throw new CustomException(
                    $"Możesz dodać pierwszą propozycję po 24 godzinach od ukończenia rejestracji, tj. po {ageAllowedAt:O}.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.TooManyRequests);
            }

            DateTime? lastProposalCreatedAtUtc = await dbContext.Proposals
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(p => p.AuthorUserIntId == profile.Id)
                .OrderByDescending(p => p.CreatedAtUtc)
                .Select(p => (DateTime?)p.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (AddressChangeEvaluator.NextProposalAllowedAt(
                    profile,
                    lastProposalCreatedAtUtc,
                    DateTime.UtcNow) is { } allowedAt)
            {
                throw new CustomException(
                    $"Ze względu na Twoją reputację będziesz mógł tworzyć propozycje ponownie po {allowedAt:O}.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.TooManyRequests);
            }

            if (profile.Reputation >= 0)
            {
                int dailyCap = Math.Min(5, 1 + ((int)profile.Reputation / 10));
                DateTime windowStart = utcNow.AddHours(-24);
                List<DateTime> recentCreations = await dbContext.Proposals
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(p => p.AuthorUserIntId == profile.Id && p.CreatedAtUtc > windowStart)
                    .OrderBy(p => p.CreatedAtUtc)
                    .Select(p => p.CreatedAtUtc)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (recentCreations.Count >= dailyCap)
                {
                    DateTime capAllowedAt = recentCreations[0].AddHours(24);
                    throw new CustomException(
                        $"Osiągnąłeś dzisiejszy limit propozycji ({dailyCap}). Następną dodasz po {capAllowedAt:O}.",
                        (IEnumerable<string>?)null,
                        HttpStatusCode.TooManyRequests);
                }
            }

            bool isModeratorSolo = ProposalModeration.IsModerator(profile);
            proposal = Proposal.Create(
                command.Title,
                command.Description,
                scopeLevel,
                command.ScopeId,
                proposalType,
                proposalType == ProposalType.Dated ? command.EndDateUtc : null,
                authorUserIntId: profile.Id,
                creatorReputationWeight: Math.Max(0, (int)profile.Reputation),
                isPublished: isModeratorSolo,
                bodyMarkdown: command.BodyMarkdown);

            dbContext.Proposals.Add(proposal);

            await TagSync.SyncProposalTagsAsync(dbContext, proposal.Id, command.Tags, cancellationToken)
                .ConfigureAwait(false);

            if (isModeratorSolo)
            {
                await ProposalModeration.ApplyAcceptanceBonusAsync(dbContext, proposal, cancellationToken)
                    .ConfigureAwait(false);
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return proposal.Id;
        }

        dbContext.Proposals.Add(proposal);
        await TagSync.SyncProposalTagsAsync(dbContext, proposal.Id, command.Tags, cancellationToken)
            .ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return proposal.Id;
    }

    private static string NormalizeTitle(string title)
    {
        string joined = string.Join(
            ' ',
            title.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return new string(joined.Select(char.ToLowerInvariant).ToArray());
    }
}
