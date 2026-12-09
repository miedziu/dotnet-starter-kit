using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Profiles;

/// <summary>Fetch the signed-in user's civic profile. Requires authentication.</summary>
public sealed record GetMyCivicProfileQuery : IQuery<CivicProfileDto>;
