using Microsoft.EntityFrameworkCore;
using Subrange.EntityFrameworkCore.ReferencedTypes;

namespace Subrange.EntityFrameworkCore.Tests;

// Every subrange type must be stored as the plain number it holds, without registering it, and
// a stored value outside its bounds must never come back as an instance.
public class StorageTests
{
    private static CancellationToken CancellationToken =>
        Xunit.TestContext.Current.CancellationToken;

    private static Device NewDevice() =>
        new()
        {
            Key = Key.Parse(7),
            Port = Port.Parse(502),
            Price = Price.Parse(0.01m),
            Heat = Temperature.Parse(-50.0),
            Overridden = Overridden.Parse(3),
            Floor = Floor.Parse(-5),
        };

    [Fact]
    public async Task SubrangeValues_RoundTrip()
    {
        await using var database = await TestDatabase.Create(CancellationToken);
        await using (var context = database.Context())
        {
            context.Devices.Add(NewDevice());
            await context.SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.Context();
        var device = await reader.Devices.SingleAsync(CancellationToken);

        Assert.Equal(Key.Parse(7), device.Key);
        Assert.Equal(Port.Parse(502), device.Port);
        Assert.Null(device.Fallback);
        Assert.Equal(Price.Parse(0.01m), device.Price);
        Assert.Equal(Temperature.Parse(-50.0), device.Heat);
        Assert.Equal(Overridden.Parse(3), device.Overridden);
        Assert.Equal(Floor.Parse(-5), device.Floor);
    }

    [Fact]
    public async Task SubrangeValues_AreStoredAsTheNumberTheyHold()
    {
        await using var database = await TestDatabase.Create(CancellationToken);
        await using var context = database.Context();
        var device = NewDevice();
        device.Fallback = Port.Parse(503);
        context.Devices.Add(device);
        await context.SaveChangesAsync(CancellationToken);

        Assert.Equal(7L, await database.Scalar("SELECT Key FROM Devices", CancellationToken));
        Assert.Equal(
            503L,
            await database.Scalar("SELECT Fallback FROM Devices", CancellationToken)
        );
        Assert.Equal(-50.0, await database.Scalar("SELECT Heat FROM Devices", CancellationToken));
        Assert.Equal(-5L, await database.Scalar("SELECT Floor FROM Devices", CancellationToken));
    }

    [Fact]
    public async Task SubrangeTypes_AreScalarProperties_NotEntities()
    {
        await using var database = await TestDatabase.Create(CancellationToken);
        await using var context = database.Context();

        var device = context.Model.FindEntityType(typeof(Device));

        Assert.NotNull(device);
        Assert.Single(context.Model.GetEntityTypes());
        Assert.Equal(
            typeof(byte),
            device.GetProperty(nameof(Device.Key)).GetTypeMapping().Converter?.ProviderClrType
        );
        Assert.Equal(
            typeof(int),
            device.GetProperty(nameof(Device.Floor)).GetTypeMapping().Converter?.ProviderClrType
        );
        Assert.True(device.GetProperty(nameof(Device.Fallback)).IsNullable);
    }

    [Fact]
    public async Task SubrangeValues_CanBeFilteredOnInQueries()
    {
        await using var database = await TestDatabase.Create(CancellationToken);
        await using (var context = database.Context())
        {
            context.Devices.Add(NewDevice());
            await context.SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.Context();
        var key = Key.Parse(7);

        Assert.Equal(1, await reader.Devices.CountAsync(d => d.Key == key, CancellationToken));
    }

    [Fact]
    public async Task StoredValuesOutsideTheBounds_AreRejected_NeverRead()
    {
        await using var database = await TestDatabase.Create(CancellationToken);
        await using (var context = database.Context())
        {
            context.Devices.Add(NewDevice());
            await context.SaveChangesAsync(CancellationToken);
        }
        await database.Scalar("UPDATE Devices SET Key = 8", CancellationToken);

        await using var reader = database.Context();

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            reader.Devices.SingleAsync(CancellationToken)
        );
        Assert.Contains(Key.OutOfRangeMessage, exception.ToString());
    }

    [Fact]
    public async Task AnExplicitConversion_TakesPrecedence()
    {
        await using var database = await TestDatabase.Create(CancellationToken);
        await using var context = database.Context();
        context.Devices.Add(NewDevice());
        await context.SaveChangesAsync(CancellationToken);

        Assert.Equal(
            "3",
            await database.Scalar("SELECT Overridden FROM Devices", CancellationToken)
        );
    }
}
