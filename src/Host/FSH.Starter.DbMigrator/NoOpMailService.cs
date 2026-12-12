using System.Diagnostics.CodeAnalysis;
using FSH.Framework.Mailing;
using FSH.Framework.Mailing.Services;

namespace FSH.Starter.DbMigrator;

/// <summary>
/// Satisfies <see cref="IMailService"/> in the migrator's DI graph without
/// sending real email (mailing is gated behind <c>EnableMailing=false</c>
/// in the migrator's reduced graph).
///
/// All operations throw — the migrator's code paths
/// (<c>ITenantService.MigrateTenantAsync</c> / <c>SeedTenantAsync</c>)
/// never send mail; they only construct mail-dependent services (via the
/// <c>IUserService</c> facade) while enumerating initializers. If a future
/// code path starts sending mail during migration the throw makes the
/// misuse obvious.
/// </summary>
[SuppressMessage("Performance", "CA1812",
    Justification = "Activated by the DI container at runtime via AddSingleton<IMailService, NoOpMailService>; analyzer can't see that path.")]
internal sealed class NoOpMailService : IMailService
{
    private static InvalidOperationException Reject() =>
        new("IMailService.SendAsync called from the DbMigrator — email is not supported in the one-shot migrator. " +
            "If this code path is now needed at migration time, enable mailing in DbMigrator's AddHeroPlatform options.");

    public Task SendAsync(MailRequest request, CancellationToken ct) => throw Reject();
}
