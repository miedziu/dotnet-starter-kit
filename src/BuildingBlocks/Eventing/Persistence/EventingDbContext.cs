using FSH.Framework.Eventing.Inbox;
using FSH.Framework.Eventing.Outbox;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace FSH.Framework.Eventing.Persistence;

/// <summary>
/// The single context owning the transactional outbox and inbox.
///
/// Derives from <see cref="BaseDbContext"/>, the outbox row lands in that
/// same database as the business data it accompanies. That is what makes the
/// outbox transactional on every supported deployment topology.
///
/// Owning these tables here — rather than once per module DbContext — is what
/// keeps <c>IOutboxStore</c>/<c>IInboxStore</c> to a single, unambiguous DI
/// registration (issue #1349).
/// </summary>
public class EventingDbContext(DbContextOptions<EventingDbContext> options)
    : BaseDbContext(options)
{

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration(EventingConstants.SchemaName));
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration(EventingConstants.SchemaName));

        // Must run last
        base.OnModelCreating(modelBuilder);
    }
}
