using Microsoft.Data.Sqlite;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Security;

namespace SalesDashboard.Storage;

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
        command.CommandText = @"
PRAGMA journal_mode = WAL;

CREATE TABLE IF NOT EXISTS users (
  username TEXT PRIMARY KEY,
  password_hash TEXT NOT NULL,
  role INTEGER NOT NULL
);

	CREATE TABLE IF NOT EXISTS settings (
	  key TEXT PRIMARY KEY,
	  value TEXT NOT NULL
	);

	CREATE TABLE IF NOT EXISTS suppliers (
	  id INTEGER PRIMARY KEY AUTOINCREMENT,
	  department_id INTEGER NOT NULL DEFAULT 0,
	  name TEXT NOT NULL,
	  phone TEXT NULL,
	  nid TEXT NULL,
	  active INTEGER NOT NULL DEFAULT 1
	);

	CREATE TABLE IF NOT EXISTS banks (
	  id INTEGER PRIMARY KEY AUTOINCREMENT,
	  department_id INTEGER NOT NULL DEFAULT 0,
	  name TEXT NOT NULL,
	  account_number TEXT NULL,
	  active INTEGER NOT NULL DEFAULT 1
	);

	CREATE TABLE IF NOT EXISTS extra_income_sources (
	  id INTEGER PRIMARY KEY AUTOINCREMENT,
	  department_id INTEGER NOT NULL DEFAULT 0,
	  name TEXT NOT NULL,
	  account_number TEXT NULL,
	  active INTEGER NOT NULL DEFAULT 1
	);

	CREATE TABLE IF NOT EXISTS partners (
	  id INTEGER PRIMARY KEY AUTOINCREMENT,
	  department_id INTEGER NOT NULL DEFAULT 0,
	  name TEXT NOT NULL,
	  phone TEXT NULL,
	  discount_percent REAL NOT NULL DEFAULT 0,
	  active INTEGER NOT NULL DEFAULT 1
	);

		CREATE TABLE IF NOT EXISTS department_shift_bank_payments (
		  department_id INTEGER NOT NULL,
		  date TEXT NOT NULL,
		  shift_index INTEGER NOT NULL,
		  bank_id INTEGER NOT NULL,
		  amount REAL NOT NULL DEFAULT 0,
		  PRIMARY KEY (department_id, date, shift_index, bank_id)
		);

		CREATE TABLE IF NOT EXISTS department_shift_partner_payments (
		  department_id INTEGER NOT NULL,
		  date TEXT NOT NULL,
		  shift_index INTEGER NOT NULL,
		  partner_id INTEGER NOT NULL,
		  amount REAL NOT NULL DEFAULT 0,
		  PRIMARY KEY (department_id, date, shift_index, partner_id)
		);

	CREATE TABLE IF NOT EXISTS department_shift_inhouse_payments (
		  department_id INTEGER NOT NULL,
		  date TEXT NOT NULL,
		  shift_index INTEGER NOT NULL,
		  inhouse_contact_id INTEGER NOT NULL,
		  amount REAL NOT NULL DEFAULT 0,
		  PRIMARY KEY (department_id, date, shift_index, inhouse_contact_id)
		);

		CREATE TABLE IF NOT EXISTS department_day_supplier_expenses (
		  department_id INTEGER NOT NULL,
		  date TEXT NOT NULL,
		  supplier_id INTEGER NOT NULL,
		  amount REAL NOT NULL DEFAULT 0,
		  PRIMARY KEY (department_id, date, supplier_id)
		);

		CREATE TABLE IF NOT EXISTS inhouse_contacts (
		  id INTEGER PRIMARY KEY AUTOINCREMENT,
		  department_id INTEGER NOT NULL DEFAULT 0,
		  full_name TEXT NOT NULL,
		  phone TEXT NULL,
	  active INTEGER NOT NULL DEFAULT 1
	);

	CREATE TABLE IF NOT EXISTS departments (
	  id INTEGER PRIMARY KEY AUTOINCREMENT,
	  name TEXT NOT NULL,
	  active INTEGER NOT NULL DEFAULT 1
	);

CREATE TABLE IF NOT EXISTS shifts (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  name TEXT NOT NULL,
  sort_order INTEGER NOT NULL DEFAULT 0,
  active INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS department_shifts (
  department_id INTEGER NOT NULL,
  shift_id INTEGER NOT NULL,
  sort_order INTEGER NOT NULL DEFAULT 0,
  PRIMARY KEY (department_id, shift_id)
);

CREATE TABLE IF NOT EXISTS department_shift_defs (
  department_id INTEGER NOT NULL,
  shift_index INTEGER NOT NULL,
  name TEXT NOT NULL,
  enabled INTEGER NOT NULL DEFAULT 1,
  PRIMARY KEY (department_id, shift_index)
);

CREATE TABLE IF NOT EXISTS department_shift_entries (
  department_id INTEGER NOT NULL,
  date TEXT NOT NULL,
  shift_index INTEGER NOT NULL,
  sales REAL NOT NULL DEFAULT 0,
  payouts REAL NOT NULL DEFAULT 0,
  opening REAL NOT NULL DEFAULT 0,
  over REAL NOT NULL DEFAULT 0,
  short REAL NOT NULL DEFAULT 0,
  deposits REAL NOT NULL DEFAULT 0,

  coffee REAL NOT NULL DEFAULT 0,
  delivery REAL NOT NULL DEFAULT 0,

  visa REAL NOT NULL DEFAULT 0,
  visa_equity REAL NULL,
  visa_bpr REAL NULL,
  equity REAL NULL,
  bpr REAL NULL,
  im_bank REAL NULL,

  vubavuba_net_received REAL NULL,
  amafi_inkoko REAL NULL,

  expenses REAL NOT NULL DEFAULT 0,
  extra_income REAL NOT NULL DEFAULT 0,
  stuff REAL NOT NULL DEFAULT 0,
  inhouse REAL NOT NULL DEFAULT 0,
  meaning TEXT NULL,
  advance REAL NOT NULL DEFAULT 0,
  staff REAL NOT NULL DEFAULT 0,
  apartment REAL NOT NULL DEFAULT 0,
  reason TEXT NULL,
  deposits_code REAL NOT NULL DEFAULT 0,
  deposits_momo REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department_id, date, shift_index)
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
  visa_equity REAL NULL,
  visa_bpr REAL NULL,
  equity REAL NULL,
  bpr REAL NULL,
  im_bank REAL NULL,

  vubavuba_net_received REAL NULL,
  amafi_inkoko REAL NULL,
  expenses REAL NULL,
  extra_income REAL NULL,
  stuff REAL NULL,
  inhouse REAL NULL,
  meaning REAL NULL,
  advance REAL NULL,
  staff REAL NULL,
  apartment REAL NULL,
  reason TEXT NULL,
  deposits_code REAL NULL,
  deposits_momo REAL NULL,

  PRIMARY KEY (department, date, shift)
);

CREATE TABLE IF NOT EXISTS day_adjustments (
	  department INTEGER NOT NULL,
	  date TEXT NOT NULL,
	  expenses REAL NOT NULL DEFAULT 0,
	  extra_income REAL NOT NULL DEFAULT 0,
	  stuff REAL NOT NULL DEFAULT 0,
	  inhouse REAL NOT NULL DEFAULT 0,
	  meaning TEXT NULL,
	  advance REAL NOT NULL DEFAULT 0,
  staff REAL NOT NULL DEFAULT 0,
  apartment REAL NOT NULL DEFAULT 0,
  reason TEXT NULL,
  deposits_code REAL NOT NULL DEFAULT 0,
  deposits_momo REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department, date)
);

		CREATE TABLE IF NOT EXISTS day_extra_income_entries (
		  department INTEGER NOT NULL,
		  date TEXT NOT NULL,
		  source_kind INTEGER NOT NULL,
		  amount REAL NOT NULL DEFAULT 0,
		  PRIMARY KEY (department, date, source_kind)
		);

CREATE TABLE IF NOT EXISTS inhouse_entries (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  department INTEGER NOT NULL,
  date TEXT NOT NULL,
  name TEXT NOT NULL,
  amount REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS extra_adjustments (
  department INTEGER NOT NULL,
  date TEXT NOT NULL,
  kind INTEGER NOT NULL,
  deposited REAL NOT NULL DEFAULT 0,
  expenses REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department, date, kind)
);
";
        command.ExecuteNonQuery();

        EnsureDepartmentShiftEntryColumns(connection);
        EnsureColumns(connection);
        EnsureDayAdjustmentsColumns(connection);
        EnsureDepartmentShiftDefsColumns(connection);
        EnsureSuppliersColumns(connection);
        EnsureBanksColumns(connection);
        EnsurePartnersColumns(connection);
        EnsureInhouseContactsTable(connection);
        EnsureDepartmentShiftBankPaymentsColumns(connection);
        EnsureDepartmentShiftPartnerPaymentsColumns(connection);
        EnsureDepartmentShiftEntryColumns(connection);
        EnsureDayExtraIncomeEntriesTable(connection);
        EnsureManagerAliasUser(connection);
        MigrateDepartmentShiftDefs(connection);
        MigrateCafeShiftInhouseToDayAdjustments(connection);
        MigrateFixedDepartmentsToUnifiedEntries(connection);
        MigrateDepartmentScopedMasterData(connection);
        BackfillPartnerPercentagesOut(connection);
    }

    /// <summary>
    /// One-time backfill: for every shift entry where percentages_out = 0 but partner payments
    /// exist with a non-zero discount_percent, recompute percentages_out and vubavuba_net_received
    /// from the partner payment rows and the partner's current discount_percent.
    /// </summary>
    public void BackfillPartnerPercentagesOut()
    {
        using var connection = Open();
        BackfillPartnerPercentagesOut(connection);
    }

    private static void BackfillPartnerPercentagesOut(SqliteConnection connection)
    {
        // Find all (department_id, date, shift_index) combos that need patching.
        using var findCmd = connection.CreateCommand();
        findCmd.CommandText = @"
SELECT DISTINCT p.department_id, p.date, p.shift_index
FROM department_shift_partner_payments p
JOIN partners t ON t.id = p.partner_id AND t.discount_percent > 0
JOIN department_shift_entries e
  ON e.department_id = p.department_id AND e.date = p.date AND e.shift_index = p.shift_index
WHERE (e.percentages_out IS NULL OR e.percentages_out = 0)
  AND p.amount > 0;
";
        var targets = new List<(long deptId, string date, int shiftIndex)>();
        using (var reader = findCmd.ExecuteReader())
        {
            while (reader.Read())
                targets.Add((reader.GetInt64(0), reader.GetString(1), reader.GetInt32(2)));
        }

        foreach (var (deptId, date, shiftIndex) in targets)
        {
            // Sum gross and compute percentages_out for this shift.
            using var sumCmd = connection.CreateCommand();
            sumCmd.CommandText = @"
SELECT COALESCE(SUM(p.amount), 0),
       COALESCE(SUM(p.amount * t.discount_percent / 100.0), 0)
FROM department_shift_partner_payments p
JOIN partners t ON t.id = p.partner_id
WHERE p.department_id = $d AND p.date = $date AND p.shift_index = $s;
";
            sumCmd.Parameters.AddWithValue("$d", deptId);
            sumCmd.Parameters.AddWithValue("$date", date);
            sumCmd.Parameters.AddWithValue("$s", shiftIndex);
            using var r = sumCmd.ExecuteReader();
            if (!r.Read()) continue;
            var gross = r.GetDecimal(0);
            var percentOut = r.GetDecimal(1);
            var net = gross - percentOut;

            using var updateCmd = connection.CreateCommand();
            updateCmd.CommandText = @"
UPDATE department_shift_entries
SET percentages_out = $pout, vubavuba_net_received = $net
WHERE department_id = $d AND date = $date AND shift_index = $s
  AND (percentages_out IS NULL OR percentages_out = 0);
";
            updateCmd.Parameters.AddWithValue("$pout", percentOut);
            updateCmd.Parameters.AddWithValue("$net", net);
            updateCmd.Parameters.AddWithValue("$d", deptId);
            updateCmd.Parameters.AddWithValue("$date", date);
            updateCmd.Parameters.AddWithValue("$s", shiftIndex);
            updateCmd.ExecuteNonQuery();
        }
    }

    public sealed record SupplierExpenseRow(long SupplierId, decimal Amount);

    public IEnumerable<SupplierExpenseRow> ListDaySupplierExpenses(long departmentId, DateOnly date)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT supplier_id, amount
