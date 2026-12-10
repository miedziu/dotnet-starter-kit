using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;
using FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;
using FSH.Modules.Civic.Features.v1.Proposals.SetProposalVote;

namespace Civic.Tests.Validators;

public sealed class CreateProposalCommandValidatorTests
{
    private readonly CreateProposalCommandValidator _sut = new();

    [Fact]
    public void Should_Pass_When_Valid()
    {
        _sut.Validate(new CreateProposalCommand("Title", "Text", "Country", 1)).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Fail_When_Title_Blank(string title)
    {
        _sut.Validate(new CreateProposalCommand(title, "Text", "Country", 1)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Should_Fail_When_Title_TooLong()
    {
        var command = new CreateProposalCommand(new string('x', 201), "Text", "Country", 1);

        _sut.Validate(command).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Should_Fail_When_Description_TooLong()
    {
        var command = new CreateProposalCommand("Title", new string('x', 4001), "Country", 1);

        _sut.Validate(command).IsValid.ShouldBeFalse();
    }
}

public sealed class SearchProposalsQueryValidatorTests
{
    private readonly SearchProposalsQueryValidator _sut = new();

    [Fact]
    public void Should_Pass_With_Defaults()
    {
        _sut.Validate(new SearchProposalsQuery()).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_Fail_When_PageNumber_BelowOne(int page)
    {
        _sut.Validate(new SearchProposalsQuery(PageNumber: page)).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Should_Fail_When_PageSize_OutOfRange(int size)
    {
        _sut.Validate(new SearchProposalsQuery(PageSize: size)).IsValid.ShouldBeFalse();
    }
}

public sealed class SetProposalVoteCommandValidatorTests
{
    private readonly SetProposalVoteCommandValidator _sut = new();

    [Fact]
    public void Should_Pass_When_ProposalId_Set()
    {
        _sut.Validate(new SetProposalVoteCommand(Guid.NewGuid(), true)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Should_Fail_When_ProposalId_Empty()
    {
        _sut.Validate(new SetProposalVoteCommand(Guid.Empty, true)).IsValid.ShouldBeFalse();
    }
}
