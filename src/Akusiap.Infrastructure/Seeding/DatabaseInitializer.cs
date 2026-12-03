using Akusiap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Akusiap.Infrastructure.Seeding;

/// <summary>
/// Runs before the app accepts requests: applies migrations when <c>Database:MigrateOnStartup</c> is on, then seeds when
/// <c>Seed:OnStartup</c> is on. Sample content is seeded in Development only. D1 is never migrated from here: wrangler
/// applies <c>cloudflare/migrations</c> and records them (D-149), so the setting is refused there.
/// </summary>
internal sealed class DatabaseInitializer(
    IServiceScopeFactory scopeFactory,
    IHostEnvironment environment,
    IOptions<DatabaseOptions> databaseOptions,
    IOptions<SeedOptions> seedOptions) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!databaseOptions.Value.MigrateOnStartup && !seedOptions.Value.OnStartup)
        {
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        if (databaseOptions.Value.MigrateOnStartup)
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (db.IsD1())
            {
                throw new InvalidOperationException(
                    "Database:MigrateOnStartup must be false on D1; apply migrations with: cd cloudflare && npx wrangler d1 migrations apply DB --remote");
            }

            await db.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            await db.UseWriteAheadLogAsync(cancellationToken).ConfigureAwait(false);
        }

        if (seedOptions.Value.OnStartup)
        {
            await scope.ServiceProvider.GetRequiredService<DataSeeder>()
                .SeedAsync(includeSampleContent: environment.IsDevelopment(), cancellationToken)
                .ConfigureAwait(false);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