FROM department_day_supplier_expenses
WHERE department_id=$d AND date=$date
ORDER BY supplier_id;";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            yield return new SupplierExpenseRow(
                reader.GetInt64(0),
                reader.IsDBNull(1) ? 0m : (decimal)reader.GetDouble(1));
        }
    }

    public void ReplaceDaySupplierExpenses(long departmentId, DateOnly date, IEnumerable<(long SupplierId, decimal Amount)> expenses)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();

        using (var del = connection.CreateCommand())
        {
            del.CommandText = "DELETE FROM department_day_supplier_expenses WHERE department_id=$d AND date=$date;";
            del.Parameters.AddWithValue("$d", departmentId);
            del.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            del.ExecuteNonQuery();
        }

        foreach (var (supplierId, amount) in expenses)
        {
            using var ins = connection.CreateCommand();
            ins.CommandText = @"
INSERT INTO department_day_supplier_expenses (department_id, date, supplier_id, amount)
VALUES ($d, $date, $sid, $a);";
            ins.Parameters.AddWithValue("$d", departmentId);
            ins.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$sid", supplierId);
            ins.Parameters.AddWithValue("$a", (double)amount);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
    }

    private static void EnsureManagerAliasUser(SqliteConnection connection)
    {
        // Backward compatibility: older DBs used username 'ceo'. New UI uses 'manager'.
        // If 'manager' doesn't exist but 'ceo' does, copy password_hash + role.
        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT 1 FROM users WHERE username='manager' LIMIT 1;";
            if (check.ExecuteScalar() is not null) return;
        }

        string? ceoHash = null;
        int? ceoRole = null;
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT password_hash, role FROM users WHERE username='ceo' LIMIT 1;";
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                ceoHash = reader.GetString(0);
                ceoRole = reader.GetInt32(1);
            }
        }

        if (ceoHash is null || ceoRole is null) return;

        using var ins = connection.CreateCommand();
        ins.CommandText = @"
