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
        catch (ArgumentException ex)
        {
            throw new CustomException(ex.Message, (IEnumerable<string>?)null, HttpStatusCode.BadRequest);
        }

        if (scopeLevel == ProposalScopeLevel.City)
        {
            throw new CustomException(
                "City-scoped proposals are not available yet.",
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
                $"Unknown proposal type '{command.ProposalType}'.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        if (proposalType == ProposalType.Dated && command.EndDateUtc is null)
        {
            throw new CustomException(
                "A dated proposal requires an end date.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        bool scopeExists = await TerritoryValidator
            .ScopeExistsAsync(dbContext, scopeLevel, command.ScopeId, cancellationToken)
            .ConfigureAwait(false);
        if (!scopeExists)
        {
            throw new CustomException(
                "The scoped territory does not exist.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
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
                isPublished: true);
        }
        else
        {
            Guid userId = currentUser.GetUserId();
            CivicUserProfile profile = await profileResolver
                .LoadTrackedProfileAsync(userId, cancellationToken)
                .ConfigureAwait(false)
                ?? throw new CustomException(
                    "Complete registration before continuing.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.BadRequest);

            if (!profile.IsRegistrationComplete)
            {
                throw new CustomException(
                    "Complete registration before continuing.",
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
                throw new ForbiddenException("You can only create proposals in your own territory scope.");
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
                    $"Because of your reputation, you can create proposals again after {allowedAt:O}.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.TooManyRequests);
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
                isPublished: isModeratorSolo);

            dbContext.Proposals.Add(proposal);

            if (isModeratorSolo)
            {
                await ProposalModeration.ApplyAcceptanceBonusAsync(dbContext, proposal, cancellationToken)
                    .ConfigureAwait(false);
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return proposal.Id;
        }

        dbContext.Proposals.Add(proposal);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return proposal.Id;
    }
}
