using System.Collections.Concurrent;
using Akusiap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Akusiap.IntegrationTests.Persistence;

/// <summary>
/// CF-01/CF-02 (D-146, D-148): a save reaches D1 as one batch, so nothing may need reading back from the database:
/// every key is made by the app and no column relies on a database default.
/// </summary>
public sealed class D1SafeModelTests
{
    private static AppDbContext Context()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseAppDatabase("Data Source=:memory:");
        return new AppDbContext(options.Options);
    }

    [Fact]
    public void Nothing_but_unused_identity_claims_is_read_back_after_an_insert()
    {
        using var db = Context();
        var selector = db.GetService<IValueGeneratorSelector>();

        // A generated value with no permanent client-side generator comes from the database (INSERT … RETURNING).
        var storeGenerated = db.Model.GetEntityTypes()
            .SelectMany(t => t.GetProperties().Select(p => (Type: t, Property: p)))
            .Where(x => x.Property.ValueGenerated != ValueGenerated.Never)
            .Where(x => !selector.TrySelect(x.Property, x.Type, out var generator) || generator is null || generator.GeneratesTemporaryValues)
            .Select(x => $"{x.Type.GetTableName()}.{x.Property.GetColumnName()}")
            .Order(StringComparer.Ordinal)
            .ToList();

        // Identity's claim tables keep int identity keys; the app never writes claims to the database.
        Assert.Equal(["role_claims.id", "user_claims.id"], storeGenerated);
    }

    [Fact]
    public void Every_long_key_uses_the_app_id_generator()
    {
        using var db = Context();

        var keys = db.Model.GetEntityTypes()
            .Select(t => t.FindPrimaryKey())
            .Where(k => k is { Properties.Count: 1 } && k.Properties[0].ClrType == typeof(long))
            .Select(k => k!.Properties[0])
            .ToList();

        Assert.NotEmpty(keys);
        var selector = db.GetService<IValueGeneratorSelector>();
        Assert.All(keys, key => Assert.True(
            selector.TrySelect(key, key.DeclaringType, out var generator) && generator is AppIdGenerator,
            $"{key.DeclaringType.DisplayName()}.{key.Name}"));
    }

    [Fact]
    public void App_ids_increase_are_unique_and_fit_in_a_javascript_number()
    {
        var ids = new ConcurrentBag<long>();
        Parallel.For(0, 20_000, _ => ids.Add(AppIdGenerator.NextId()));
        var sequential = Enumerable.Range(0, 1_000).Select(_ => AppIdGenerator.NextId()).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.InRange(id, 1, AppIdGenerator.MaxId));
        Assert.Equal(sequential.Order().ToList(), sequential);
    }
}
