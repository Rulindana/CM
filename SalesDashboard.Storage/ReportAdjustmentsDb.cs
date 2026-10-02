using Microsoft.Data.Sqlite;

namespace SalesDashboard.Storage;

public sealed class ReportAdjustmentsDb
{
    private readonly string _dbPath;

    public ReportAdjustmentsDb(string dbPath)
    {
        _dbPath = dbPath;
    }

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
CREATE TABLE IF NOT EXISTS department_week_adjustments (
  department_id INTEGER NOT NULL,
  start_date TEXT NOT NULL,
  momo_charges REAL NOT NULL DEFAULT 0,
  expenses_weekly REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department_id, start_date)
);

CREATE TABLE IF NOT EXISTS department_month_adjustments (
  department_id INTEGER NOT NULL,
  year_month TEXT NOT NULL,
  rent REAL NOT NULL DEFAULT 0,
  payroll REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department_id, year_month)
);

CREATE TABLE IF NOT EXISTS bakery_week_adjustments (
  start_date TEXT PRIMARY KEY,
  momo_charges REAL NOT NULL DEFAULT 0,
  expenses_weekly REAL NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS bakery_month_adjustments (
  year_month TEXT PRIMARY KEY,
  rent REAL NOT NULL DEFAULT 0,
  payroll REAL NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS cafe_week_adjustments (
  start_date TEXT PRIMARY KEY,
  momo_charges REAL NOT NULL DEFAULT 0,
  expenses_weekly REAL NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS cafe_month_adjustments (
  year_month TEXT PRIMARY KEY,
  rent REAL NOT NULL DEFAULT 0,
  payroll REAL NOT NULL DEFAULT 0
);
";
        command.ExecuteNonQuery();

        MigrateLegacyAdjustments(connection);
        MigrateMonthAdjustmentSources(connection);
    }

    private static void MigrateMonthAdjustmentSources(SqliteConnection connection)
    {
        // Add rent_source and payroll_source columns if missing (0 = cash, >0 = bank id)
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(department_month_adjustments);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) existing.Add(reader.GetString(1));
        }
        void AddCol(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE department_month_adjustments ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
        }
        AddCol("rent_source", "rent_source INTEGER NOT NULL DEFAULT 0");
        AddCol("payroll_source", "payroll_source INTEGER NOT NULL DEFAULT 0");
    }

    // Back-compat overloads (older call sites were Bakery-only and didn't pass department_id).
    // These default to the "Bakery" department if present, otherwise the first department.
    public (decimal momoCharges, decimal expensesWeekly) GetWeekAdjustments(DateOnly start)
        => GetWeekAdjustments(GetDefaultDepartmentIdForLegacy("Bakery"), start);

    public bool HasWeekAdjustments(DateOnly start)
        => HasWeekAdjustments(GetDefaultDepartmentIdForLegacy("Bakery"), start);

    public void UpsertWeekAdjustments(DateOnly start, decimal momoCharges, decimal expensesWeekly)
        => UpsertWeekAdjustments(GetDefaultDepartmentIdForLegacy("Bakery"), start, momoCharges, expensesWeekly);

    public (decimal rent, decimal payroll, long rentSource, long payrollSource) GetMonthAdjustments(int year, int month)
        => GetMonthAdjustments(GetDefaultDepartmentIdForLegacy("Bakery"), year, month);

    public bool HasMonthAdjustments(int year, int month)
        => HasMonthAdjustments(GetDefaultDepartmentIdForLegacy("Bakery"), year, month);

    public void UpsertMonthAdjustments(int year, int month, decimal rent, decimal payroll, long rentSource = 0, long payrollSource = 0)
        => UpsertMonthAdjustments(GetDefaultDepartmentIdForLegacy("Bakery"), year, month, rent, payroll, rentSource, payrollSource);

    public (decimal momoCharges, decimal expensesWeekly) GetCafeWeekAdjustments(DateOnly start)
        => GetWeekAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), start);

    public bool HasCafeWeekAdjustments(DateOnly start)
        => HasWeekAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), start);

    public void UpsertCafeWeekAdjustments(DateOnly start, decimal momoCharges, decimal expensesWeekly)
        => UpsertWeekAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), start, momoCharges, expensesWeekly);

    public IReadOnlyList<(DateOnly startDate, decimal momoCharges, decimal expensesWeekly)> ListCafeWeekAdjustments(DateOnly start, DateOnly end)
        => ListWeekAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), start, end);

    public (decimal rent, decimal payroll, long rentSource, long payrollSource) GetCafeMonthAdjustments(int year, int month)
        => GetMonthAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), year, month);

    public bool HasCafeMonthAdjustments(int year, int month)
        => HasMonthAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), year, month);

    public void UpsertCafeMonthAdjustments(int year, int month, decimal rent, decimal payroll, long rentSource = 0, long payrollSource = 0)
        => UpsertMonthAdjustments(GetDefaultDepartmentIdForLegacy("Cafe"), year, month, rent, payroll, rentSource, payrollSource);

    public (decimal momoCharges, decimal expensesWeekly) GetWeekAdjustments(long departmentId, DateOnly start)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT momo_charges, expenses_weekly FROM department_week_adjustments WHERE department_id = $dept AND start_date = $d;";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (0m, 0m);
        return (reader.GetDecimal(0), reader.GetDecimal(1));
    }

    public bool HasWeekAdjustments(long departmentId, DateOnly start)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM department_week_adjustments WHERE department_id = $dept AND start_date = $d LIMIT 1;";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        return command.ExecuteScalar() is not null;
    }

    public void UpsertWeekAdjustments(long departmentId, DateOnly start, decimal momoCharges, decimal expensesWeekly)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO department_week_adjustments (department_id, start_date, momo_charges, expenses_weekly)
