using Microsoft.Data.Sqlite;

namespace SalesDashboard.Storage;

public sealed class CompanyRegistryDb
{
    private readonly string _dbPath;

    public CompanyRegistryDb(string dbPath)
    {
        _dbPath = dbPath;
    }

    public sealed class CompanyRow
    {
        public CompanyRow(long id, string name, string category, string dbPath, bool active)
        {
            Id = id;
            Name = name;
            Category = category;
            DbPath = dbPath;
            Active = active;
        }

        public long Id { get; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string DbPath { get; set; }
        public bool Active { get; set; }
    }

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
PRAGMA journal_mode = WAL;

CREATE TABLE IF NOT EXISTS companies (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  name TEXT NOT NULL,
  category TEXT NOT NULL,
  db_path TEXT NOT NULL,
  active INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS settings (
  key TEXT PRIMARY KEY,
  value TEXT NOT NULL
);
";
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<CompanyRow> ListCompanies()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT id, name, category, db_path, active
FROM companies
ORDER BY id;";
        using var reader = command.ExecuteReader();
        var list = new List<CompanyRow>();
        while (reader.Read())
        {
            list.Add(new CompanyRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4) != 0));
        }
        return list;
    }

    public CompanyRow? GetCompany(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT id, name, category, db_path, active
FROM companies
WHERE id = $id
LIMIT 1;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return new CompanyRow(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4) != 0);
    }

    public CompanyRow? GetActiveCompany()
    {
        var activeIdText = GetSetting("active_company_id");
        if (long.TryParse(activeIdText, out var activeId))
        {
            var activeById = GetCompany(activeId);
            if (activeById is not null)
            {
                return activeById;
            }
        }

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT id, name, category, db_path, active
FROM companies
WHERE active = 1
ORDER BY id
LIMIT 1;";
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return new CompanyRow(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4) != 0);
    }

    public CompanyRow InsertCompany(string name, string category, string dbPath, bool active = true)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO companies (name, category, db_path, active)
VALUES ($name, $category, $dbPath, $active);
SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$dbPath", dbPath);
        command.Parameters.AddWithValue("$active", active ? 1 : 0);
        var id = (long)command.ExecuteScalar()!;
        if (active)
        {
            SetActiveCompany(id);
        }
        return new CompanyRow(id, name, category, dbPath, active);
    }

    public void UpdateCompany(long id, string name, string category, string dbPath, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE companies
SET name = $name,
    category = $category,
    db_path = $dbPath,
    active = $active
WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$dbPath", dbPath);
        command.Parameters.AddWithValue("$active", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void DeleteCompany(long id)
    {
        var wasActive = string.Equals(GetSetting("active_company_id"), id.ToString(), StringComparison.OrdinalIgnoreCase);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM companies WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();

        if (wasActive)
        {
            var nextActive = ListCompanies().FirstOrDefault();
            if (nextActive is not null)
            {
                SetActiveCompany(nextActive.Id);
            }
            else
            {
                ClearActiveCompany();
            }
        }
    }

    public void SetActiveCompany(long id)
    {
        SetSetting("active_company_id", id.ToString());
        using var connection = Open();
        using var tx = connection.BeginTransaction();
        using (var clear = connection.CreateCommand())
        {
            clear.Transaction = tx;
            clear.CommandText = "UPDATE companies SET active = 0;";
            clear.ExecuteNonQuery();
        }
        using (var set = connection.CreateCommand())
        {
            set.Transaction = tx;
            set.CommandText = "UPDATE companies SET active = 1 WHERE id = $id;";
            set.Parameters.AddWithValue("$id", id);
            set.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public void ClearActiveCompany()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM settings WHERE key='active_company_id';";
        command.ExecuteNonQuery();
    }

    public string? GetSetting(string key)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key=$k LIMIT 1;";
        command.Parameters.AddWithValue("$k", key);
        var value = command.ExecuteScalar();
        return value?.ToString();
    }

    public void SetSetting(string key, string value)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO settings (key, value) VALUES ($k, $v)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
        command.Parameters.AddWithValue("$k", key);
        command.Parameters.AddWithValue("$v", value);
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection;
    }
}