INSERT INTO users (username, password_hash, role)
VALUES ('manager', $h, $r)
ON CONFLICT(username) DO NOTHING;
";
        ins.Parameters.AddWithValue("$h", ceoHash);
        ins.Parameters.AddWithValue("$r", ceoRole.Value);
        ins.ExecuteNonQuery();
    }

    private static void EnsureDepartmentShiftBankPaymentsColumns(SqliteConnection connection)
    {
        // Table already created above; this is for older DBs (ALTER TABLE safe-guard).
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='department_shift_bank_payments';";
        var exists = cmd.ExecuteScalar() is not null;
        if (exists) return;

        using var create = connection.CreateCommand();
        create.CommandText = @"
CREATE TABLE IF NOT EXISTS department_shift_bank_payments (
  department_id INTEGER NOT NULL,
  date TEXT NOT NULL,
  shift_index INTEGER NOT NULL,
  bank_id INTEGER NOT NULL,
  amount REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department_id, date, shift_index, bank_id)
);
";
        create.ExecuteNonQuery();
    }

    private static void EnsureDepartmentShiftPartnerPaymentsColumns(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='department_shift_partner_payments';";
        var exists = cmd.ExecuteScalar() is not null;
        if (exists) return;

        using var create = connection.CreateCommand();
        create.CommandText = @"
CREATE TABLE IF NOT EXISTS department_shift_partner_payments (
  department_id INTEGER NOT NULL,
  date TEXT NOT NULL,
  shift_index INTEGER NOT NULL,
  partner_id INTEGER NOT NULL,
  amount REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department_id, date, shift_index, partner_id)
);
";
        create.ExecuteNonQuery();
    }

    private static void EnsureSuppliersColumns(SqliteConnection connection)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(suppliers);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        void AddColumnIfMissing(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE suppliers ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
            existing.Add(name);
        }

        AddColumnIfMissing("department_id", "department_id INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing("phone", "phone TEXT NULL");
        AddColumnIfMissing("nid", "nid TEXT NULL");
        AddColumnIfMissing("bank_name", "bank_name TEXT NULL");
        AddColumnIfMissing("account_number", "account_number TEXT NULL");
    }

    private static void EnsureBanksColumns(SqliteConnection connection)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(banks);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        void AddColumnIfMissing(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE banks ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
            existing.Add(name);
        }

        AddColumnIfMissing("department_id", "department_id INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing("account_number", "account_number TEXT NULL");
    }

    private static void EnsurePartnersColumns(SqliteConnection connection)
    {
        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='partners';";
            if (check.ExecuteScalar() is null)
            {
                using var create = connection.CreateCommand();
                create.CommandText = @"
CREATE TABLE IF NOT EXISTS partners (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  department_id INTEGER NOT NULL DEFAULT 0,
  name TEXT NOT NULL,
  phone TEXT NULL,
  discount_percent REAL NOT NULL DEFAULT 0,
  active INTEGER NOT NULL DEFAULT 1
);
";
                create.ExecuteNonQuery();
                return;
            }
        }

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(partners);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        void AddColumnIfMissing(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE partners ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
            existing.Add(name);
        }

        AddColumnIfMissing("department_id", "department_id INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing("phone", "phone TEXT NULL");
        AddColumnIfMissing("discount_percent", "discount_percent REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("active", "active INTEGER NOT NULL DEFAULT 1");
    }

    private static void EnsureInhouseContactsTable(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='inhouse_contacts';";
        if (cmd.ExecuteScalar() is not null) return;

        using var create = connection.CreateCommand();
        create.CommandText = @"
CREATE TABLE IF NOT EXISTS inhouse_contacts (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  department_id INTEGER NOT NULL DEFAULT 0,
  full_name TEXT NOT NULL,
  phone TEXT NULL,
  active INTEGER NOT NULL DEFAULT 1
);
";
        create.ExecuteNonQuery();
    }

    private static void MigrateDepartmentScopedMasterData(SqliteConnection connection)
    {
        if (HasSetting(connection, "migration.masterdata.dept_scoped.done")) return;

        long? targetDeptId = null;
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT id FROM departments WHERE lower(name)=lower('Bakery') LIMIT 1;";
            var v = cmd.ExecuteScalar();
            if (v is long l) targetDeptId = l;
            else if (v is int i) targetDeptId = i;
        }

        if (targetDeptId is null)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT id FROM departments ORDER BY id LIMIT 1;";
            var v = cmd.ExecuteScalar();
            if (v is long l) targetDeptId = l;
            else if (v is int i) targetDeptId = i;
        }

        if (targetDeptId is not null)
        {
            using var tx = connection.BeginTransaction();
            using (var up = connection.CreateCommand())
            {
                up.Transaction = tx;
                up.CommandText = "UPDATE banks SET department_id=$d WHERE department_id=0;";
                up.Parameters.AddWithValue("$d", targetDeptId.Value);
                up.ExecuteNonQuery();
            }
            using (var up = connection.CreateCommand())
            {
                up.Transaction = tx;
                up.CommandText = "UPDATE suppliers SET department_id=$d WHERE department_id=0;";
                up.Parameters.AddWithValue("$d", targetDeptId.Value);
                up.ExecuteNonQuery();
            }
            tx.Commit();
        }

        SetSetting(connection, "migration.masterdata.dept_scoped.done", "1");
    }

    private static void EnsureDepartmentShiftDefsColumns(SqliteConnection connection)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(department_shift_defs);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        if (!existing.Contains("enabled"))
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "ALTER TABLE department_shift_defs ADD COLUMN enabled INTEGER NOT NULL DEFAULT 1;";
            cmd.ExecuteNonQuery();
        }
    }

    private static void EnsureDepartmentShiftEntryColumns(SqliteConnection connection)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(department_shift_entries);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        void AddColumnIfMissing(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE department_shift_entries ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
            existing.Add(name);
        }

        AddColumnIfMissing("opening", "opening REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("coffee", "coffee REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("delivery", "delivery REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("visa", "visa REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("visa_equity", "visa_equity REAL NULL");
        AddColumnIfMissing("visa_bpr", "visa_bpr REAL NULL");
        AddColumnIfMissing("equity", "equity REAL NULL");
        AddColumnIfMissing("bpr", "bpr REAL NULL");
        AddColumnIfMissing("im_bank", "im_bank REAL NULL");
        AddColumnIfMissing("vubavuba_net_received", "vubavuba_net_received REAL NULL");
        AddColumnIfMissing("amafi_inkoko", "amafi_inkoko REAL NULL");
        AddColumnIfMissing("percentages_out", "percentages_out REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("expenses", "expenses REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("extra_income", "extra_income REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("stuff", "stuff REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("inhouse", "inhouse REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("meaning", "meaning TEXT NULL");
        AddColumnIfMissing("advance", "advance REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("staff", "staff REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("apartment", "apartment REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("reason", "reason TEXT NULL");
        AddColumnIfMissing("deposits_code", "deposits_code REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("deposits_momo", "deposits_momo REAL NOT NULL DEFAULT 0");
    }

    private static void MigrateFixedDepartmentsToUnifiedEntries(SqliteConnection connection)
    {
        // Guard: this migration should run at most once.
        // Otherwise users who delete the legacy fixed departments ("Bakery"/"Cafe") will see them re-created.
        if (HasSetting(connection, "migration.fixed_departments_to_unified.done"))
        {
            return;
        }

        // If this is a new/empty install, don't auto-create Bakery/Cafe.
        // Only migrate legacy fixed-department tables if they contain data.
        if (!HasAnyRows(connection, "shift_entries") && !HasAnyRows(connection, "day_adjustments"))
        {
            return;
        }

        // Only migrate if unified table is empty for Bakery/Cafe ids to avoid duplicating.
        // This migration copies existing fixed shift_entries/day_adjustments into department_shift_entries.
        static long EnsureDept(SqliteConnection connection, SqliteTransaction tx, string name)
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT id FROM departments WHERE lower(name)=lower($n) LIMIT 1;";
                cmd.Parameters.AddWithValue("$n", name);
                var existing = cmd.ExecuteScalar();
                if (existing is long lid) return lid;
                if (existing is int iid) return iid;
            }

            using var ins = connection.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT INTO departments (name, active) VALUES ($n, 1);
SELECT last_insert_rowid();
";
            ins.Parameters.AddWithValue("$n", name);
            return (long)ins.ExecuteScalar()!;
        }

        static bool HasUnifiedEntries(SqliteConnection connection, long deptId)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT 1 FROM department_shift_entries WHERE department_id=$d LIMIT 1;";
            cmd.Parameters.AddWithValue("$d", deptId);
            return cmd.ExecuteScalar() is not null;
        }

        using var tx = connection.BeginTransaction();

        var bakeryId = EnsureDept(connection, tx, "Bakery");
        var cafeId = EnsureDept(connection, tx, "Cafe");

        if (!HasUnifiedEntries(connection, bakeryId))
        {
            CopyShiftEntries(connection, tx, bakeryId, fixedDept: 1);
            CopyDayAdjustments(connection, tx, bakeryId, fixedDept: 1);
        }

        if (!HasUnifiedEntries(connection, cafeId))
        {
            CopyShiftEntries(connection, tx, cafeId, fixedDept: 2);
            CopyDayAdjustments(connection, tx, cafeId, fixedDept: 2);
        }

        tx.Commit();

        SetSetting(connection, "migration.fixed_departments_to_unified.done", "1");

        static void CopyShiftEntries(SqliteConnection connection, SqliteTransaction tx, long deptId, int fixedDept)
        {
            using var read = connection.CreateCommand();
            read.Transaction = tx;
            read.CommandText = @"
SELECT
  date, shift,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko
FROM shift_entries
WHERE department = $d;
";
            read.Parameters.AddWithValue("$d", fixedDept);

            using var reader = read.ExecuteReader();
            while (reader.Read())
            {
                var date = reader.GetString(0);
                var shift = reader.GetInt32(1);
                var shiftIndex = shift switch { 1 => 0, 2 => 1, _ => 0 }; // ShiftType AM=1, PM=2

                using var up = connection.CreateCommand();
                up.Transaction = tx;
                up.CommandText = @"
INSERT INTO department_shift_entries (
  department_id, date, shift_index,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko
)
VALUES (
  $dept, $date, $i,
  $sales, $payouts, $opening, $over, $short, $dep,
  $coffee, $delivery,
  $visa, $visa_equity, $visa_bpr, $equity, $bpr, $im_bank,
  $vuba, $amafi
)
ON CONFLICT(department_id, date, shift_index) DO UPDATE SET
  sales=excluded.sales,
  payouts=excluded.payouts,
  opening=excluded.opening,
  over=excluded.over,
  short=excluded.short,
  deposits=excluded.deposits,
  coffee=excluded.coffee,
  delivery=excluded.delivery,
  visa=excluded.visa,
  visa_equity=excluded.visa_equity,
  visa_bpr=excluded.visa_bpr,
  equity=excluded.equity,
  bpr=excluded.bpr,
  im_bank=excluded.im_bank,
  vubavuba_net_received=excluded.vubavuba_net_received,
  amafi_inkoko=excluded.amafi_inkoko;
";
                up.Parameters.AddWithValue("$dept", deptId);
                up.Parameters.AddWithValue("$date", date);
                up.Parameters.AddWithValue("$i", shiftIndex);
                up.Parameters.AddWithValue("$sales", reader.GetDecimal(2));
                up.Parameters.AddWithValue("$payouts", reader.GetDecimal(3));
                up.Parameters.AddWithValue("$opening", reader.GetDecimal(4));
                up.Parameters.AddWithValue("$over", reader.GetDecimal(5));
                up.Parameters.AddWithValue("$short", reader.GetDecimal(6));
                up.Parameters.AddWithValue("$dep", reader.GetDecimal(7));
                up.Parameters.AddWithValue("$coffee", reader.GetDecimal(8));
                up.Parameters.AddWithValue("$delivery", reader.GetDecimal(9));
                up.Parameters.AddWithValue("$visa", reader.GetDecimal(10));
                up.Parameters.AddWithValue("$visa_equity", reader.IsDBNull(11) ? DBNull.Value : reader.GetDecimal(11));
                up.Parameters.AddWithValue("$visa_bpr", reader.IsDBNull(12) ? DBNull.Value : reader.GetDecimal(12));
                up.Parameters.AddWithValue("$equity", reader.IsDBNull(13) ? DBNull.Value : reader.GetDecimal(13));
                up.Parameters.AddWithValue("$bpr", reader.IsDBNull(14) ? DBNull.Value : reader.GetDecimal(14));
                up.Parameters.AddWithValue("$im_bank", reader.IsDBNull(15) ? DBNull.Value : reader.GetDecimal(15));
                up.Parameters.AddWithValue("$vuba", reader.IsDBNull(16) ? DBNull.Value : reader.GetDecimal(16));
                up.Parameters.AddWithValue("$amafi", reader.IsDBNull(17) ? DBNull.Value : reader.GetDecimal(17));
                up.ExecuteNonQuery();
            }
        }

        static void CopyDayAdjustments(SqliteConnection connection, SqliteTransaction tx, long deptId, int fixedDept)
        {
            using var read = connection.CreateCommand();
            read.Transaction = tx;
            read.CommandText = @"
SELECT date, expenses, extra_income, stuff, inhouse, meaning
FROM day_adjustments
WHERE department = $d;
";
            read.Parameters.AddWithValue("$d", fixedDept);
            using var reader = read.ExecuteReader();
            while (reader.Read())
            {
                var date = reader.GetString(0);
                var expenses = reader.GetDecimal(1);
                var extraIncome = reader.GetDecimal(2);
                var stuff = reader.GetDecimal(3);
                var inhouse = reader.GetDecimal(4);
                var meaning = reader.IsDBNull(5) ? null : reader.GetString(5);

                // Ensure both shifts exist for the day.
                for (var shiftIndex = 0; shiftIndex <= 1; shiftIndex++)
                {
                    using (var ensure = connection.CreateCommand())
                    {
                        ensure.Transaction = tx;
                        ensure.CommandText = @"
INSERT OR IGNORE INTO department_shift_entries (department_id, date, shift_index)
VALUES ($dept, $date, $i);
";
                        ensure.Parameters.AddWithValue("$dept", deptId);
                        ensure.Parameters.AddWithValue("$date", date);
                        ensure.Parameters.AddWithValue("$i", shiftIndex);
                        ensure.ExecuteNonQuery();
                    }

                    using var up = connection.CreateCommand();
                    up.Transaction = tx;
                    up.CommandText = @"
UPDATE department_shift_entries
SET expenses=$e, extra_income=$x, stuff=$s, inhouse=$i, meaning=$m
WHERE department_id=$dept AND date=$date AND shift_index=$si;
";
                    up.Parameters.AddWithValue("$dept", deptId);
                    up.Parameters.AddWithValue("$date", date);
                    up.Parameters.AddWithValue("$si", shiftIndex);
                    up.Parameters.AddWithValue("$e", expenses);
                    up.Parameters.AddWithValue("$x", extraIncome);
                    up.Parameters.AddWithValue("$s", stuff);
                    up.Parameters.AddWithValue("$i", inhouse);
                    up.Parameters.AddWithValue("$m", (object?)meaning ?? DBNull.Value);
                    up.ExecuteNonQuery();
                }
            }
        }
    }

    private static void MigrateCafeShiftInhouseToDayAdjustments(SqliteConnection connection)
    {
        // Legacy cafe shift rows stored inhouse in shift_entries, but the app now treats day_adjustments
        // as the single source of truth. Do not backfill stale legacy shift values into day_adjustments.
        // Instead, clear the old field so only the adjustment table contributes to summaries.
        if (HasSetting(connection, "migration.cafe_shift_inhouse_to_day_adjustments.done"))
        {
            return;
        }

        const int cafeDepartment = 2;
        using var tx = connection.BeginTransaction();

        using (var clear = connection.CreateCommand())
        {
            clear.Transaction = tx;
            clear.CommandText = @"
UPDATE shift_entries
SET inhouse = 0
WHERE department = $d AND COALESCE(inhouse, 0) <> 0;
";
            clear.Parameters.AddWithValue("$d", cafeDepartment);
            clear.ExecuteNonQuery();
        }

        tx.Commit();
        SetSetting(connection, "migration.cafe_shift_inhouse_to_day_adjustments.done", "1");
    }

    private static bool HasSetting(SqliteConnection connection, string key)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM settings WHERE key=$k LIMIT 1;";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() is not null;
    }

    private static void SetSetting(SqliteConnection connection, string key, string value)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
INSERT INTO settings (key, value)
VALUES ($k, $v)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;
";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

    private static bool TableExists(SqliteConnection connection, string tableName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=$n;";
        command.Parameters.AddWithValue("$n", tableName);
        return command.ExecuteScalar() is not null;
    }

    private static bool HasAnyRows(SqliteConnection connection, string tableName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT 1 FROM {tableName} LIMIT 1;";
        return command.ExecuteScalar() is not null;
    }

    private static void MigrateDepartmentShiftDefs(SqliteConnection connection)
    {
        if (!TableExists(connection, "department_shift_defs")) return;
        if (HasAnyRows(connection, "department_shift_defs")) return;
        if (!TableExists(connection, "department_shifts") || !TableExists(connection, "shifts")) return;

        using var tx = connection.BeginTransaction();

        using var deptCmd = connection.CreateCommand();
        deptCmd.Transaction = tx;
        deptCmd.CommandText = "SELECT id FROM departments;";
        using var deptReader = deptCmd.ExecuteReader();
        while (deptReader.Read())
        {
            var deptId = deptReader.GetInt64(0);

            var shiftIds = new List<long>();
            using (var dsCmd = connection.CreateCommand())
            {
                dsCmd.Transaction = tx;
                dsCmd.CommandText = "SELECT shift_id FROM department_shifts WHERE department_id=$d ORDER BY sort_order;";
                dsCmd.Parameters.AddWithValue("$d", deptId);
                using var dsReader = dsCmd.ExecuteReader();
                while (dsReader.Read()) shiftIds.Add(dsReader.GetInt64(0));
            }

            var names = new List<string>();
            foreach (var shiftId in shiftIds.Take(2))
            {
                using var sCmd = connection.CreateCommand();
                sCmd.Transaction = tx;
                sCmd.CommandText = "SELECT name FROM shifts WHERE id=$id;";
                sCmd.Parameters.AddWithValue("$id", shiftId);
                if (sCmd.ExecuteScalar() is string name && !string.IsNullOrWhiteSpace(name))
                {
                    names.Add(name.Trim());
                }
            }

            if (names.Count == 0) names.AddRange(new[] { "AM", "PM" });
            if (names.Count == 1) names.Add("PM");

            for (var i = 0; i < 2; i++)
            {
                using var ins = connection.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = @"
INSERT OR IGNORE INTO department_shift_defs (department_id, shift_index, name)
VALUES ($d, $i, $n);
";
                ins.Parameters.AddWithValue("$d", deptId);
                ins.Parameters.AddWithValue("$i", i);
                ins.Parameters.AddWithValue("$n", names[i]);
                ins.ExecuteNonQuery();
            }
        }

        tx.Commit();
    }

    private static void EnsureColumns(SqliteConnection connection)
    {
        // Lightweight migration helper: add new columns if missing.
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(shift_entries);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        void AddColumnIfMissing(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE shift_entries ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
            existing.Add(name);
        }

        // Future-proofing for Vuba Vuba split fields (optional).
        AddColumnIfMissing("vubavuba_gross", "vubavuba_gross REAL NULL");
        AddColumnIfMissing("vubavuba_commission_rate", "vubavuba_commission_rate REAL NULL");
        AddColumnIfMissing("vubavuba_payout_received", "vubavuba_payout_received REAL NULL");

        AddColumnIfMissing("visa_equity", "visa_equity REAL NULL");
        AddColumnIfMissing("visa_bpr", "visa_bpr REAL NULL");

        AddColumnIfMissing("expenses", "expenses REAL NULL");
        AddColumnIfMissing("extra_income", "extra_income REAL NULL");
        AddColumnIfMissing("extra_cash", "extra_cash REAL NULL DEFAULT 0");
        AddColumnIfMissing("extra_bank", "extra_bank REAL NULL DEFAULT 0");
        AddColumnIfMissing("extra_momo", "extra_momo REAL NULL DEFAULT 0");
        AddColumnIfMissing("stuff", "stuff REAL NULL");
        AddColumnIfMissing("inhouse", "inhouse REAL NULL");
        AddColumnIfMissing("meaning", "meaning REAL NULL");

        AddColumnIfMissing("advance", "advance REAL NULL");
        AddColumnIfMissing("staff", "staff REAL NULL");
        AddColumnIfMissing("apartment", "apartment REAL NULL");
        AddColumnIfMissing("reason", "reason TEXT NULL");
        AddColumnIfMissing("deposits_code", "deposits_code REAL NULL");
        AddColumnIfMissing("deposits_momo", "deposits_momo REAL NULL");
    }

    private static void EnsureDayAdjustmentsColumns(SqliteConnection connection)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(day_adjustments);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                existing.Add(reader.GetString(1));
            }
        }

        void AddColumnIfMissing(string name, string ddl)
        {
            if (existing.Contains(name)) return;
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"ALTER TABLE day_adjustments ADD COLUMN {ddl};";
            cmd.ExecuteNonQuery();
            existing.Add(name);
        }

        AddColumnIfMissing("advance", "advance REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("staff", "staff REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("apartment", "apartment REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("reason", "reason TEXT NULL");
        AddColumnIfMissing("deposits_code", "deposits_code REAL NOT NULL DEFAULT 0");
        AddColumnIfMissing("deposits_momo", "deposits_momo REAL NOT NULL DEFAULT 0");
    }

    private static void EnsureDayExtraIncomeEntriesTable(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS day_extra_income_entries (
  department INTEGER NOT NULL,
  date TEXT NOT NULL,
  source_kind INTEGER NOT NULL,
  amount REAL NOT NULL DEFAULT 0,
  PRIMARY KEY (department, date, source_kind)
);
";
        cmd.ExecuteNonQuery();
    }

    public DayAdjustment GetDayAdjustment(Department department, DateOnly date)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT expenses, extra_income, stuff, inhouse, meaning,
       advance, staff, apartment, reason, deposits_code, deposits_momo
FROM day_adjustments
WHERE department = $d AND date = $date;
";
        command.Parameters.AddWithValue("$d", (int)department);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return new DayAdjustment { Department = department, Date = date };
        }

        return new DayAdjustment
        {
            Department = department,
            Date = date,
            Expenses = reader.GetDecimal(0),
            ExtraIncome = reader.GetDecimal(1),
            Stuff = reader.GetDecimal(2),
            Inhouse = reader.GetDecimal(3),
            Meaning = reader.IsDBNull(4) ? null : reader.GetString(4),
            Advance = reader.GetDecimal(5),
            Staff = reader.GetDecimal(6),
            Apartment = reader.GetDecimal(7),
            Reason = reader.IsDBNull(8) ? null : reader.GetString(8),
            DepositsCode = reader.GetDecimal(9),
            DepositsMomo = reader.GetDecimal(10),
        };
    }

    public IReadOnlyList<DayAdjustment> ListDayAdjustments(Department department, DateOnly start, DateOnly end)
    {
        if (end < start) (start, end) = (end, start);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT date, expenses, extra_income, stuff, inhouse, meaning
FROM day_adjustments
WHERE department = $d AND date >= $start AND date <= $end
ORDER BY date;
";
        command.Parameters.AddWithValue("$d", (int)department);
        command.Parameters.AddWithValue("$start", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$end", end.ToString("yyyy-MM-dd"));

        var results = new List<DayAdjustment>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new DayAdjustment
            {
                Department = department,
                Date = DateOnly.Parse(reader.GetString(0)),
                Expenses = reader.GetDecimal(1),
                ExtraIncome = reader.GetDecimal(2),
                Stuff = reader.GetDecimal(3),
                Inhouse = reader.GetDecimal(4),
                Meaning = reader.IsDBNull(5) ? null : reader.GetString(5),
            });
        }
        return results;
    }

    public void UpsertDayAdjustment(DayAdjustment adjustment)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO day_adjustments (
  department, date,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason,
  deposits_code, deposits_momo
)
VALUES (
  $d, $date,
  $e, $x, $s, $i, $m,
  $advance, $staff, $apartment, $reason,
  $deposits_code, $deposits_momo
)
ON CONFLICT(department, date) DO UPDATE SET
  expenses = excluded.expenses,
  extra_income = excluded.extra_income,
  stuff = excluded.stuff,
  inhouse = excluded.inhouse,
  meaning = excluded.meaning,
  advance = excluded.advance,
  staff = excluded.staff,
  apartment = excluded.apartment,
  reason = excluded.reason,
  deposits_code = excluded.deposits_code,
  deposits_momo = excluded.deposits_momo;
