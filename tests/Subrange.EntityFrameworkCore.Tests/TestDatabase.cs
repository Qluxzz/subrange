using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Subrange.EntityFrameworkCore.ReferencedTypes;
using Subranges;

// Outside the Subranges namespaces, so AddSubranges is only found the way an application finds it.
namespace Subrange.EntityFrameworkCore.Tests;

[Subrange<byte>(1, 7)]
public sealed partial record Key;

[Subrange<int>(1, 65535)]
public sealed partial record Port;

[Subrange<decimal>(0.01, 1000)]
public sealed partial record Price;

[Subrange<double>(-50, 200)]
public sealed partial record Temperature;

[Subrange<int>(1, 10)]
public sealed partial record Overridden;

public sealed class Device
{
    public int Id { get; set; }
    public required Key Key { get; set; }
    public required Port Port { get; set; }
    public Port? Fallback { get; set; }
    public required Price Price { get; set; }
    public required Temperature Heat { get; set; }
    public required Overridden Overridden { get; set; }
    public required Floor Floor { get; set; }
}

public sealed class ApplicationValueConverterSelector(
    ValueConverterSelectorDependencies dependencies
) : ValueConverterSelector(dependencies);

public sealed class TestContext(SqliteConnection connection) : DbContext
{
    public DbSet<Device> Devices => Set<Device>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder
            .UseSqlite(connection)
            // Proves AddSubranges leaves EF Core's services free for an application's own use.
            .ReplaceService<IValueConverterSelector, ApplicationValueConverterSelector>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddSubranges();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder
            .Entity<Device>()
            .Property(d => d.Overridden)
            .HasConversion(o => o.Value.ToString(), s => Overridden.Parse(int.Parse(s)));
}

// A fresh in-memory SQLite database, alive as long as this is.
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private TestDatabase() { }

    public static async Task<TestDatabase> Create(CancellationToken cancellationToken)
    {
        var database = new TestDatabase();
        await database._connection.OpenAsync(cancellationToken);
        await using var context = database.Context();
        await context.Database.EnsureCreatedAsync(cancellationToken);
        return database;
    }

    public TestContext Context() => new(_connection);

    public async Task<object?> Scalar(string sql, CancellationToken cancellationToken)
    {
        await using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
