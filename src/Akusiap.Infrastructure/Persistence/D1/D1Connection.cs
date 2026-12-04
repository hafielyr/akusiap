using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;

namespace Akusiap.Infrastructure.Persistence.D1;

/// <summary>
/// ADO.NET over the D1 gateway, for EF Core's SQLite provider (CF-02, D-148). D1 has no interactive transactions, so a
/// transaction here buffers its writes and sends them as one atomic D1 batch on commit; reads inside it run at once
/// and see only committed rows. That suits EF Core's <c>SaveChanges</c> (writes only, with app-made ids, D-146).
/// </summary>
public sealed class D1Connection(D1Client client) : DbConnection
{
    private ConnectionState _state = ConnectionState.Closed;

    internal D1Client Client { get; } = client ?? throw new ArgumentNullException(nameof(client));

    internal D1Transaction? CurrentTransaction { get; set; }

    /// <summary>
    /// What EF Core's SQLite provider reads from the connection string: an in-memory database, so it never looks for a
    /// file. The real target is the gateway.
    /// </summary>
    [AllowNull]
    public override string ConnectionString
    {
        get => "Data Source=:memory:";
        set { }
    }

    public override string Database => "main";

    public override string DataSource => "d1";

    public override string ServerVersion => "3.45.0";

    public override ConnectionState State => _state;

    public override void ChangeDatabase(string databaseName) => throw new NotSupportedException("D1 has one database per binding.");

    public override void Open() => _state = ConnectionState.Open;

    public override void Close()
    {
        CurrentTransaction?.Discard();
        _state = ConnectionState.Closed;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        if (CurrentTransaction is not null)
        {
            throw new InvalidOperationException("A D1 transaction is already open on this connection.");
        }

        return CurrentTransaction = new D1Transaction(this);
    }

    protected override DbCommand CreateDbCommand() => new D1Command { Connection = this };
}

/// <summary>Writes waiting for commit; committing sends them to D1 as one batch.</summary>
internal sealed class D1Transaction : DbTransaction
{
    private readonly D1Connection _connection;
    private readonly List<D1Statement> _writes = [];
    private readonly Dictionary<string, int> _savepoints = new(StringComparer.Ordinal);
    private bool _done;

    internal D1Transaction(D1Connection connection) => _connection = connection;

    public override IsolationLevel IsolationLevel => IsolationLevel.Serializable;

    /// <summary>Savepoints mark a place in the buffered writes; rolling back to one drops the writes after it.</summary>
    public override bool SupportsSavepoints => true;

    protected override DbConnection DbConnection => _connection;

    public override void Commit() => CommitAsync().GetAwaiter().GetResult();

    public override async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_done)
        {
            throw new InvalidOperationException("This D1 transaction has already been committed or rolled back.");
        }

        try
        {
            if (_writes.Count > 0)
            {
                await _connection.Client.BatchAsync(_writes, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            Discard();
        }
    }

    public override void Rollback() => Discard();

    public override Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        Discard();
        return Task.CompletedTask;
    }

    public override void Save(string savepointName)
    {
        ThrowIfDone();
        _savepoints[savepointName] = _writes.Count;
    }

    public override void Rollback(string savepointName)
    {
        ThrowIfDone();
        if (!_savepoints.TryGetValue(savepointName, out var count))
        {
            throw new InvalidOperationException($"No savepoint named '{savepointName}' in this D1 transaction.");
        }

        _writes.RemoveRange(count, _writes.Count - count);
    }

    public override void Release(string savepointName) => _savepoints.Remove(savepointName);

    internal void Apply(D1SavepointAction action, string name)
    {
        switch (action)
        {
            case D1SavepointAction.Create:
                Save(name);
                break;
            case D1SavepointAction.Release:
                Release(name);
                break;
            default:
                Rollback(name);
                break;
        }
    }

    private void ThrowIfDone()
    {
        if (_done)
        {
            throw new InvalidOperationException("This D1 transaction has already been committed or rolled back.");
        }
    }

    internal void Buffer(D1Statement statement)
    {
        ThrowIfDone();
        _writes.Add(statement);
    }

    internal void Discard()
    {
        _writes.Clear();
        _savepoints.Clear();
        _done = true;
        if (_connection.CurrentTransaction == this)
        {
            _connection.CurrentTransaction = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        Discard();
        base.Dispose(disposing);
    }
}

/// <summary>One statement for D1; reads run at once, writes inside a transaction wait for its commit.</summary>
internal sealed class D1Command : DbCommand
{
    private readonly D1ParameterCollection _parameters = new();

    [AllowNull]
    public override string CommandText { get; set; } = string.Empty;

    public override int CommandTimeout { get; set; } = 30;

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override bool DesignTimeVisible { get; set; }

    public override UpdateRowSource UpdatedRowSource { get; set; }

    protected override DbConnection? DbConnection { get; set; }

    protected override DbParameterCollection DbParameterCollection => _parameters;

    protected override DbTransaction? DbTransaction { get; set; }

    private D1Connection Owner => DbConnection as D1Connection ?? throw new InvalidOperationException("The command has no D1 connection.");

