using System.Security.Cryptography;
using System.Text;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public static class MongoMigrationChecksum
{
    public static string Compute(string migrationSource)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(migrationSource);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(migrationSource)))
            .ToLowerInvariant();
    }
}
