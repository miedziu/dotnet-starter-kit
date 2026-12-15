namespace FSH.Modules.Identity.Contracts.DTOs;

/// <summary>One configured external sign-in provider offered to clients.</summary>
/// <param name="Id">Provider id used in the login URL (google | facebook | govpl).</param>
/// <param name="DisplayName">Human-readable button label.</param>
public sealed record ExternalProviderDto(string Id, string DisplayName);
