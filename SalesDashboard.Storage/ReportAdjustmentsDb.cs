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
    }

    public (decimal momoCharges, decimal expensesWeekly) GetWeekAdjustments(DateOnly start)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT momo_charges, expenses_weekly FROM bakery_week_adjustments WHERE start_date = $d;";
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (0m, 0m);
        return (reader.GetDecimal(0), reader.GetDecimal(1));
    }

    public void UpsertWeekAdjustments(DateOnly start, decimal momoCharges, decimal expensesWeekly)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO bakery_week_adjustments (start_date, momo_charges, expenses_weekly)
VALUES ($d, $m, $e)
ON CONFLICT(start_date) DO UPDATE SET momo_charges=excluded.momo_charges, expenses_weekly=excluded.expenses_weekly;
";
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$m", momoCharges);
        command.Parameters.AddWithValue("$e", expensesWeekly);
        command.ExecuteNonQuery();
    }

    public (decimal rent, decimal payroll) GetMonthAdjustments(int year, int month)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT rent, payroll FROM bakery_month_adjustments WHERE year_month = $k;";
        command.Parameters.AddWithValue("$k", key);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (0m, 0m);
        return (reader.GetDecimal(0), reader.GetDecimal(1));
    }

    public void UpsertMonthAdjustments(int year, int month, decimal rent, decimal payroll)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO bakery_month_adjustments (year_month, rent, payroll)
VALUES ($k, $r, $p)
ON CONFLICT(year_month) DO UPDATE SET rent=excluded.rent, payroll=excluded.payroll;
";
        command.Parameters.AddWithValue("$k", key);
        command.Parameters.AddWithValue("$r", rent);
        command.Parameters.AddWithValue("$p", payroll);
        command.ExecuteNonQuery();
    }

    public (decimal momoCharges, decimal expensesWeekly) GetCafeWeekAdjustments(DateOnly start)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT momo_charges, expenses_weekly FROM cafe_week_adjustments WHERE start_date = $d;";
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (0m, 0m);
        return (reader.GetDecimal(0), reader.GetDecimal(1));
    }

    public void UpsertCafeWeekAdjustments(DateOnly start, decimal momoCharges, decimal expensesWeekly)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO cafe_week_adjustments (start_date, momo_charges, expenses_weekly)
VALUES ($d, $m, $e)
ON CONFLICT(start_date) DO UPDATE SET momo_charges=excluded.momo_charges, expenses_weekly=excluded.expenses_weekly;
";
        command.Parameters.AddWithValue("$d", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$m", momoCharges);
        command.Parameters.AddWithValue("$e", expensesWeekly);
        command.ExecuteNonQuery();
    }

    public (decimal rent, decimal payroll) GetCafeMonthAdjustments(int year, int month)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT rent, payroll FROM cafe_month_adjustments WHERE year_month = $k;";
        command.Parameters.AddWithValue("$k", key);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (0m, 0m);
        return (reader.GetDecimal(0), reader.GetDecimal(1));
    }

    public void UpsertCafeMonthAdjustments(int year, int month, decimal rent, decimal payroll)
    {
        var key = $"{year:D4}-{month:D2}";
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO cafe_month_adjustments (year_month, rent, payroll)
VALUES ($k, $r, $p)
ON CONFLICT(year_month) DO UPDATE SET rent=excluded.rent, payroll=excluded.payroll;
";
        command.Parameters.AddWithValue("$k", key);
        command.Parameters.AddWithValue("$r", rent);
        command.Parameters.AddWithValue("$p", payroll);
        command.ExecuteNonQuery();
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
