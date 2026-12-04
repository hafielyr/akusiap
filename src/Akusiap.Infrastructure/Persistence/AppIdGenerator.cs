using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Akusiap.Infrastructure.Persistence;

/// <summary>
/// Ids for every <c>long</c> key, made by the app instead of the database (CF-01, D-146). D1 has no interactive
/// transactions, so a save goes to it as one batch and nothing can be read back in between; with ids known up front, a
/// question and its options are saved together. Layout (53 bits, so JavaScript numbers in the Worker keep them exact):
/// 40 bits of milliseconds since 2026-01-01 UTC (until 2060), 5 bits that differ per process (the web app and a
/// <c>load-cpns-pack</c> run rarely collide), and 8 bits of sequence within a millisecond. Ids only increase within a
/// process, so ordering by id still means "made earlier".
/// </summary>
public sealed class AppIdGenerator : ValueGenerator<long>
{
    public const long MaxId = (1L << 53) - 1;

    private static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly long Process = Random.Shared.Next(32);
    private static long last;

    public override bool GeneratesTemporaryValues => false;

    public override long Next(EntityEntry entry) => NextId();

    /// <summary>The next id; also used where rows are written without the change tracker.</summary>
    public static long NextId()
    {
        // The low 13 bits hold the process and the sequence; a full sequence borrows the next millisecond.
        var now = ((long)(DateTime.UtcNow - Epoch).TotalMilliseconds << 13) | (Process << 8);
        long current, next;
        do
        {
            current = Interlocked.Read(ref last);
            next = now > current ? now : current + 1;
            if ((next & 0xFF) == 0 && next != now)
            {
                // Sequence overflowed into the process bits: move to the next millisecond for this process.
                next = (((next >> 13) + 1) << 13) | (Process << 8);
            }
        }
        while (Interlocked.CompareExchange(ref last, next, current) != current);

        return next <= MaxId ? next : throw new InvalidOperationException("App ids ran past 2^53.");
    }
}
