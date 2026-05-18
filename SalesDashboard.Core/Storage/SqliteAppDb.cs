using Microsoft.Data.Sqlite;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Security;

namespace SalesDashboard.Core.Storage;

public sealed class SqliteAppDb
{
    private readonly string _dbPath;

    public SqliteAppDb(string dbPath)
    {
        _dbPath = dbPath;
    }

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
        using var connection = Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
        PRAGMA journal_mode = WAL;

        CREATE TABLE IF NOT EXISTS users (
          username TEXT PRIMARY KEY,
          password_hash TEXT NOT NULL,
          role INTEGER NOT NULL
        );

        CREATE TABLE IF NOT EXISTS shift_entries (
          department INTEGER NOT NULL,
          date TEXT NOT NULL,
          shift INTEGER NOT NULL,

          sales REAL NOT NULL,
          payouts REAL NOT NULL,
          opening REAL NOT NULL,
          over REAL NOT NULL,
          short REAL NOT NULL,
          deposits REAL NOT NULL,

          coffee REAL NOT NULL,
          delivery REAL NOT NULL,

          visa REAL NOT NULL,
          equity REAL NULL,
          bpr REAL NULL,
          im_bank REAL NULL,

          vubavuba_net_received REAL NULL,
          amafi_inkoko REAL NULL,

          PRIMARY KEY (department, date, shift)
        );
        """;
        command.ExecuteNonQuery();
    }

    public void EnsureUser(string username, string password, UserRole role)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
        INSERT INTO users (username, password_hash, role)
        VALUES ($username, $password_hash, $role)
        ON CONFLICT(username) DO NOTHING;
        """;
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$password_hash", PasswordHasher.Hash(password));
        command.Parameters.AddWithValue("$role", (int)role);
        command.ExecuteNonQuery();
    }

    public bool HasAnyUsers()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM users LIMIT 1;";
        using var reader = command.ExecuteReader();
        return reader.Read();
    }

    public (bool ok, UserRole role) Authenticate(string username, string password)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT password_hash, role FROM users WHERE username = $username;";
        command.Parameters.AddWithValue("$username", username);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return (false, default);
        }

        var hash = reader.GetString(0);
        var role = (UserRole)reader.GetInt32(1);
        return PasswordHasher.Verify(password, hash) ? (true, role) : (false, default);
    }

    public void UpsertShiftEntry(ShiftEntry entry)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
        INSERT INTO shift_entries (
          department, date, shift,
          sales, payouts, opening, over, short, deposits,
          coffee, delivery,
          visa, equity, bpr, im_bank,
          vubavuba_net_received, amafi_inkoko
        )
        VALUES (
          $department, $date, $shift,
          $sales, $payouts, $opening, $over, $short, $deposits,
          $coffee, $delivery,
          $visa, $equity, $bpr, $im_bank,
          $vubavuba_net_received, $amafi_inkoko
        )
        ON CONFLICT(department, date, shift) DO UPDATE SET
          sales = excluded.sales,
          payouts = excluded.payouts,
          opening = excluded.opening,
          over = excluded.over,
          short = excluded.short,
          deposits = excluded.deposits,
          coffee = excluded.coffee,
          delivery = excluded.delivery,
          visa = excluded.visa,
          equity = excluded.equity,
          bpr = excluded.bpr,
          im_bank = excluded.im_bank,
          vubavuba_net_received = excluded.vubavuba_net_received,
          amafi_inkoko = excluded.amafi_inkoko;
        """;

        command.Parameters.AddWithValue("$department", (int)entry.Department);
        command.Parameters.AddWithValue("$date", entry.Date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$shift", (int)entry.Shift);

        command.Parameters.AddWithValue("$sales", entry.Sales);
        command.Parameters.AddWithValue("$payouts", entry.Payouts);
        command.Parameters.AddWithValue("$opening", entry.Opening);
        command.Parameters.AddWithValue("$over", entry.Over);
        command.Parameters.AddWithValue("$short", entry.Short);
        command.Parameters.AddWithValue("$deposits", entry.Deposits);

        command.Parameters.AddWithValue("$coffee", entry.Coffee);
        command.Parameters.AddWithValue("$delivery", entry.Delivery);

        command.Parameters.AddWithValue("$visa", entry.Visa);
        command.Parameters.AddWithValue("$equity", (object?)entry.Equity ?? DBNull.Value);
        command.Parameters.AddWithValue("$bpr", (object?)entry.Bpr ?? DBNull.Value);
        command.Parameters.AddWithValue("$im_bank", (object?)entry.ImBank ?? DBNull.Value);

        command.Parameters.AddWithValue("$vubavuba_net_received", (object?)entry.VubaVubaNetReceived ?? DBNull.Value);
        command.Parameters.AddWithValue("$amafi_inkoko", (object?)entry.AmafiInkoko ?? DBNull.Value);

        command.ExecuteNonQuery();
    }

    public IReadOnlyList<ShiftEntry> ListShiftEntries(Department department, DateOnly date)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
        SELECT
          department, date, shift,
          sales, payouts, opening, over, short, deposits,
          coffee, delivery,
          visa, equity, bpr, im_bank,
          vubavuba_net_received, amafi_inkoko
        FROM shift_entries
        WHERE department = $department AND date = $date
        ORDER BY shift;
        """;
        command.Parameters.AddWithValue("$department", (int)department);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));

        var results = new List<ShiftEntry>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new ShiftEntry
            {
                Department = (Department)reader.GetInt32(0),
                Date = DateOnly.Parse(reader.GetString(1)),
                Shift = (ShiftType)reader.GetInt32(2),
                Sales = reader.GetDecimal(3),
                Payouts = reader.GetDecimal(4),
                Opening = reader.GetDecimal(5),
                Over = reader.GetDecimal(6),
                Short = reader.GetDecimal(7),
                Deposits = reader.GetDecimal(8),
                Coffee = reader.GetDecimal(9),
                Delivery = reader.GetDecimal(10),
                Visa = reader.GetDecimal(11),
                Equity = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
                Bpr = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
                ImBank = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
                VubaVubaNetReceived = reader.IsDBNull(15) ? null : reader.GetDecimal(15),
                AmafiInkoko = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
            });
        }

        return results;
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
