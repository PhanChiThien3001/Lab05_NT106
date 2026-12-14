using LabMail.Core;
using Microsoft.Data.Sqlite;

namespace LabMail.Infrastructure;

/// <summary>
/// Lưu món ăn bằng SQLite. Schema có phiên bản (PRAGMA user_version) để migration an toàn, không làm mất dữ liệu cũ.
/// Chống nhập trùng: bảng ProcessedMessages (khóa = Message-ID) + chỉ mục UNIQUE (SourceMessageKey, SourceLine).
/// </summary>
public sealed class SqliteDishRepository : IContributionStore
{
    private const int CurrentSchemaVersion = 1;
    private readonly string _connectionString;

    public SqliteDishRepository(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false }.ToString();
        Migrate();
    }

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_connectionString);
        c.Open();
        return c;
    }

    private void Migrate()
    {
        using var conn = Open();
        int version = Convert.ToInt32(Scalar(conn, null, "PRAGMA user_version;"));
        if (version >= CurrentSchemaVersion) return;

        using var tx = conn.BeginTransaction();
        if (version < 1)
        {
            Exec(conn, tx, @"CREATE TABLE IF NOT EXISTS Dishes(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                ImagePath TEXT NULL,
                Contributor TEXT NOT NULL,
                SourceMessageKey TEXT NULL,
                SourceLine INTEGER NULL,
                CreatedAtUtc TEXT NOT NULL);");
            Exec(conn, tx, @"CREATE UNIQUE INDEX IF NOT EXISTS UX_Dishes_Source
                ON Dishes(SourceMessageKey, SourceLine) WHERE SourceMessageKey IS NOT NULL;");
            Exec(conn, tx, @"CREATE TABLE IF NOT EXISTS ProcessedMessages(
                MessageKey TEXT PRIMARY KEY,
                ProcessedAtUtc TEXT NOT NULL,
                ImportedCount INTEGER NOT NULL);");
        }
        Exec(conn, tx, $"PRAGMA user_version = {CurrentSchemaVersion};");
        tx.Commit();
    }

    public bool IsMessageProcessed(string messageKey)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM ProcessedMessages WHERE MessageKey = $k LIMIT 1;";
        cmd.Parameters.AddWithValue("$k", messageKey);
        return cmd.ExecuteScalar() is not null;
    }

    public bool SaveMessage(string messageKey, IReadOnlyList<FoodContribution> items)
    {
        using var conn = Open();
        using var tx = conn.BeginTransaction();

        using (var mark = conn.CreateCommand())
        {
            mark.Transaction = tx;
            mark.CommandText = "INSERT OR IGNORE INTO ProcessedMessages(MessageKey, ProcessedAtUtc, ImportedCount) VALUES($k,$t,$n);";
            mark.Parameters.AddWithValue("$k", messageKey);
            mark.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
            mark.Parameters.AddWithValue("$n", items.Count);
            if (mark.ExecuteNonQuery() == 0) { tx.Rollback(); return false; }   // email này đã được nhập
        }

        foreach (var item in items)
            InsertDish(conn, tx, item);

        tx.Commit();    // hoặc tất cả được ghi, hoặc không gì cả
        return true;
    }

    public long AddManual(string name, string? imagePath, string contributor)
    {
        using var conn = Open();
        return InsertDish(conn, null, new FoodContribution(0, name, imagePath, contributor, null, null, DateTime.UtcNow));
    }

    private static long InsertDish(SqliteConnection conn, SqliteTransaction? tx, FoodContribution d)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Dishes(Name, ImagePath, Contributor, SourceMessageKey, SourceLine, CreatedAtUtc)
                            VALUES($n,$i,$c,$k,$l,$t); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", d.DishName);
        cmd.Parameters.AddWithValue("$i", (object?)d.ImagePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$c", d.Contributor);
        cmd.Parameters.AddWithValue("$k", (object?)d.MessageKey ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$l", (object?)d.LineNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$t", d.CreatedAtUtc.ToString("o"));
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    public IReadOnlyList<FoodContribution> GetAll() => Query("SELECT * FROM Dishes ORDER BY Id DESC;");

    /// <summary>Chọn ngẫu nhiên một món; tên, ảnh và người đóng góp luôn lấy từ cùng một dòng nên không bao giờ lệch nhau.</summary>
    public FoodContribution? GetRandom() => Query("SELECT * FROM Dishes ORDER BY RANDOM() LIMIT 1;").FirstOrDefault();

    /// <returns>Đường dẫn ảnh của món vừa xóa (để caller xóa file), hoặc null.</returns>
    public string? Delete(long id)
    {
        using var conn = Open();
        using var tx = conn.BeginTransaction();
        var path = Scalar(conn, tx, $"SELECT ImagePath FROM Dishes WHERE Id = {id};") as string;
        Exec(conn, tx, $"DELETE FROM Dishes WHERE Id = {id};");
        tx.Commit();
        return path;
    }

    private List<FoodContribution> Query(string sql)
    {
        var list = new List<FoodContribution>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new FoodContribution(
                r.GetInt64(r.GetOrdinal("Id")),
                r.GetString(r.GetOrdinal("Name")),
                r.IsDBNull(r.GetOrdinal("ImagePath")) ? null : r.GetString(r.GetOrdinal("ImagePath")),
                r.GetString(r.GetOrdinal("Contributor")),
                r.IsDBNull(r.GetOrdinal("SourceMessageKey")) ? null : r.GetString(r.GetOrdinal("SourceMessageKey")),
                r.IsDBNull(r.GetOrdinal("SourceLine")) ? null : r.GetInt32(r.GetOrdinal("SourceLine")),
                DateTime.Parse(r.GetString(r.GetOrdinal("CreatedAtUtc")), null, System.Globalization.DateTimeStyles.RoundtripKind)));
        }
        return list;
    }

    private static void Exec(SqliteConnection c, SqliteTransaction? tx, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static object? Scalar(SqliteConnection c, SqliteTransaction? tx, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        var v = cmd.ExecuteScalar();
        return v is DBNull ? null : v;
    }
}
