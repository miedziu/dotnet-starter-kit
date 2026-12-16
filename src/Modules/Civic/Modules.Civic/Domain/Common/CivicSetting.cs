using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One row of the platform key/value settings table (both columns are
/// strings). The referral average lives here under
/// <see cref="ReferralAverageValueKey"/>; a daily job refreshes it and
/// readers only parse it (defaulting defensively when it is missing or
/// malformed).
/// </summary>
public sealed class CivicSetting : IGlobalEntity
{
    /// <summary>Settings key holding the current rounded referral average.</summary>
    public const string ReferralAverageValueKey = "referral.average_value";

    public string Key { get; private set; } = default!;

    public string? Value { get; private set; }

    private CivicSetting() { }

    public static CivicSetting Create(string key, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return new CivicSetting
        {
            Key = key.Trim(),
            Value = value,
        };
    }

    public void SetValue(string? value)
    {
        Value = value;
    }
}