VALUES ($dept, $d, $m, $e)
ON CONFLICT(department_id, start_date) DO UPDATE SET momo_charges=excluded.momo_charges, expenses_weekly=excluded.expenses_weekly;
";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$m", momoCharges);
        command.Parameters.AddWithValue("$e", expensesWeekly);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<(DateOnly startDate, decimal momoCharges, decimal expensesWeekly)> ListWeekAdjustments(long departmentId, DateOnly start, DateOnly end)
    {
        if (end < start) (start, end) = (end, start);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT start_date, momo_charges, expenses_weekly
FROM department_week_adjustments
WHERE department_id = $dept AND start_date >= $start AND start_date <= $end
ORDER BY start_date;
";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$start", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$end", end.ToString("yyyy-MM-dd"));
        var results = new List<(DateOnly, decimal, decimal)>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add((DateOnly.Parse(reader.GetString(0)), reader.GetDecimal(1), reader.GetDecimal(2)));
        }
        return results;
    }

    public (decimal rent, decimal payroll, long rentSource, long payrollSource) GetMonthAdjustments(long departmentId, int year, int month)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT rent, payroll, rent_source, payroll_source FROM department_month_adjustments WHERE department_id = $dept AND year_month = $k;";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$k", key);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (0m, 0m, 0L, 0L);
        return (reader.GetDecimal(0), reader.GetDecimal(1), reader.GetInt64(2), reader.GetInt64(3));
    }

    public bool HasMonthAdjustments(long departmentId, int year, int month)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM department_month_adjustments WHERE department_id = $dept AND year_month = $k LIMIT 1;";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$k", key);
        return command.ExecuteScalar() is not null;
    }

    public void UpsertMonthAdjustments(long departmentId, int year, int month, decimal rent, decimal payroll, long rentSource = 0, long payrollSource = 0)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO department_month_adjustments (department_id, year_month, rent, payroll, rent_source, payroll_source)