";
        command.Parameters.AddWithValue("$d", (int)adjustment.Department);
        command.Parameters.AddWithValue("$date", adjustment.Date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$e", adjustment.Expenses);
        command.Parameters.AddWithValue("$x", adjustment.ExtraIncome);
        command.Parameters.AddWithValue("$s", adjustment.Stuff);
        command.Parameters.AddWithValue("$i", adjustment.Inhouse);
        command.Parameters.AddWithValue("$m", (object?)adjustment.Meaning ?? DBNull.Value);
        command.Parameters.AddWithValue("$advance", adjustment.Advance);
        command.Parameters.AddWithValue("$staff", adjustment.Staff);
        command.Parameters.AddWithValue("$apartment", adjustment.Apartment);
        command.Parameters.AddWithValue("$reason", (object?)adjustment.Reason ?? DBNull.Value);
        command.Parameters.AddWithValue("$deposits_code", adjustment.DepositsCode);
        command.Parameters.AddWithValue("$deposits_momo", adjustment.DepositsMomo);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<InhouseEntry> ListInhouseEntries(Department department, DateOnly start, DateOnly end)
    {
        if (end < start) (start, end) = (end, start);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT id, department, date, name, amount
FROM inhouse_entries
WHERE department = $d AND date >= $start AND date <= $end
ORDER BY date, id;
";
        command.Parameters.AddWithValue("$d", (int)department);
        command.Parameters.AddWithValue("$start", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$end", end.ToString("yyyy-MM-dd"));

        var results = new List<InhouseEntry>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new InhouseEntry
            {
                Id = reader.GetInt64(0),
                Department = (Department)reader.GetInt32(1),
                Date = DateOnly.Parse(reader.GetString(2)),
                Name = reader.GetString(3),
                Amount = reader.GetDecimal(4),
            });
        }
        return results;
    }

    public long InsertInhouseEntry(InhouseEntry entry)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO inhouse_entries (department, date, name, amount)
VALUES ($d, $date, $name, $amount);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$d", (int)entry.Department);
        command.Parameters.AddWithValue("$date", entry.Date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$name", entry.Name);
        command.Parameters.AddWithValue("$amount", entry.Amount);
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateInhouseEntry(InhouseEntry entry)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE inhouse_entries
SET date = $date, name = $name, amount = $amount
WHERE id = $id AND department = $d;
";
        command.Parameters.AddWithValue("$id", entry.Id);
        command.Parameters.AddWithValue("$d", (int)entry.Department);
        command.Parameters.AddWithValue("$date", entry.Date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$name", entry.Name);
        command.Parameters.AddWithValue("$amount", entry.Amount);
        command.ExecuteNonQuery();
    }

    public void DeleteInhouseEntry(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM inhouse_entries WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public ExtraAdjustment GetExtraAdjustment(Department department, DateOnly date, ExtraKind kind)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT deposited, expenses
FROM extra_adjustments
WHERE department = $d AND date = $date AND kind = $k;
";
        command.Parameters.AddWithValue("$d", (int)department);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$k", (int)kind);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return new ExtraAdjustment { Department = department, Date = date, Kind = kind };
        }
        return new ExtraAdjustment
        {
            Department = department,
            Date = date,
            Kind = kind,
            Deposited = reader.GetDecimal(0),
            Expenses = reader.GetDecimal(1),
        };
    }

    public void UpsertExtraAdjustment(ExtraAdjustment adjustment)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO extra_adjustments (department, date, kind, deposited, expenses)
VALUES ($d, $date, $k, $dep, $exp)
ON CONFLICT(department, date, kind) DO UPDATE SET
  deposited = excluded.deposited,
  expenses = excluded.expenses;
";
        command.Parameters.AddWithValue("$d", (int)adjustment.Department);
        command.Parameters.AddWithValue("$date", adjustment.Date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$k", (int)adjustment.Kind);
        command.Parameters.AddWithValue("$dep", adjustment.Deposited);
        command.Parameters.AddWithValue("$exp", adjustment.Expenses);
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

    public void EnsureUser(string username, string password, UserRole role)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO users (username, password_hash, role)
VALUES ($username, $password_hash, $role)
ON CONFLICT(username) DO NOTHING;
";
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$password_hash", PasswordHasher.Hash(password));
        command.Parameters.AddWithValue("$role", (int)role);
        command.ExecuteNonQuery();
    }

    public void UpsertUser(string username, string password, UserRole role)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO users (username, password_hash, role)
