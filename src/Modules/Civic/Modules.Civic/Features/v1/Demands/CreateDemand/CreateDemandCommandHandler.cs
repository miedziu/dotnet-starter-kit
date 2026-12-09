using FSH.Modules.Civic.Contracts.v1.Demands;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Demands.CreateDemand;

public sealed class CreateDemandCommandHandler(CivicDbContext dbContext)
    : ICommandHandler<CreateDemandCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        CreateDemandCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var demand = Demand.Publish(command.Title, command.Description);
        dbContext.Demands.Add(demand);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return demand.Id;
    }
}
