namespace HalisahaApi.Infrastructure;

using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;

static class DatabaseInitializer
{
    public static void EnsureDatabaseSchema(HalisahaDbContext db)
    {
        AddColumnIfMissing(db, "MatchSettings", "RefereeName", @"ALTER TABLE ""MatchSettings"" ADD COLUMN ""RefereeName"" TEXT NOT NULL DEFAULT '';");
        AddColumnIfMissing(db, "MatchSettings", "MatchDurationSeconds", @"ALTER TABLE ""MatchSettings"" ADD COLUMN ""MatchDurationSeconds"" INTEGER NOT NULL DEFAULT 0;");
        AddColumnIfMissing(db, "Players", "Goals", @"ALTER TABLE ""Players"" ADD COLUMN ""Goals"" INTEGER NOT NULL DEFAULT 0;");
        AddColumnIfMissing(db, "Players", "Assists", @"ALTER TABLE ""Players"" ADD COLUMN ""Assists"" INTEGER NOT NULL DEFAULT 0;");
        AddColumnIfMissing(db, "Players", "YellowCards", @"ALTER TABLE ""Players"" ADD COLUMN ""YellowCards"" INTEGER NOT NULL DEFAULT 0;");
        AddColumnIfMissing(db, "Players", "RedCards", @"ALTER TABLE ""Players"" ADD COLUMN ""RedCards"" INTEGER NOT NULL DEFAULT 0;");
        AddColumnIfMissing(db, "AuthUsers", "Role", @"ALTER TABLE ""AuthUsers"" ADD COLUMN ""Role"" TEXT NOT NULL DEFAULT 'user';");
        AddColumnIfMissing(db, "MatchSettings", "OwnerUsername", @"ALTER TABLE ""MatchSettings"" ADD COLUMN ""OwnerUsername"" TEXT NULL;");
        AddColumnIfMissing(db, "MatchHistory", "CreatedBy", @"ALTER TABLE ""MatchHistory"" ADD COLUMN ""CreatedBy"" TEXT NULL;");
        CreateUsersTableIfMissing(db);
        CreateSessionsTableIfMissing(db);
        CreateAuditTableIfMissing(db);
        CreateEventsTableIfMissing(db);
        CreateMatchHistoryTableIfMissing(db);
    }

    private static void AddColumnIfMissing(HalisahaDbContext db, string tableName, string columnName, string sql)
    {
        if (TableHasColumn(db, tableName, columnName))
        {
            return;
        }

        try
        {
            db.Database.ExecuteSqlRaw(sql);
        }
        catch (Exception exception) when (exception.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase))
        {
        }
    }

    private static bool TableHasColumn(HalisahaDbContext db, string tableName, string columnName)
    {
        var connection = db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            connection.Open();
        }

        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info(\"{tableName}\");";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var existingColumn = reader.GetString(1);
                if (string.Equals(existingColumn, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            if (shouldClose)
            {
                connection.Close();
            }
        }
    }

    private static void CreateUsersTableIfMissing(HalisahaDbContext db)
    {
        try
        {
            db.Database.ExecuteSqlRaw(@"CREATE TABLE IF NOT EXISTS ""AuthUsers"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_AuthUsers"" PRIMARY KEY AUTOINCREMENT,
    ""Username"" TEXT NOT NULL,
    ""NormalizedUsername"" TEXT NOT NULL,
    ""PasswordHash"" TEXT NOT NULL,
    ""Role"" TEXT NOT NULL DEFAULT 'user',
    ""CreatedAt"" TEXT NOT NULL
);");
            db.Database.ExecuteSqlRaw(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_AuthUsers_NormalizedUsername"" ON ""AuthUsers"" (""NormalizedUsername"");");
        }
        catch
        {
        }
    }

    private static void CreateSessionsTableIfMissing(HalisahaDbContext db)
    {
        try
        {
            db.Database.ExecuteSqlRaw(@"CREATE TABLE IF NOT EXISTS ""AuthSessions"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_AuthSessions"" PRIMARY KEY AUTOINCREMENT,
    ""Username"" TEXT NOT NULL,
    ""TokenHash"" TEXT NOT NULL,
    ""CreatedAt"" TEXT NOT NULL,
    ""ExpiresAt"" TEXT NOT NULL,
    ""RevokedAt"" TEXT NULL
);");
            db.Database.ExecuteSqlRaw(@"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_AuthSessions_TokenHash"" ON ""AuthSessions"" (""TokenHash"");");
        }
        catch
        {
        }
    }

    private static void CreateAuditTableIfMissing(HalisahaDbContext db)
    {
        try
        {
            db.Database.ExecuteSqlRaw(@"CREATE TABLE IF NOT EXISTS ""AuthAuditLogs"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_AuthAuditLogs"" PRIMARY KEY AUTOINCREMENT,
    ""Username"" TEXT NOT NULL,
    ""Action"" TEXT NOT NULL,
    ""Success"" INTEGER NOT NULL,
    ""IpAddress"" TEXT NULL,
    ""Details"" TEXT NULL,
    ""CreatedAt"" TEXT NOT NULL
);");
        }
        catch
        {
        }
    }

    private static void CreateEventsTableIfMissing(HalisahaDbContext db)
    {
        try
        {
            db.Database.ExecuteSqlRaw(@"CREATE TABLE IF NOT EXISTS ""MatchEvents"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MatchEvents"" PRIMARY KEY AUTOINCREMENT,
    ""Type"" TEXT NOT NULL,
    ""Message"" TEXT NOT NULL,
    ""PlayerId"" TEXT NULL,
    ""PlayerName"" TEXT NULL,
    ""Team"" TEXT NULL,
    ""CreatedAt"" TEXT NOT NULL
);");
        }
        catch
        {
        }
    }

    private static void CreateMatchHistoryTableIfMissing(HalisahaDbContext db)
    {
        try
        {
            db.Database.ExecuteSqlRaw(@"CREATE TABLE IF NOT EXISTS ""MatchHistory"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MatchHistory"" PRIMARY KEY AUTOINCREMENT,
    ""CreatedAt"" TEXT NOT NULL,
    ""TeamAName"" TEXT NOT NULL,
    ""TeamBName"" TEXT NOT NULL,
    ""RefereeName"" TEXT NULL,
    ""ScoreA"" INTEGER NOT NULL,
    ""ScoreB"" INTEGER NOT NULL,
    ""CreatedBy"" TEXT NULL,
    ""PayloadJson"" TEXT NOT NULL
);");
        }
        catch
        {
        }
    }
}