VALUES ($username, $password_hash, $role)
ON CONFLICT(username) DO UPDATE SET password_hash = excluded.password_hash, role = excluded.role;
";
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$password_hash", PasswordHasher.Hash(password));
        command.Parameters.AddWithValue("$role", (int)role);
        command.ExecuteNonQuery();
    }

    public void UpdatePassword(string username, string newPassword)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE users SET password_hash = $h WHERE username = $u;";
        command.Parameters.AddWithValue("$u", username);
        command.Parameters.AddWithValue("$h", PasswordHasher.Hash(newPassword));
        command.ExecuteNonQuery();
    }

    public void UpdateUsername(string currentUsername, string newUsername)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE users SET username = $new WHERE username = $old;";
        command.Parameters.AddWithValue("$old", currentUsername);
        command.Parameters.AddWithValue("$new", newUsername.Trim());
        command.ExecuteNonQuery();
    }

    public void UpdateUsernameByRole(UserRole role, string newUsername)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE users SET username = $new WHERE role = $role;";
        command.Parameters.AddWithValue("$role", (int)role);
        command.Parameters.AddWithValue("$new", newUsername.Trim());
        command.ExecuteNonQuery();
    }

    public void UpdatePasswordByRole(UserRole role, string newPassword)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE users SET password_hash = $h WHERE role = $role;";
        command.Parameters.AddWithValue("$role", (int)role);
        command.Parameters.AddWithValue("$h", PasswordHasher.Hash(newPassword));
        command.ExecuteNonQuery();
    }

    public string? GetSetting(string key)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $k;";
        command.Parameters.AddWithValue("$k", key);
        using var reader = command.ExecuteReader();
        return reader.Read() ? reader.GetString(0) : null;
    }

    public void SetSetting(string key, string value)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO settings (key, value)
VALUES ($k, $v)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;
";
        command.Parameters.AddWithValue("$k", key);
        command.Parameters.AddWithValue("$v", value);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<DepartmentDefinition> ListDepartments()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, active FROM departments ORDER BY id;";
        var results = new List<DepartmentDefinition>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new DepartmentDefinition
            {
                Id = reader.GetInt64(0),
                Name = reader.GetString(1),
                Active = reader.GetInt32(2) != 0,
            });
        }
        return results;
    }

    public IReadOnlyList<SupplierRow> ListSuppliers(long departmentId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, department_id, name, phone, nid, bank_name, account_number, active FROM suppliers WHERE department_id=$d ORDER BY id;";
        command.Parameters.AddWithValue("$d", departmentId);
        return ReadSuppliers(command);
    }

    public long InsertSupplier(long departmentId, string name, string? phone, string? nid, string? bankName, string? accountNumber)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO suppliers (department_id, name, phone, nid, bank_name, account_number, active) VALUES ($d, $n, $p, $nid, $bn, $ac, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
        command.Parameters.AddWithValue("$nid", string.IsNullOrWhiteSpace(nid) ? DBNull.Value : nid.Trim());
        command.Parameters.AddWithValue("$bn", string.IsNullOrWhiteSpace(bankName) ? DBNull.Value : bankName.Trim());
        command.Parameters.AddWithValue("$ac", string.IsNullOrWhiteSpace(accountNumber) ? DBNull.Value : accountNumber.Trim());
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateSupplier(long id, long departmentId, string name, string? phone, string? nid, string? bankName, string? accountNumber, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE suppliers SET department_id=$d, name=$n, phone=$p, nid=$nid, bank_name=$bn, account_number=$ac, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
        command.Parameters.AddWithValue("$nid", string.IsNullOrWhiteSpace(nid) ? DBNull.Value : nid.Trim());
        command.Parameters.AddWithValue("$bn", string.IsNullOrWhiteSpace(bankName) ? DBNull.Value : bankName.Trim());
        command.Parameters.AddWithValue("$ac", string.IsNullOrWhiteSpace(accountNumber) ? DBNull.Value : accountNumber.Trim());
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void DeleteSupplier(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM suppliers WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<BankRow> ListBanks(long departmentId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, department_id, name, account_number, active FROM banks WHERE department_id=$d ORDER BY id;";
        command.Parameters.AddWithValue("$d", departmentId);
        return ReadBanks(command);
    }

    public IReadOnlyList<ExtraIncomeSourceRow> ListExtraIncomeSources(long departmentId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, department_id, name, account_number, active FROM extra_income_sources WHERE department_id=$d ORDER BY id;";
        command.Parameters.AddWithValue("$d", departmentId);
        return ReadExtraIncomeSources(command);
    }

    public IReadOnlyList<PartnerRow> ListPartners(long departmentId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, department_id, name, phone, discount_percent, active FROM partners WHERE department_id=$d ORDER BY id;";
        command.Parameters.AddWithValue("$d", departmentId);
        return ReadPartners(command);
    }

    public long InsertBank(long departmentId, string name, string? accountNumber)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO banks (department_id, name, account_number, active) VALUES ($d, $n, $a, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$a", string.IsNullOrWhiteSpace(accountNumber) ? DBNull.Value : accountNumber.Trim());
        return (long)command.ExecuteScalar()!;
    }

    public long InsertExtraIncomeSource(long departmentId, string name, string? accountNumber)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO extra_income_sources (department_id, name, account_number, active) VALUES ($d, $n, $a, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$a", string.IsNullOrWhiteSpace(accountNumber) ? DBNull.Value : accountNumber.Trim());
        return (long)command.ExecuteScalar()!;
    }

    public long InsertPartner(long departmentId, string name, string? phone, decimal discountPercent)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO partners (department_id, name, phone, discount_percent, active) VALUES ($d, $n, $p, $dp, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
        command.Parameters.AddWithValue("$dp", discountPercent);
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateBank(long id, long departmentId, string name, string? accountNumber, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE banks SET department_id=$d, name=$n, account_number=$ac, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$ac", string.IsNullOrWhiteSpace(accountNumber) ? DBNull.Value : accountNumber.Trim());
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void UpdateExtraIncomeSource(long id, long departmentId, string name, string? accountNumber, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE extra_income_sources SET department_id=$d, name=$n, account_number=$ac, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", name.Trim());
        command.Parameters.AddWithValue("$ac", string.IsNullOrWhiteSpace(accountNumber) ? DBNull.Value : accountNumber.Trim());
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void UpdatePartner(long id, long departmentId, string name, string? phone, decimal discountPercent, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE partners SET department_id=$d, name=$n, phone=$p, discount_percent=$dp, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", (name ?? "").Trim());
        command.Parameters.AddWithValue("$p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
        command.Parameters.AddWithValue("$dp", discountPercent);
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void DeleteBank(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM banks WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void DeleteExtraIncomeSource(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM extra_income_sources WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void DeletePartner(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM partners WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<InhouseContactRow> ListInhouseContacts(long departmentId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, department_id, full_name, phone, active FROM inhouse_contacts WHERE department_id=$d ORDER BY id;";
        command.Parameters.AddWithValue("$d", departmentId);
        return ReadInhouseContacts(command);
    }

    public long InsertInhouseContact(long departmentId, string fullName, string? phone)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return 0;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO inhouse_contacts (department_id, full_name, phone, active) VALUES ($d, $n, $p, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", fullName.Trim());
        command.Parameters.AddWithValue("$p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateInhouseContact(long id, long departmentId, string fullName, string? phone, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE inhouse_contacts SET department_id=$d, full_name=$n, phone=$p, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$n", (fullName ?? "").Trim());
        command.Parameters.AddWithValue("$p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void DeleteInhouseContact(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM inhouse_contacts WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public sealed record IdNameRow
    {
        public long Id { get; init; }
        public string Name { get; init; } = "";
        public bool Active { get; init; }
    }

    public sealed class SupplierRow
    {
        // UI-only sequential row number (not stored in DB).
        public int DisplayId { get; set; }
        public long Id { get; set; }
        public long DepartmentId { get; set; }
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Nid { get; set; } = "";
        public string BankName { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public bool Active { get; set; }
    }

    public sealed class BankRow
    {
        // UI-only sequential row number (not stored in DB).
        public int DisplayId { get; set; }
        public long Id { get; set; }
        public long DepartmentId { get; set; }
        public string Name { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public bool Active { get; set; }
    }

    public sealed class ExtraIncomeSourceRow
    {
        // UI-only sequential row number (not stored in DB).
        public int DisplayId { get; set; }
        public long Id { get; set; }
        public long DepartmentId { get; set; }
        public string Name { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public bool Active { get; set; }
    }

    public sealed class PartnerRow
    {
        // UI-only sequential row number (not stored in DB).
        public int DisplayId { get; set; }
        public long Id { get; set; }
        public long DepartmentId { get; set; }
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public decimal DiscountPercent { get; set; }
        public bool Active { get; set; }
    }

    public sealed class InhouseContactRow
    {
        // UI-only sequential row number (not stored in DB).
        public int DisplayId { get; set; }
        public long Id { get; set; }
        public long DepartmentId { get; set; }
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
        public bool Active { get; set; }
    }

    private static IReadOnlyList<IdNameRow> ReadIdNameRows(SqliteCommand command)
    {
        var results = new List<IdNameRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new IdNameRow
            {
                Id = reader.GetInt64(0),
                Name = reader.GetString(1),
                Active = reader.GetInt32(2) != 0,
            });
        }
        return results;
    }

    private static IReadOnlyList<SupplierRow> ReadSuppliers(SqliteCommand command)
    {
        var results = new List<SupplierRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new SupplierRow
            {
                Id = reader.GetInt64(0),
                DepartmentId = reader.GetInt64(1),
                Name = reader.GetString(2),
                Phone = reader.IsDBNull(3) ? "" : reader.GetString(3),
                Nid = reader.IsDBNull(4) ? "" : reader.GetString(4),
                BankName = reader.IsDBNull(5) ? "" : reader.GetString(5),
                AccountNumber = reader.IsDBNull(6) ? "" : reader.GetString(6),
                Active = reader.GetInt32(7) != 0,
            });
        }
        return results;
    }

    private static IReadOnlyList<PartnerRow> ReadPartners(SqliteCommand command)
    {
        var results = new List<PartnerRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new PartnerRow
            {
                Id = reader.GetInt64(0),
                DepartmentId = reader.GetInt64(1),
                Name = reader.GetString(2),
                Phone = reader.IsDBNull(3) ? "" : reader.GetString(3),
                DiscountPercent = reader.GetDecimal(4),
                Active = reader.GetInt32(5) != 0,
            });
        }
        return results;
    }

    private static IReadOnlyList<InhouseContactRow> ReadInhouseContacts(SqliteCommand command)
    {
        var results = new List<InhouseContactRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new InhouseContactRow
            {
                Id = reader.GetInt64(0),
                DepartmentId = reader.GetInt64(1),
                FullName = reader.GetString(2),
                Phone = reader.IsDBNull(3) ? "" : reader.GetString(3),
                Active = reader.GetInt32(4) != 0,
            });
        }
        return results;
    }

    private static IReadOnlyList<BankRow> ReadBanks(SqliteCommand command)
    {
        var results = new List<BankRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new BankRow
            {
                Id = reader.GetInt64(0),
                DepartmentId = reader.GetInt64(1),
                Name = reader.GetString(2),
                AccountNumber = reader.IsDBNull(3) ? "" : reader.GetString(3),
                Active = reader.GetInt32(4) != 0,
            });
        }
        return results;
    }

    private static IReadOnlyList<ExtraIncomeSourceRow> ReadExtraIncomeSources(SqliteCommand command)
    {
        var results = new List<ExtraIncomeSourceRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new ExtraIncomeSourceRow
            {
                Id = reader.GetInt64(0),
                DepartmentId = reader.GetInt64(1),
                Name = reader.GetString(2),
                AccountNumber = reader.IsDBNull(3) ? "" : reader.GetString(3),
                Active = reader.GetInt32(4) != 0,
            });
        }
        return results;
    }

    public sealed class DayExtraIncomeRow
    {
        public long SourceId { get; set; }
        public string Name { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public decimal Amount { get; set; }
    }

    public IReadOnlyList<DayExtraIncomeRow> ListDayExtraIncomeEntries(long departmentId, DateOnly date)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT e.source_kind, COALESCE(s.name, ''), COALESCE(s.account_number, ''), e.amount
FROM day_extra_income_entries e
LEFT JOIN extra_income_sources s ON s.id = e.source_kind
WHERE e.department = $d AND e.date = $date
ORDER BY e.source_kind;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));

        var results = new List<DayExtraIncomeRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new DayExtraIncomeRow
            {
                SourceId = reader.GetInt64(0),
                Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                AccountNumber = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Amount = reader.GetDecimal(3),
            });
        }
        return results;
    }

    public void ReplaceDayExtraIncomeEntries(long departmentId, DateOnly date, IEnumerable<(long SourceId, decimal Amount)> entries)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();

        using (var del = connection.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM day_extra_income_entries WHERE department = $d AND date = $date;";
            del.Parameters.AddWithValue("$d", departmentId);
            del.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            del.ExecuteNonQuery();
        }

        foreach (var (sourceId, amount) in entries.Where(x => x.SourceId > 0 && x.Amount != 0m))
        {
            using var ins = connection.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT OR REPLACE INTO day_extra_income_entries (department, date, source_kind, amount)
VALUES ($d, $date, $source, $amount);
";
            ins.Parameters.AddWithValue("$d", departmentId);
            ins.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$source", sourceId);
            ins.Parameters.AddWithValue("$amount", amount);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
    }

	    public sealed class ShiftBankPaymentRow
	    {
	        public long BankId { get; set; }
	        public string BankName { get; set; } = "";
	        public decimal Amount { get; set; }
	    }

	    public sealed class ShiftInhousePaymentRow
	    {
	        public long InhouseContactId { get; set; }
	        public string FullName { get; set; } = "";
	        public decimal Amount { get; set; }
	    }

	    public sealed class ShiftPartnerPaymentRow
	    {
	        public long PartnerId { get; set; }
	        public string PartnerName { get; set; } = "";
	        public decimal DiscountPercent { get; set; }
	        public decimal Amount { get; set; }
	    }

    public IReadOnlyList<ShiftBankPaymentRow> ListShiftBankPayments(long departmentId, DateOnly date, int shiftIndex)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT p.bank_id, COALESCE(b.name, ''), p.amount
