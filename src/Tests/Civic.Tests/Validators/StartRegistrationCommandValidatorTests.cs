using FSH.Modules.Civic.Contracts.v1.Registration;
using FSH.Modules.Civic.Features.v1.Registration.StartRegistration;

namespace Civic.Tests.Validators;

public sealed class StartRegistrationCommandValidatorTests
{
    private readonly StartRegistrationCommandValidator _sut = new();

    private static StartRegistrationCommand Command(string[]? referralUserNames) => new(
        "jan@example.com",
        "password-123",
        "password-123",
        null,
        referralUserNames,
        "https://localhost:5175",
        TermsAccepted: true,
        PrivacyAccepted: true);

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Should_Fail_When_Document_Acceptance_Missing(bool terms, bool privacy)
    {
        var result = _sut.Validate(Command(null) with { TermsAccepted = terms, PrivacyAccepted = privacy });

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Should_Pass_When_ReferralUserNames_Null()
    {
        _sut.Validate(Command(null)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Should_Pass_When_ReferralUserNames_Within_Length()
    {
        _sut.Validate(Command(["alice", "BOB", "carol"])).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Should_Fail_When_A_ReferralUserName_TooLong()
    {
        var result = _sut.Validate(Command(["alice", new string('x', 51)]));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName.Contains(nameof(StartRegistrationCommand.ReferralUserNames)));
    }
}