    public override void Cancel()
    {
    }

    public override void Prepare()
    {
    }

    /// <summary>D1 rejects savepoint statements; the open transaction keeps them over its buffered writes instead.</summary>
    private bool HandledSavepoint()
    {
        if (D1Sql.Savepoint(CommandText) is not { } savepoint)
        {
            return false;
        }

        var transaction = Owner.CurrentTransaction ?? throw new D1Exception("Savepoints need an open transaction on D1: " + CommandText);
        transaction.Apply(savepoint.Action, savepoint.Name);
        return true;
    }

    // EF Core's SQLite type mappings configure SqliteParameter (for example SqliteType.Text for Guids).
    protected override DbParameter CreateDbParameter() => new SqliteParameter();

    public override int ExecuteNonQuery() => ExecuteNonQueryAsync(CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>The changed row count; -1 for a write buffered in a transaction (known only at commit).</summary>
    public override async Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        if (HandledSavepoint())
        {
            return 0;
        }

        var statement = D1Sql.Bind(CommandText, _parameters);
        var kind = D1Sql.Classify(CommandText);
        if (Owner.CurrentTransaction is { } transaction && kind != D1StatementKind.Read)
        {
            transaction.Buffer(statement);
            return -1;
        }

        return await Owner.Client.RunAsync(statement, cancellationToken).ConfigureAwait(false);
    }

    public override object? ExecuteScalar() => ExecuteScalarAsync(CancellationToken.None).GetAwaiter().GetResult();

    public override async Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        await using var reader = await ExecuteDbDataReaderAsync(CommandBehavior.Default, cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? reader.GetValue(0) : null;
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        ExecuteDbDataReaderAsync(behavior, CancellationToken.None).GetAwaiter().GetResult();

    protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        if (HandledSavepoint())
        {
            return new D1DataReader([], [], recordsAffected: 0);
        }

        var statement = D1Sql.Bind(CommandText, _parameters);
        var kind = D1Sql.Classify(CommandText);
        if (Owner.CurrentTransaction is { } transaction && kind != D1StatementKind.Read)
        {
            switch (kind)
            {
                case D1StatementKind.WriteReturningOne:
                    // EF Core checks that the row it updated or deleted was there. Inside a batch that can only be
                    // known at commit, so the expected row is reported now (no concurrency tokens are used, D-148).
                    transaction.Buffer(statement);
                    return new D1DataReader(["1"], [[1L]], recordsAffected: 1);
                case D1StatementKind.WriteReturningValues:
                    throw new D1Exception(
                        "A write that reads back database-generated values can't run inside a D1 transaction; generate the " +
                        "value in the app (AppIdGenerator) or drop the database default: " + CommandText);
                default:
                    transaction.Buffer(statement);
                    return new D1DataReader([], [], recordsAffected: -1);
            }
        }

        var rows = await Owner.Client.QueryAsync(statement, cancellationToken).ConfigureAwait(false);
        return new D1DataReader(rows.Columns, rows.Rows, kind == D1StatementKind.Read ? -1 : rows.Rows.Count);
    }
}

internal sealed class D1ParameterCollection : DbParameterCollection
{
    private readonly List<DbParameter> _items = [];

    public override int Count => _items.Count;

    public override object SyncRoot => ((ICollection)_items).SyncRoot;

    public override int Add(object value)
    {
        _items.Add(AsParameter(value));
        return _items.Count - 1;
    }

    public override void AddRange(Array values)
    {
        ArgumentNullException.ThrowIfNull(values);
        foreach (var value in values)
        {
            Add(value);
        }
    }

    public override void Clear() => _items.Clear();

    public override bool Contains(object value) => value is DbParameter p && _items.Contains(p);

    public override bool Contains(string value) => IndexOf(value) >= 0;

    public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    public override IEnumerator GetEnumerator() => _items.GetEnumerator();

    public override int IndexOf(object value) => value is DbParameter p ? _items.IndexOf(p) : -1;

    public override int IndexOf(string parameterName) =>
        _items.FindIndex(p => string.Equals(p.ParameterName.TrimStart('@', ':', '$'), parameterName?.TrimStart('@', ':', '$'), StringComparison.OrdinalIgnoreCase));

    public override void Insert(int index, object value) => _items.Insert(index, AsParameter(value));

    public override void Remove(object value)
    {
        if (value is DbParameter p)
        {
            _items.Remove(p);
        }
    }

    public override void RemoveAt(int index) => _items.RemoveAt(index);

    public override void RemoveAt(string parameterName) => _items.RemoveAt(IndexOf(parameterName));

    protected override DbParameter GetParameter(int index) => _items[index];

    protected override DbParameter GetParameter(string parameterName) => _items[IndexOf(parameterName)];

    protected override void SetParameter(int index, DbParameter value) => _items[index] = value;

    protected override void SetParameter(string parameterName, DbParameter value) => _items[IndexOf(parameterName)] = value;

    private static DbParameter AsParameter(object value) =>
        value as DbParameter ?? throw new ArgumentException("Only DbParameter values can be added.", nameof(value));
}