FROM department_shift_bank_payments p
LEFT JOIN banks b ON b.id = p.bank_id
WHERE p.department_id = $d AND p.date = $date AND p.shift_index = $s
ORDER BY p.bank_id;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$s", shiftIndex);
        var results = new List<ShiftBankPaymentRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new ShiftBankPaymentRow
            {
                BankId = reader.GetInt64(0),
                BankName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                Amount = reader.GetDecimal(2),
            });
        }
        return results;
    }

    public IReadOnlyList<ShiftPartnerPaymentRow> ListShiftPartnerPayments(long departmentId, DateOnly date, int shiftIndex)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT p.partner_id, COALESCE(t.name, ''), COALESCE(t.discount_percent, 0), p.amount
FROM department_shift_partner_payments p
LEFT JOIN partners t ON t.id = p.partner_id
WHERE p.department_id = $d AND p.date = $date AND p.shift_index = $s
ORDER BY p.partner_id;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$s", shiftIndex);
        var results = new List<ShiftPartnerPaymentRow>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new ShiftPartnerPaymentRow
            {
                PartnerId = reader.GetInt64(0),
                PartnerName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                DiscountPercent = reader.GetDecimal(2),
                Amount = reader.GetDecimal(3),
            });
        }
        return results;
    }

	    public void ReplaceShiftBankPayments(long departmentId, DateOnly date, int shiftIndex, IEnumerable<(long bankId, decimal amount)> payments)
	    {
	        using var connection = Open();
	        using var tx = connection.BeginTransaction();

        using (var del = connection.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM department_shift_bank_payments WHERE department_id=$d AND date=$date AND shift_index=$s;";
            del.Parameters.AddWithValue("$d", departmentId);
            del.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            del.Parameters.AddWithValue("$s", shiftIndex);
            del.ExecuteNonQuery();
        }

        foreach (var (bankId, amount) in payments)
        {
            if (bankId <= 0) continue;
            using var ins = connection.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT INTO department_shift_bank_payments (department_id, date, shift_index, bank_id, amount)
VALUES ($d, $date, $s, $b, $a);
";
            ins.Parameters.AddWithValue("$d", departmentId);
            ins.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            ins.Parameters.AddWithValue("$s", shiftIndex);
            ins.Parameters.AddWithValue("$b", bankId);
            ins.Parameters.AddWithValue("$a", amount);
            ins.ExecuteNonQuery();
        }

	        tx.Commit();
	    }

	    public void ReplaceShiftPartnerPayments(long departmentId, DateOnly date, int shiftIndex, IEnumerable<(long partnerId, decimal amount)> payments)
	    {
	        using var connection = Open();
	        using var tx = connection.BeginTransaction();

	        using (var del = connection.CreateCommand())
	        {
	            del.Transaction = tx;
	            del.CommandText = "DELETE FROM department_shift_partner_payments WHERE department_id=$d AND date=$date AND shift_index=$s;";
	            del.Parameters.AddWithValue("$d", departmentId);
	            del.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
	            del.Parameters.AddWithValue("$s", shiftIndex);
	            del.ExecuteNonQuery();
	        }

	        foreach (var (partnerId, amount) in payments)
	        {
	            if (partnerId <= 0) continue;
	            using var ins = connection.CreateCommand();
	            ins.Transaction = tx;
	            ins.CommandText = @"
INSERT INTO department_shift_partner_payments (department_id, date, shift_index, partner_id, amount)
VALUES ($d, $date, $s, $p, $a);
";
	            ins.Parameters.AddWithValue("$d", departmentId);
	            ins.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
	            ins.Parameters.AddWithValue("$s", shiftIndex);
	            ins.Parameters.AddWithValue("$p", partnerId);
	            ins.Parameters.AddWithValue("$a", amount);
	            ins.ExecuteNonQuery();
	        }

	        tx.Commit();
	    }

	    public IReadOnlyList<ShiftInhousePaymentRow> ListShiftInhousePayments(long departmentId, DateOnly date, int shiftIndex)
	    {
	        using var connection = Open();
	        using var command = connection.CreateCommand();
	        command.CommandText = @"
	SELECT p.inhouse_contact_id, COALESCE(c.full_name, ''), p.amount
	FROM department_shift_inhouse_payments p
	LEFT JOIN inhouse_contacts c ON c.id = p.inhouse_contact_id
	WHERE p.department_id = $d AND p.date = $date AND p.shift_index = $s
	ORDER BY p.inhouse_contact_id;
	";
	        command.Parameters.AddWithValue("$d", departmentId);
	        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
	        command.Parameters.AddWithValue("$s", shiftIndex);
	        var results = new List<ShiftInhousePaymentRow>();
	        using var reader = command.ExecuteReader();
	        while (reader.Read())
	        {
	            results.Add(new ShiftInhousePaymentRow
	            {
	                InhouseContactId = reader.GetInt64(0),
	                FullName = reader.IsDBNull(1) ? "" : reader.GetString(1),
	                Amount = reader.GetDecimal(2),
	            });
	        }
	        return results;
	    }

	    public void ReplaceShiftInhousePayments(long departmentId, DateOnly date, int shiftIndex, IEnumerable<(long inhouseContactId, decimal amount)> payments)
	    {
	        using var connection = Open();
	        using var tx = connection.BeginTransaction();

	        using (var del = connection.CreateCommand())
	        {
	            del.Transaction = tx;
	            del.CommandText = "DELETE FROM department_shift_inhouse_payments WHERE department_id=$d AND date=$date AND shift_index=$s;";
	            del.Parameters.AddWithValue("$d", departmentId);
	            del.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
	            del.Parameters.AddWithValue("$s", shiftIndex);
	            del.ExecuteNonQuery();
	        }

	        foreach (var (contactId, amount) in payments)
	        {
	            if (contactId <= 0) continue;
	            using var ins = connection.CreateCommand();
	            ins.Transaction = tx;
	            ins.CommandText = @"
	INSERT INTO department_shift_inhouse_payments (department_id, date, shift_index, inhouse_contact_id, amount)
	VALUES ($d, $date, $s, $c, $a);
	";
	            ins.Parameters.AddWithValue("$d", departmentId);
	            ins.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
	            ins.Parameters.AddWithValue("$s", shiftIndex);
	            ins.Parameters.AddWithValue("$c", contactId);
	            ins.Parameters.AddWithValue("$a", amount);
	            ins.ExecuteNonQuery();
	        }

	        tx.Commit();
	    }

    public long InsertDepartment(string name)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = @"
INSERT INTO departments (name, active) VALUES ($n, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$n", name);
        var id = (long)command.ExecuteScalar()!;

        using (var ins = connection.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT OR IGNORE INTO department_shift_defs (department_id, shift_index, name, enabled)
VALUES ($d, 0, 'Full Day', 1),
       ($d, 1, 'PM', 0);
";
            ins.Parameters.AddWithValue("$d", id);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
        return id;
    }

    public void EnsureDepartment(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        name = name.Trim();

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM departments WHERE lower(name) = lower($n) LIMIT 1;";
        command.Parameters.AddWithValue("$n", name);
        if (command.ExecuteScalar() is not null) return;

        InsertDepartment(name);
    }

    public void UpdateDepartment(long id, string name, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE departments SET name=$n, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$n", name);
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void DeleteDepartment(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
DELETE FROM department_shifts WHERE department_id = $id;
DELETE FROM department_shift_defs WHERE department_id = $id;
DELETE FROM department_shift_entries WHERE department_id = $id;
DELETE FROM departments WHERE id = $id;
";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<ShiftDefinition> ListShifts()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, sort_order, active FROM shifts ORDER BY sort_order, id;";
        var results = new List<ShiftDefinition>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new ShiftDefinition
            {
                Id = reader.GetInt64(0),
                Name = reader.GetString(1),
                SortOrder = reader.GetInt32(2),
                Active = reader.GetInt32(3) != 0,
            });
        }
        return results;
    }

    public long InsertShift(string name, int sortOrder)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO shifts (name, sort_order, active) VALUES ($n, $o, 1);
SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$n", name);
        command.Parameters.AddWithValue("$o", sortOrder);
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateShift(long id, string name, int sortOrder, bool active)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE shifts SET name=$n, sort_order=$o, active=$a WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$n", name);
        command.Parameters.AddWithValue("$o", sortOrder);
        command.Parameters.AddWithValue("$a", active ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void DeleteShift(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
DELETE FROM department_shifts WHERE shift_id = $id;
DELETE FROM shifts WHERE id = $id;
";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<DepartmentShiftDefinition> ListDepartmentShifts(long departmentId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT department_id, shift_index, name, enabled
FROM department_shift_defs
WHERE department_id = $d
ORDER BY shift_index;
";
        command.Parameters.AddWithValue("$d", departmentId);
        var results = new List<DepartmentShiftDefinition>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new DepartmentShiftDefinition
            {
                DepartmentId = reader.GetInt64(0),
                ShiftIndex = reader.GetInt32(1),
                Name = reader.GetString(2),
                Enabled = reader.GetInt32(3) != 0,
            });
        }
        return results;
    }

    public void SetDepartmentShiftEnabled(long departmentId, int shiftIndex, bool enabled)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO department_shift_defs (department_id, shift_index, name, enabled)
VALUES ($d, $i, CASE WHEN $i = 0 THEN 'AM' ELSE 'PM' END, $e)
ON CONFLICT(department_id, shift_index) DO UPDATE SET
  enabled=excluded.enabled;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$i", shiftIndex);
        command.Parameters.AddWithValue("$e", enabled ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void UpsertDepartmentShiftDef(long departmentId, int shiftIndex, string name, bool enabled)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO department_shift_defs (department_id, shift_index, name, enabled)
VALUES ($d, $i, $n, $e)
ON CONFLICT(department_id, shift_index) DO UPDATE SET
  name=excluded.name,
  enabled=excluded.enabled;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$i", shiftIndex);
        command.Parameters.AddWithValue("$n", string.IsNullOrWhiteSpace(name) ? (shiftIndex == 0 ? "AM" : "PM") : name.Trim());
        command.Parameters.AddWithValue("$e", enabled ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void ReplaceDepartmentShifts(long departmentId, IReadOnlyList<string> shiftNamesInOrder)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();

        using (var del = connection.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM department_shift_defs WHERE department_id = $d;";
            del.Parameters.AddWithValue("$d", departmentId);
            del.ExecuteNonQuery();
        }

        for (var i = 0; i < shiftNamesInOrder.Count; i++)
        {
            using var ins = connection.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT INTO department_shift_defs (department_id, shift_index, name)
VALUES ($d, $i, $n);
";
            ins.Parameters.AddWithValue("$d", departmentId);
            ins.Parameters.AddWithValue("$i", i);
            ins.Parameters.AddWithValue("$n", shiftNamesInOrder[i]);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public void UpsertDepartmentShiftEntry(DepartmentShiftEntry entry)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO department_shift_entries (
  department_id, date, shift_index,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko, percentages_out,
  expenses, extra_income, stuff, inhouse, meaning
)
VALUES (
  $d, $date, $i,
  $sales, $payouts, $opening, $over, $short, $dep,
  $coffee, $delivery,
  $visa, $visa_equity, $visa_bpr, $equity, $bpr, $im_bank,
  $vuba, $amafi, $percentages_out,
  $expenses, $extra_income, $stuff, $inhouse, $meaning
)
ON CONFLICT(department_id, date, shift_index) DO UPDATE SET
  sales=excluded.sales,
  payouts=excluded.payouts,
  opening=excluded.opening,
  over=excluded.over,
  short=excluded.short,
  deposits=excluded.deposits,
  coffee=excluded.coffee,
  delivery=excluded.delivery,
  visa=excluded.visa,
  visa_equity=excluded.visa_equity,
  visa_bpr=excluded.visa_bpr,
  equity=excluded.equity,
  bpr=excluded.bpr,
  im_bank=excluded.im_bank,
  vubavuba_net_received=excluded.vubavuba_net_received,
  amafi_inkoko=excluded.amafi_inkoko,
  percentages_out=excluded.percentages_out,
  expenses=excluded.expenses,
  extra_income=excluded.extra_income,
  stuff=excluded.stuff,
  inhouse=excluded.inhouse,
  meaning=excluded.meaning;
";
        command.Parameters.AddWithValue("$d", entry.DepartmentId);
        command.Parameters.AddWithValue("$date", entry.Date.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$i", entry.ShiftIndex);
        command.Parameters.AddWithValue("$sales", entry.Sales);
        command.Parameters.AddWithValue("$payouts", entry.Payouts);
        command.Parameters.AddWithValue("$opening", entry.Opening);
        command.Parameters.AddWithValue("$over", entry.Over);
        command.Parameters.AddWithValue("$short", entry.Short);
        command.Parameters.AddWithValue("$dep", entry.Deposits);
        command.Parameters.AddWithValue("$coffee", entry.Coffee);
        command.Parameters.AddWithValue("$delivery", entry.Delivery);
        command.Parameters.AddWithValue("$visa", entry.Visa);
        command.Parameters.AddWithValue("$visa_equity", (object?)entry.VisaEquity ?? DBNull.Value);
        command.Parameters.AddWithValue("$visa_bpr", (object?)entry.VisaBpr ?? DBNull.Value);
        command.Parameters.AddWithValue("$equity", (object?)entry.Equity ?? DBNull.Value);
        command.Parameters.AddWithValue("$bpr", (object?)entry.Bpr ?? DBNull.Value);
        command.Parameters.AddWithValue("$im_bank", (object?)entry.ImBank ?? DBNull.Value);
        command.Parameters.AddWithValue("$vuba", (object?)entry.VubaVubaNetReceived ?? DBNull.Value);
        command.Parameters.AddWithValue("$amafi", (object?)entry.AmafiInkoko ?? DBNull.Value);
        command.Parameters.AddWithValue("$percentages_out", entry.PercentagesOut);
        command.Parameters.AddWithValue("$expenses", entry.Expenses);
        command.Parameters.AddWithValue("$extra_income", entry.ExtraIncome);
        command.Parameters.AddWithValue("$stuff", entry.Stuff);
        command.Parameters.AddWithValue("$inhouse", entry.Inhouse);
        command.Parameters.AddWithValue("$meaning", (object?)entry.Meaning ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<DepartmentShiftEntry> ListDepartmentShiftEntries(long departmentId, DateOnly date)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT
  department_id, date, shift_index,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko, percentages_out,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason, deposits_code, deposits_momo
FROM department_shift_entries
WHERE department_id = $d AND date = $date
ORDER BY shift_index;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));

        var results = new List<DepartmentShiftEntry>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new DepartmentShiftEntry
            {
                DepartmentId = reader.GetInt64(0),
                Date = DateOnly.Parse(reader.GetString(1)),
                ShiftIndex = reader.GetInt32(2),
                Sales = reader.GetDecimal(3),
                Payouts = reader.GetDecimal(4),
                Opening = reader.GetDecimal(5),
                Over = reader.GetDecimal(6),
                Short = reader.GetDecimal(7),
                Deposits = reader.GetDecimal(8),
                Coffee = reader.GetDecimal(9),
                Delivery = reader.GetDecimal(10),
                Visa = reader.GetDecimal(11),
                VisaEquity = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
                VisaBpr = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
                Equity = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
                Bpr = reader.IsDBNull(15) ? null : reader.GetDecimal(15),
                ImBank = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
                VubaVubaNetReceived = reader.IsDBNull(17) ? null : reader.GetDecimal(17),
                AmafiInkoko = reader.IsDBNull(18) ? null : reader.GetDecimal(18),
                PercentagesOut = reader.GetDecimal(19),
                Expenses = reader.GetDecimal(20),
                ExtraIncome = reader.GetDecimal(21),
                Stuff = reader.GetDecimal(22),
                Inhouse = reader.GetDecimal(23),
                Meaning = reader.IsDBNull(24) ? null : reader.GetString(24),
                Advance = reader.GetDecimal(25),
                Staff = reader.GetDecimal(26),
                Apartment = reader.GetDecimal(27),
                Reason = reader.IsDBNull(28) ? null : reader.GetString(28),
                DepositsCode = reader.GetDecimal(29),
                DepositsMomo = reader.GetDecimal(30),
            });
        }
        return results;
    }

    public IReadOnlyList<DepartmentShiftEntry> ListDepartmentShiftEntries(long departmentId, DateOnly start, DateOnly end)
    {
        if (end < start) (start, end) = (end, start);

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT
  department_id, date, shift_index,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko, percentages_out,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason, deposits_code, deposits_momo
FROM department_shift_entries
WHERE department_id = $d AND date >= $start AND date <= $end
ORDER BY date, shift_index;
";
        command.Parameters.AddWithValue("$d", departmentId);
        command.Parameters.AddWithValue("$start", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$end", end.ToString("yyyy-MM-dd"));

        var results = new List<DepartmentShiftEntry>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new DepartmentShiftEntry
            {
                DepartmentId = reader.GetInt64(0),
                Date = DateOnly.Parse(reader.GetString(1)),
                ShiftIndex = reader.GetInt32(2),
                Sales = reader.GetDecimal(3),
                Payouts = reader.GetDecimal(4),
                Opening = reader.GetDecimal(5),
                Over = reader.GetDecimal(6),
                Short = reader.GetDecimal(7),
                Deposits = reader.GetDecimal(8),
                Coffee = reader.GetDecimal(9),
                Delivery = reader.GetDecimal(10),
                Visa = reader.GetDecimal(11),
                VisaEquity = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
                VisaBpr = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
                Equity = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
                Bpr = reader.IsDBNull(15) ? null : reader.GetDecimal(15),
                ImBank = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
                VubaVubaNetReceived = reader.IsDBNull(17) ? null : reader.GetDecimal(17),
                AmafiInkoko = reader.IsDBNull(18) ? null : reader.GetDecimal(18),
                PercentagesOut = reader.GetDecimal(19),
                Expenses = reader.GetDecimal(20),
                ExtraIncome = reader.GetDecimal(21),
                Stuff = reader.GetDecimal(22),
                Inhouse = reader.GetDecimal(23),
                Meaning = reader.IsDBNull(24) ? null : reader.GetString(24),
                Advance = reader.GetDecimal(25),
                Staff = reader.GetDecimal(26),
                Apartment = reader.GetDecimal(27),
                Reason = reader.IsDBNull(28) ? null : reader.GetString(28),
                DepositsCode = reader.GetDecimal(29),
                DepositsMomo = reader.GetDecimal(30),
            });
        }
        return results;
    }

    public void UpsertDepartmentDayAdjustments(
        long departmentId,
        DateOnly date,
        decimal expenses,
        decimal extraIncome,
        decimal stuff,
        decimal inhouse,
        string? meaning,
        decimal advance,
        decimal staff,
        decimal apartment,
        string? reason,
        decimal depositsCode,
        decimal depositsMomo)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();

        for (var shiftIndex = 0; shiftIndex <= 1; shiftIndex++)
        {
            using (var ins = connection.CreateCommand())
            {
                ins.Transaction = tx;
                ins.CommandText = @"
INSERT OR IGNORE INTO department_shift_entries (
  department_id, date, shift_index,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko, percentages_out,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason, deposits_code, deposits_momo
)
VALUES (
  $d, $date, $i,
  0, 0, 0, 0, 0, 0,
  0, 0,
  0, NULL, NULL, NULL, NULL, NULL,
  NULL, NULL, 0,
  $expenses, $extra_income, $stuff, $inhouse, $meaning,
  $advance, $staff, $apartment, $reason, $deposits_code, $deposits_momo
);
";
                ins.Parameters.AddWithValue("$d", departmentId);
                ins.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
                ins.Parameters.AddWithValue("$i", shiftIndex);
                ins.Parameters.AddWithValue("$expenses", expenses);
                ins.Parameters.AddWithValue("$extra_income", extraIncome);
                ins.Parameters.AddWithValue("$stuff", stuff);
                ins.Parameters.AddWithValue("$inhouse", inhouse);
                ins.Parameters.AddWithValue("$meaning", (object?)meaning ?? DBNull.Value);
                ins.Parameters.AddWithValue("$advance", advance);
                ins.Parameters.AddWithValue("$staff", staff);
                ins.Parameters.AddWithValue("$apartment", apartment);
                ins.Parameters.AddWithValue("$reason", (object?)reason ?? DBNull.Value);
                ins.Parameters.AddWithValue("$deposits_code", depositsCode);
                ins.Parameters.AddWithValue("$deposits_momo", depositsMomo);
                ins.ExecuteNonQuery();
            }
        }

        using (var upd = connection.CreateCommand())
        {
            upd.Transaction = tx;
            upd.CommandText = @"
UPDATE department_shift_entries
SET expenses = $expenses,
    extra_income = $extra_income,
    stuff = $stuff,
    inhouse = $inhouse,
    meaning = $meaning,
    advance = $advance,
    staff = $staff,
    apartment = $apartment,
    reason = $reason,
    deposits_code = $deposits_code,
    deposits_momo = $deposits_momo
WHERE department_id = $d AND date = $date;
";
            upd.Parameters.AddWithValue("$d", departmentId);
            upd.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
            upd.Parameters.AddWithValue("$expenses", expenses);
            upd.Parameters.AddWithValue("$extra_income", extraIncome);
            upd.Parameters.AddWithValue("$stuff", stuff);
            upd.Parameters.AddWithValue("$inhouse", inhouse);
            upd.Parameters.AddWithValue("$meaning", (object?)meaning ?? DBNull.Value);
            upd.Parameters.AddWithValue("$advance", advance);
            upd.Parameters.AddWithValue("$staff", staff);
            upd.Parameters.AddWithValue("$apartment", apartment);
            upd.Parameters.AddWithValue("$reason", (object?)reason ?? DBNull.Value);
            upd.Parameters.AddWithValue("$deposits_code", depositsCode);
            upd.Parameters.AddWithValue("$deposits_momo", depositsMomo);
            upd.ExecuteNonQuery();
        }

        tx.Commit();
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
        command.CommandText = @"
