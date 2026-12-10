using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace Civic.Tests.Domain;

public sealed class ReputationAddressCandidateTests
{
    private static CivicUserProfile CompletedProfile(sbyte? reputation = null)
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            Guid.NewGuid(),
            "token",
            DateTime.UtcNow.AddHours(1));
        profile.CompleteRegistration("jan.nowak", "Jan", "Nowak");
        if (reputation is { } value)
        {
            profile.SetReputation(value);
        }

        return profile;
    }

    [Fact]
    public void StartRegistration_Reputation_StartsAtOne_AndRequiredNameStartsAtMinus128()
    {
        CivicUserProfile normal = CivicUserProfile.StartRegistration(
            Guid.NewGuid(), "token", DateTime.UtcNow.AddHours(1));
        CivicUserProfile bot = CivicUserProfile.StartRegistration(
            Guid.NewGuid(), "token", DateTime.UtcNow.AddHours(1), requiredNameFilled: true);

        normal.Reputation.ShouldBe((sbyte)1);
        bot.Reputation.ShouldBe(CivicUserProfile.MinimumReputation);
    }

    [Fact]
    public void AdjustReputation_ClampsToSignedByteRange()
    {
        CivicUserProfile profile = CompletedProfile();

        profile.AdjustReputation(500);
        profile.Reputation.ShouldBe(CivicUserProfile.MaximumReputation);
        profile.IsModerator.ShouldBeTrue();

        profile.AdjustReputation(-500);
        profile.Reputation.ShouldBe(CivicUserProfile.MinimumReputation);
        profile.IsModerator.ShouldBeFalse();
    }

    [Fact]
    public void AddressChangeEvaluator_FirstThreeMovesImmediate_ThenDoublingWaits()
    {
        CivicUserProfile profile = CompletedProfile();
        DateTime now = DateTime.UtcNow;

        AddressChangeEvaluator.WaitDaysForNextChange(profile.AddressChangeCount).ShouldBe(TimeSpan.Zero);

        profile.RegisterDistrictChange(now);
        profile.RegisterDistrictChange(now);
        AddressChangeEvaluator.BlockedUntil(profile, now).ShouldBeNull();

        profile.RegisterDistrictChange(now);
        AddressChangeEvaluator.BlockedUntil(profile, now).ShouldBe(now.AddDays(7));
        AddressChangeEvaluator.BlockedUntil(profile, now.AddDays(7)).ShouldBeNull();
        AddressChangeEvaluator.WaitDaysForNextChange(profile.AddressChangeCount).ShouldBe(TimeSpan.FromDays(7));

        profile.AddressChangeCount.ShouldBe((byte)3);

        profile.RegisterDistrictChange(now.AddDays(7));
        AddressChangeEvaluator.WaitDaysForNextChange(profile.AddressChangeCount).ShouldBe(TimeSpan.FromDays(14));

        profile.AddressChangeCount.ShouldBe((byte)4);
    }

    [Fact]
    public void NextProposalAllowedAt_UsesAbsNegativeReputationFromCompletion()
    {
        CivicUserProfile profile = CompletedProfile(reputation: -3);
        DateTime completedAt = profile.RegistrationCompletedAtUtc!.Value;

        DateTime? allowedAt = AddressChangeEvaluator.NextProposalAllowedAt(
            profile,
            lastProposalCreatedAtUtc: null,
            completedAt.AddDays(1));

        // The helper's SetReputation stamps an admin change just after completion, which anchors the wait.
        allowedAt.ShouldBe(profile.LastAdminReputationChangeAtUtc!.Value.AddDays(3));
    }

    [Fact]
    public void DatedProposal_OpensUntilEndDate_AndEndDateCanMove()
    {
        DateTime now = DateTime.UtcNow;
        Proposal proposal = Proposal.Create(
            "Title",
            "Text",
            ProposalScopeLevel.District,
            201,
            ProposalType.Dated,
            now.AddDays(2),
            authorUserIntId: 42,
            creatorReputationWeight: 1,
            isPublished: true);

        proposal.IsOpenAt(now).ShouldBeTrue();
        proposal.IsOpenAt(now.AddDays(3)).ShouldBeFalse();

        proposal.ChangeEndDate(now.AddDays(30));

        proposal.IsOpenAt(now.AddDays(3)).ShouldBeTrue();
        proposal.AuthorUserIntId.ShouldBe(42);
    }

    [Fact]
    public void Candidate_Register_StoresOwnerAndElection()
    {
        Guid userId = Guid.NewGuid();
        Guid districtId = Guid.NewGuid();

        Candidate candidate = Candidate.Register(
            "Jan Nowak",
            districtId,
            "2027-parliamentary",
            userId,
            userIntId: 42,
            party: null,
            bio: null,
            photoUrl: null,
            email: null);

        candidate.UserId.ShouldBe(userId);
        candidate.UserIntId.ShouldBe(42);
        candidate.ElectionId.ShouldBe("2027-parliamentary");
        candidate.IsActive.ShouldBeTrue();
    }
}
