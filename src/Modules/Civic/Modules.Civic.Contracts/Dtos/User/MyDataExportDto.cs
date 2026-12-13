namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// The caller's own data export (data-access / portability, ADR-0008), in the
/// original 1Polska minimal scope: identity and profile, own candidacies, and
/// votes cast. Own proposals and chat history are deliberately not included.
/// </summary>
public sealed record MyDataExportDto(
    DateTime ExportedAtUtc,
    Guid UserId,
    string? Email,
    CivicProfileDto Profile,
    IReadOnlyList<MyDataCandidateDto> Candidates,
    IReadOnlyList<MyDataProposalVoteDto> ProposalVotes,
    IReadOnlyList<MyDataCandidateVoteDto> CandidateVotes);

public sealed record MyDataCandidateDto(
    Guid Id,
    string FullName,
    string ElectionId,
    Guid ElectoralDistrictId,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record MyDataProposalVoteDto(
    Guid ProposalId,
    string? ProposalTitle,
    bool IsPublic,
    DateTime CreatedAtUtc);

public sealed record MyDataCandidateVoteDto(
    string ElectionId,
    Guid CandidateId,
    string? CandidateFullName,
    bool IsPublic,
    DateTime CreatedAtUtc);
