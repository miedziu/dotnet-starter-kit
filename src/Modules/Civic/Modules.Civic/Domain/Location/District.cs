using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A TERC district (powiat). Natural integer key: the 4-digit TERC code
/// (<c>woj * 100 + pow</c>). Platform-wide reference data.
///
/// <see cref="ElectoralDistrictId"/> is the powiat-to-okręg mapping used to
/// resolve a registered user's own electoral district from the TERC unit they
/// pick during registration. It is nullable until the mapping is imported.
/// </summary>
public sealed class District : BaseEntity<int>, IGlobalEntity
{
    public int VoivodeshipCode { get; private set; }

    public string Name { get; private set; } = default!;

    public Guid? ElectoralDistrictId { get; private set; }

    private District() { }

    public static District Create(int code, int voivodeshipCode, string name)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(code, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(voivodeshipCode, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new District
        {
            Id = code,
            VoivodeshipCode = voivodeshipCode,
            Name = name.Trim(),
        };
    }

    public void MapElectoralDistrict(Guid electoralDistrictId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(electoralDistrictId, Guid.Empty);
        ElectoralDistrictId = electoralDistrictId;
    }
}