INSERT INTO shift_entries (
  department, date, shift,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason, deposits_code, deposits_momo,
  vubavuba_gross, vubavuba_commission_rate, vubavuba_payout_received
)
VALUES (
  $department, $date, $shift,
  $sales, $payouts, $opening, $over, $short, $deposits,
  $coffee, $delivery,
  $visa, $visa_equity, $visa_bpr, $equity, $bpr, $im_bank,
  $vubavuba_net_received, $amafi_inkoko,
  $expenses, $extra_income, $stuff, $inhouse, $meaning,
  $advance, $staff, $apartment, $reason, $deposits_code, $deposits_momo,
  $vubavuba_gross, $vubavuba_commission_rate, $vubavuba_payout_received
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
  visa_equity = excluded.visa_equity,
  visa_bpr = excluded.visa_bpr,
  equity = excluded.equity,
  bpr = excluded.bpr,
  im_bank = excluded.im_bank,
  vubavuba_net_received = excluded.vubavuba_net_received,
  amafi_inkoko = excluded.amafi_inkoko,
  expenses = excluded.expenses,
  extra_income = excluded.extra_income,
  stuff = excluded.stuff,
  inhouse = excluded.inhouse,
  meaning = excluded.meaning,
  advance = excluded.advance,
  staff = excluded.staff,
  apartment = excluded.apartment,
  reason = excluded.reason,
  deposits_code = excluded.deposits_code,
  deposits_momo = excluded.deposits_momo,
  vubavuba_gross = excluded.vubavuba_gross,
  vubavuba_commission_rate = excluded.vubavuba_commission_rate,
  vubavuba_payout_received = excluded.vubavuba_payout_received;
";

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
        command.Parameters.AddWithValue("$visa_equity", (object?)entry.VisaEquity ?? DBNull.Value);
        command.Parameters.AddWithValue("$visa_bpr", (object?)entry.VisaBpr ?? DBNull.Value);
        command.Parameters.AddWithValue("$equity", (object?)entry.Equity ?? DBNull.Value);
        command.Parameters.AddWithValue("$bpr", (object?)entry.Bpr ?? DBNull.Value);
        command.Parameters.AddWithValue("$im_bank", (object?)entry.ImBank ?? DBNull.Value);

        command.Parameters.AddWithValue("$vubavuba_net_received", (object?)entry.VubaVubaNetReceived ?? DBNull.Value);
        command.Parameters.AddWithValue("$amafi_inkoko", (object?)entry.AmafiInkoko ?? DBNull.Value);
        command.Parameters.AddWithValue("$expenses", (object?)entry.Expenses ?? DBNull.Value);
        command.Parameters.AddWithValue("$extra_income", (object?)entry.ExtraIncome ?? DBNull.Value);
        command.Parameters.AddWithValue("$stuff", (object?)entry.Stuff ?? DBNull.Value);
        command.Parameters.AddWithValue("$inhouse", (object?)entry.Inhouse ?? DBNull.Value);
        command.Parameters.AddWithValue("$meaning", (object?)entry.Meaning ?? DBNull.Value);
        command.Parameters.AddWithValue("$advance", (object?)entry.Advance ?? DBNull.Value);
        command.Parameters.AddWithValue("$staff", (object?)entry.Staff ?? DBNull.Value);
        command.Parameters.AddWithValue("$apartment", (object?)entry.Apartment ?? DBNull.Value);
        command.Parameters.AddWithValue("$reason", (object?)entry.Reason ?? DBNull.Value);
        command.Parameters.AddWithValue("$deposits_code", (object?)entry.DepositsCode ?? DBNull.Value);
        command.Parameters.AddWithValue("$deposits_momo", (object?)entry.DepositsMomo ?? DBNull.Value);
        command.Parameters.AddWithValue("$vubavuba_gross", DBNull.Value);
        command.Parameters.AddWithValue("$vubavuba_commission_rate", DBNull.Value);
        command.Parameters.AddWithValue("$vubavuba_payout_received", DBNull.Value);

        command.ExecuteNonQuery();
    }

    public IReadOnlyList<ShiftEntry> ListShiftEntries(Department department, DateOnly date)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT
  department, date, shift,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason, deposits_code, deposits_momo,
  vubavuba_gross, vubavuba_commission_rate, vubavuba_payout_received
FROM shift_entries
WHERE department = $department AND date = $date
ORDER BY shift;
";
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
                VisaEquity = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
                VisaBpr = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
                Equity = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
                Bpr = reader.IsDBNull(15) ? null : reader.GetDecimal(15),
                ImBank = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
                VubaVubaNetReceived = reader.IsDBNull(17) ? null : reader.GetDecimal(17),
                AmafiInkoko = reader.IsDBNull(18) ? null : reader.GetDecimal(18),
                Expenses = reader.IsDBNull(19) ? null : reader.GetDecimal(19),
                ExtraIncome = reader.IsDBNull(20) ? null : reader.GetDecimal(20),
                Stuff = reader.IsDBNull(21) ? null : reader.GetDecimal(21),
                Inhouse = reader.IsDBNull(22) ? null : reader.GetDecimal(22),
                Meaning = reader.IsDBNull(23) ? null : reader.GetDecimal(23),
                Advance = reader.IsDBNull(24) ? null : reader.GetDecimal(24),
                Staff = reader.IsDBNull(25) ? null : reader.GetDecimal(25),
                Apartment = reader.IsDBNull(26) ? null : reader.GetDecimal(26),
                Reason = reader.IsDBNull(27) ? null : reader.GetString(27),
                DepositsCode = reader.IsDBNull(28) ? null : reader.GetDecimal(28),
                DepositsMomo = reader.IsDBNull(29) ? null : reader.GetDecimal(29),
            });
        }

        return results;
    }

    public IReadOnlyList<ShiftEntry> ListShiftEntries(Department department, DateOnly start, DateOnly end)
    {
        if (end < start) (start, end) = (end, start);

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT
  department, date, shift,
  sales, payouts, opening, over, short, deposits,
  coffee, delivery,
  visa, visa_equity, visa_bpr, equity, bpr, im_bank,
  vubavuba_net_received, amafi_inkoko,
  expenses, extra_income, stuff, inhouse, meaning,
  advance, staff, apartment, reason, deposits_code, deposits_momo
FROM shift_entries
WHERE department = $department AND date >= $start AND date <= $end
ORDER BY date, shift;
";
        command.Parameters.AddWithValue("$department", (int)department);
        command.Parameters.AddWithValue("$start", start.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$end", end.ToString("yyyy-MM-dd"));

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
                VisaEquity = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
                VisaBpr = reader.IsDBNull(13) ? null : reader.GetDecimal(13),
                Equity = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
                Bpr = reader.IsDBNull(15) ? null : reader.GetDecimal(15),
                ImBank = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
                VubaVubaNetReceived = reader.IsDBNull(17) ? null : reader.GetDecimal(17),
                AmafiInkoko = reader.IsDBNull(18) ? null : reader.GetDecimal(18),
                Expenses = reader.IsDBNull(19) ? null : reader.GetDecimal(19),
                ExtraIncome = reader.IsDBNull(20) ? null : reader.GetDecimal(20),
                Stuff = reader.IsDBNull(21) ? null : reader.GetDecimal(21),
                Inhouse = reader.IsDBNull(22) ? null : reader.GetDecimal(22),
                Meaning = reader.IsDBNull(23) ? null : reader.GetDecimal(23),
                Advance = reader.IsDBNull(24) ? null : reader.GetDecimal(24),
                Staff = reader.IsDBNull(25) ? null : reader.GetDecimal(25),
                Apartment = reader.IsDBNull(26) ? null : reader.GetDecimal(26),
                Reason = reader.IsDBNull(27) ? null : reader.GetString(27),
                DepositsCode = reader.IsDBNull(28) ? null : reader.GetDecimal(28),
                DepositsMomo = reader.IsDBNull(29) ? null : reader.GetDecimal(29),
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