VALUES ($dept, $k, $r, $p, $rs, $ps)
ON CONFLICT(department_id, year_month) DO UPDATE SET rent=excluded.rent, payroll=excluded.payroll, rent_source=excluded.rent_source, payroll_source=excluded.payroll_source;
";
        command.Parameters.AddWithValue("$dept", departmentId);
        command.Parameters.AddWithValue("$k", key);
        command.Parameters.AddWithValue("$r", rent);
        command.Parameters.AddWithValue("$p", payroll);
        command.Parameters.AddWithValue("$rs", rentSource);
        command.Parameters.AddWithValue("$ps", payrollSource);
        command.ExecuteNonQuery();
    }

    // Back-compat API for older call sites (Cafe used to have separate tables).
    public (decimal momoCharges, decimal expensesWeekly) GetCafeWeekAdjustments(long departmentId, DateOnly start) => GetWeekAdjustments(departmentId, start);
    public bool HasCafeWeekAdjustments(long departmentId, DateOnly start) => HasWeekAdjustments(departmentId, start);
    public void UpsertCafeWeekAdjustments(long departmentId, DateOnly start, decimal momoCharges, decimal expensesWeekly) => UpsertWeekAdjustments(departmentId, start, momoCharges, expensesWeekly);
    public (decimal rent, decimal payroll, long rentSource, long payrollSource) GetCafeMonthAdjustments(long departmentId, int year, int month) => GetMonthAdjustments(departmentId, year, month);
    public bool HasCafeMonthAdjustments(long departmentId, int year, int month) => HasMonthAdjustments(departmentId, year, month);
    public void UpsertCafeMonthAdjustments(long departmentId, int year, int month, decimal rent, decimal payroll, long rentSource = 0, long payrollSource = 0) => UpsertMonthAdjustments(departmentId, year, month, rent, payroll, rentSource, payrollSource);

    private long GetDefaultDepartmentIdForLegacy(string preferredName)
    {
        using var connection = Open();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT id FROM departments WHERE lower(name)=lower($n) LIMIT 1;";
            cmd.Parameters.AddWithValue("$n", preferredName);
            var v = cmd.ExecuteScalar();
            if (v is long l) return l;
            if (v is int i) return i;
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT id FROM departments ORDER BY id LIMIT 1;";
            var v = cmd.ExecuteScalar();
            if (v is long l) return l;
            if (v is int i) return i;
        }

        return 0;
    }

    private static void MigrateLegacyAdjustments(SqliteConnection connection)
    {
        // If we've already migrated, skip.
        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT 1 FROM settings WHERE key='migration.adjustments.per_department.done' LIMIT 1;";
            if (check.ExecuteScalar() is not null) return;
        }

        static long? FindDepartmentId(SqliteConnection connection, string name)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT id FROM departments WHERE lower(name)=lower($n) LIMIT 1;";
            cmd.Parameters.AddWithValue("$n", name);
            var v = cmd.ExecuteScalar();
            if (v is long l) return l;
            if (v is int i) return i;
            return null;
        }

        var bakeryId = FindDepartmentId(connection, "Bakery");
        var cafeId = FindDepartmentId(connection, "Cafe");

        if (bakeryId.HasValue)
        {
            using var copyW = connection.CreateCommand();
            copyW.CommandText = @"
INSERT OR IGNORE INTO department_week_adjustments (department_id, start_date, momo_charges, expenses_weekly)
SELECT $dept, start_date, momo_charges, expenses_weekly FROM bakery_week_adjustments;
";
            copyW.Parameters.AddWithValue("$dept", bakeryId.Value);
            copyW.ExecuteNonQuery();

            using var copyM = connection.CreateCommand();
            copyM.CommandText = @"
INSERT OR IGNORE INTO department_month_adjustments (department_id, year_month, rent, payroll)
SELECT $dept, year_month, rent, payroll FROM bakery_month_adjustments;
";
            copyM.Parameters.AddWithValue("$dept", bakeryId.Value);
            copyM.ExecuteNonQuery();
        }

        if (cafeId.HasValue)
        {
            using var copyW = connection.CreateCommand();
            copyW.CommandText = @"
INSERT OR IGNORE INTO department_week_adjustments (department_id, start_date, momo_charges, expenses_weekly)
SELECT $dept, start_date, momo_charges, expenses_weekly FROM cafe_week_adjustments;
";
            copyW.Parameters.AddWithValue("$dept", cafeId.Value);
            copyW.ExecuteNonQuery();

            using var copyM = connection.CreateCommand();
            copyM.CommandText = @"
INSERT OR IGNORE INTO department_month_adjustments (department_id, year_month, rent, payroll)
SELECT $dept, year_month, rent, payroll FROM cafe_month_adjustments;
";
            copyM.Parameters.AddWithValue("$dept", cafeId.Value);
            copyM.ExecuteNonQuery();
        }

        using (var mark = connection.CreateCommand())
        {
            mark.CommandText = @"
INSERT INTO settings (key, value) VALUES ('migration.adjustments.per_department.done', '1')
ON CONFLICT(key) DO UPDATE SET value='1';
";
            mark.ExecuteNonQuery();
        }
    }

    private SqliteConnection Open()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}
