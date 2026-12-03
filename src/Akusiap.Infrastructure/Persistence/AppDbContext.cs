using System.Data.Common;
using Akusiap.Application.Abstractions;
using Akusiap.Domain.Access;
using Akusiap.Domain.Auditing;
using Akusiap.Domain.Content;
using Akusiap.Domain.Memorization;
using Akusiap.Domain.Moderation;
using Akusiap.Domain.Notifications;
using Akusiap.Domain.Payments;
using Akusiap.Domain.Sessions;
using Akusiap.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Akusiap.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<User, Role, Guid>(options), IAppDbContext
{
    public DbSet<Subject> Subjects => Set<Subject>();

    public DbSet<Topic> Topics => Set<Topic>();

    public DbSet<Question> Questions => Set<Question>();

    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();

    public DbSet<QuestionStats> QuestionStats => Set<QuestionStats>();

    public DbSet<Exam> Exams => Set<Exam>();

    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();

    public DbSet<RulePreset> RulePresets => Set<RulePreset>();

    public DbSet<Plan> Plans => Set<Plan>();

    public DbSet<PlanPrice> PlanPrices => Set<PlanPrice>();

    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    public DbSet<UserDevice> UserDevices => Set<UserDevice>();

    public DbSet<ExamPurchase> ExamPurchases => Set<ExamPurchase>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Refund> Refunds => Set<Refund>();

    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();

    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();

    public DbSet<SavedPaymentMethod> SavedPaymentMethods => Set<SavedPaymentMethod>();

    public DbSet<Attempt> Attempts => Set<Attempt>();

    public DbSet<AttemptItem> AttemptItems => Set<AttemptItem>();

    public DbSet<AttemptItemOption> AttemptItemOptions => Set<AttemptItemOption>();

    public DbSet<ReviewCard> ReviewCards => Set<ReviewCard>();

    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();

    public DbSet<ContentReport> ContentReports => Set<ContentReport>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<Domain.Classes.Classroom> Classrooms => Set<Domain.Classes.Classroom>();

    public DbSet<Domain.Classes.ClassMember> ClassMembers => Set<Domain.Classes.ClassMember>();

    public DbSet<Domain.Classes.ClassAssignment> ClassAssignments => Set<Domain.Classes.ClassAssignment>();

    public DbSet<Domain.Gamification.UserBadge> UserBadges => Set<Domain.Gamification.UserBadge>();

    public DbSet<Domain.Gamification.LeaderboardSettings> LeaderboardSettings => Set<Domain.Gamification.LeaderboardSettings>();

    public DbSet<Domain.Planning.StudyGoal> StudyGoals => Set<Domain.Planning.StudyGoal>();

    public DbSet<UpcomingTest> UpcomingTests => Set<UpcomingTest>();

    public Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
        Database.BeginTransactionAsync(cancellationToken);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RefuseDeletingPayments();
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbException exception)
        {
            throw CommitFailed(exception);
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RefuseDeletingPayments();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken).ConfigureAwait(false);
        }
        catch (DbException exception)
        {
            throw CommitFailed(exception);
        }
    }

    /// <summary>
    /// On D1 a save's writes reach the database together at commit (CF-02), so a unique or foreign key violation surfaces
    /// there, outside EF Core's own wrapping. Callers catch <see cref="DbUpdateException"/> either way.
    /// </summary>
    private DbUpdateException CommitFailed(DbException exception) =>
        new(exception.Message, exception, [.. ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)]);

    /// <summary>Payments are financial records and are never deleted (PAY-10).</summary>
    private void RefuseDeletingPayments()
    {
        if (ChangeTracker.Entries<Payment>().Any(e => e.State == EntityState.Deleted))
        {
            throw new InvalidOperationException("Payments are never deleted; change their status instead.");
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identity tables get plain snake_case names instead of asp_net_*.
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        AddEnumCheckConstraints(builder);
        UseAppGeneratedIds(builder);
    }

    /// <summary>Every single-column <c>long</c> key gets its id from <see cref="AppIdGenerator"/> (CF-01, D-146).</summary>
    private static void UseAppGeneratedIds(ModelBuilder builder)
    {
        var keys = builder.Model.GetEntityTypes()
            .Select(t => t.FindPrimaryKey())
            .Where(k => k is { Properties.Count: 1 } && k.Properties[0].ClrType == typeof(long))
            .Select(k => k!.Properties[0])
            .ToList();
        foreach (var key in keys)
        {
            builder.Entity(key.DeclaringType.ClrType).Property(key.Name).ValueGeneratedOnAdd().HasValueGenerator<AppIdGenerator>();
        }
    }

    /// <summary>Adds <c>CHECK (column IN (...))</c> for every enum column so the database rejects unknown names.</summary>
    private static void AddEnumCheckConstraints(ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes().ToList())
        {
            var table = entityType.GetTableName();
            if (table is null)
            {
                continue;
            }

            foreach (var property in entityType.GetDeclaredProperties())
            {
                var enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (!enumType.IsEnum)
                {
                    continue;
                }

                var column = property.GetColumnName();
                var values = string.Join(", ", Enum.GetNames(enumType).Select(name => $"'{name}'"));
                builder.Entity(entityType.ClrType).ToTable(t => t.HasCheckConstraint($"ck_{table}_{column}", $"{column} IN ({values})"));
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        // Times are UTC; SQLite keeps them as text, so mark them UTC again when read (CF-01).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        // SQLite has no decimal type, and D1 can't run EF's decimal comparison functions; these values (percentages,
        // spaced-repetition intervals and ease) are stored as REAL (CF-01, D-146).
        configurationBuilder.Properties<decimal>().HaveConversion<double>();

        // Every domain enum is stored as its name (architecture.md).
        var enumTypes = typeof(User).Assembly.GetTypes().Where(t => t.IsEnum && t.IsPublic);
        foreach (var enumType in enumTypes)
        {
            configurationBuilder.Properties(enumType).HaveConversion<string>();
        }
    }
}
