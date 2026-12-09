using FSH.Modules.Civic.Contracts.v1.Demands;
using FSH.Modules.Civic.Features.v1.Demands.CreateDemand;
using FSH.Modules.Civic.Features.v1.Demands.SearchDemands;
using FSH.Modules.Civic.Features.v1.Demands.SetDemandVote;

namespace Civic.Tests.Validators;

public sealed class CreateDemandCommandValidatorTests
{
    private readonly CreateDemandCommandValidator _sut = new();

    [Fact]
    public void Should_Pass_When_Valid()
    {
        _sut.Validate(new CreateDemandCommand("Title", "Text")).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Fail_When_Title_Blank(string title)
    {
        _sut.Validate(new CreateDemandCommand(title, "Text")).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Should_Fail_When_Title_TooLong()
    {
        var command = new CreateDemandCommand(new string('x', 201), "Text");

        _sut.Validate(command).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Should_Fail_When_Description_TooLong()
    {
        var command = new CreateDemandCommand("Title", new string('x', 4001));

        _sut.Validate(command).IsValid.ShouldBeFalse();
    }
}

public sealed class SearchDemandsQueryValidatorTests
{
    private readonly SearchDemandsQueryValidator _sut = new();

    [Fact]
    public void Should_Pass_With_Defaults()
    {
        _sut.Validate(new SearchDemandsQuery()).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_Fail_When_PageNumber_BelowOne(int page)
    {
        _sut.Validate(new SearchDemandsQuery(PageNumber: page)).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Should_Fail_When_PageSize_OutOfRange(int size)
    {
        _sut.Validate(new SearchDemandsQuery(PageSize: size)).IsValid.ShouldBeFalse();
    }
}

public sealed class SetDemandVoteCommandValidatorTests
{
    private readonly SetDemandVoteCommandValidator _sut = new();

    [Fact]
    public void Should_Pass_When_DemandId_Set()
    {
        _sut.Validate(new SetDemandVoteCommand(Guid.NewGuid(), true)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Should_Fail_When_DemandId_Empty()
    {
        _sut.Validate(new SetDemandVoteCommand(Guid.Empty, true)).IsValid.ShouldBeFalse();
    }
}
