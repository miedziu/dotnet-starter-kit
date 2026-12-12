using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class CivicSentimentTagsVisibilityTests
{
    private static readonly Guid CandidateId = Guid.CreateVersion7();

    #region CandidateSentimentVote

    [Fact]
    public void Cast_Should_TrimNote_AndKeepSentiment()
    {
        var vote = CandidateSentimentVote.Cast(CandidateId, 7, CandidateSentiment.Dislike, "  za mało konkretów  ");

        vote.Sentiment.ShouldBe(CandidateSentiment.Dislike);
        vote.Note.ShouldBe("za mało konkretów");
        vote.ModerationPenaltyApplied.ShouldBeFalse();
    }

    [Fact]
    public void Record_None_Should_ClearNote()
    {
        var vote = CandidateSentimentVote.Cast(CandidateId, 7, CandidateSentiment.Like, "dobry");

        vote.Record(CandidateSentiment.None, "ignorowana");

        vote.Sentiment.ShouldBe(CandidateSentiment.None);
        vote.Note.ShouldBeNull();
        vote.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void TryMarkModerationPenaltyApplied_Should_ChargeOnce()
    {
        var vote = CandidateSentimentVote.Cast(CandidateId, 7, CandidateSentiment.Dislike, "x");

        vote.TryMarkModerationPenaltyApplied().ShouldBeTrue();
        vote.TryMarkModerationPenaltyApplied().ShouldBeFalse();
    }

    [Fact]
    public void ClearNote_Should_ReportWhetherNoteExisted()
    {
        var vote = CandidateSentimentVote.Cast(CandidateId, 7, CandidateSentiment.Like, "notatka");

        vote.ClearNote().ShouldBeTrue();
        vote.Note.ShouldBeNull();
        vote.ClearNote().ShouldBeFalse();
    }

    #endregion

    #region Tag

    [Fact]
    public void Normalize_Should_LowercaseAndCollapseWhitespace()
    {
        Tag.Normalize("  Zielona   GóraA ").ShouldBe("zielona góraa");
        Tag.Normalize("  Zielona  Góra ").ShouldBe("zielona góra");
        Tag.Normalize("").ShouldBe(string.Empty);
        Tag.Normalize(null).ShouldBe(string.Empty);
    }

    [Fact]
    public void NormalizeList_Should_DeduplicateAndCapAtTen()
    {
        string[] raw = [" Jeden ", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć", "dziesięć", "jedenaście"];

        IReadOnlyList<string> result = Tag.NormalizeList(raw);

        result.Count.ShouldBe(10);
        result[0].ShouldBe("jeden");
        result.Distinct().Count().ShouldBe(10);
    }

    #endregion

    #region VoteVisibilityDefaults

    [Fact]
    public void SetVoteVisibilityDefaults_Should_UpdateBothFlags()
    {
        var profile = CivicUserProfile.StartRegistration(42, "token", DateTime.UtcNow.AddHours(1));

        profile.ProposalVotesPublicByDefault.ShouldBeFalse();
        profile.CandidateVotesPublicByDefault.ShouldBeFalse();

        profile.SetVoteVisibilityDefaults(
            proposalVotesPublicByDefault: true,
            candidateVotesPublicByDefault: false);

        profile.ProposalVotesPublicByDefault.ShouldBeTrue();
        profile.CandidateVotesPublicByDefault.ShouldBeFalse();
    }

    [Fact]
    public void AdjustReputation_Should_ClampSentimentPenaltyAtFloor()
    {
        var profile = CivicUserProfile.StartRegistration(43, "token", DateTime.UtcNow.AddHours(1));
        profile.SetReputation(-126);

        profile.AdjustReputation(-5);

        profile.Reputation.ShouldBe((sbyte)-128);
    }

    #endregion
}
