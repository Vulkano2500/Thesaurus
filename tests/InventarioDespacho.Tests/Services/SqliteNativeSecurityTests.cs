using Microsoft.Data.Sqlite;
using Xunit;

namespace InventarioDespacho.Tests.Services;

public class SqliteNativeSecurityTests
{
    [Fact]
    public void NativeSqliteVersionIsAtLeast3502()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT sqlite_version();";
        var actual = Assert.IsType<string>(command.ExecuteScalar());
        Assert.True(Version.TryParse(actual, out var version),
            $"Unrecognized SQLite version: {actual}");
        Assert.True(version is not null && version.CompareTo(new Version(3, 50, 2)) >= 0,
            $"SQLite {actual} is below the minimum 3.50.2 for CVE-2025-6965.");
    }
}
