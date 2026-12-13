using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Features.v1.Profiles.ExportMyData;
using FSH.Modules.Civic.Features.v1.Profiles.RequestAccountErasure;

namespace Civic.Tests.Validators;

public sealed class PrivacyCommandValidatorTests
{
    [Fact]
    public void ExportMyData_Should_Fail_When_Password_Empty()
    {
        var sut = new ExportMyDataCommandValidator();

        sut.Validate(new ExportMyDataCommand("")).IsValid.ShouldBeFalse();
        sut.Validate(new ExportMyDataCommand("password-123")).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void RequestAccountErasure_Should_Fail_When_Any_Confirmation_Missing(bool confirmDeletion, bool confirmVotes, bool confirmIrreversible)
    {
        var sut = new RequestAccountErasureCommandValidator();

        var result = sut.Validate(new RequestAccountErasureCommand("password-123", confirmDeletion, confirmVotes, confirmIrreversible));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void RequestAccountErasure_Should_Pass_When_All_Confirmations_Given()
    {
        var sut = new RequestAccountErasureCommandValidator();

        sut.Validate(new RequestAccountErasureCommand("password-123", true, true, true)).IsValid.ShouldBeTrue();
    }
}
