using System.Windows;
using SalesDashboard.Core;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Desktop;

public partial class MainWindow : Window
{
    private readonly SqliteAppDb _db;
    private UserRole? _currentRole;

    public MainWindow()
    {
        InitializeComponent();

        var dbPath = AppDbPath.GetDefaultDbPath();
        _db = new SqliteAppDb(dbPath);
        _db.Initialize();

        if (!_db.HasAnyUsers())
        {
            const string tempPassword = "change-me";
            _db.EnsureUser("ceo", tempPassword, UserRole.CEO);
            _db.EnsureUser("head", tempPassword, UserRole.HeadAccountant);
            _db.EnsureUser("accountant_am", tempPassword, UserRole.ShiftAccountant);
            _db.EnsureUser("accountant_pm", tempPassword, UserRole.ShiftAccountant);

            LoginStatusText.Text =
                $"First run: created sample users (password: {tempPassword}). " +
                "Please change this in a future setup screen.";
        }
    }

    private void OnSignInClick(object sender, RoutedEventArgs e)
    {
        var username = UsernameBox.Text.Trim();
        var password = PasswordBox.Password;

        if (username.Length == 0)
        {
            LoginStatusText.Text = "Enter a username.";
            return;
        }

        var (ok, role) = _db.Authenticate(username, password);
        if (!ok)
        {
            LoginStatusText.Text = "Invalid username/password.";
            return;
        }

        _currentRole = role;
        ApplyRole(role);
        LoginStatusText.Text = $"Signed in as {role}.";
    }

    private void ApplyRole(UserRole role)
    {
        BakeryTab.IsEnabled = true;
        CeoTab.IsEnabled = role == UserRole.CEO;

        BakerySaveButton.IsEnabled = role is UserRole.ShiftAccountant or UserRole.HeadAccountant;

        RootTabs.SelectedItem = role == UserRole.CEO ? CeoTab : BakeryTab;
    }

    private void OnSaveBakeryShiftClick(object sender, RoutedEventArgs e)
    {
        if (BakeryDatePicker.SelectedDate is null)
        {
            BakeryTotalsText.Text = "Select a date.";
            return;
        }

        var date = DateOnly.FromDateTime(BakeryDatePicker.SelectedDate.Value);
        var shift = BakeryShiftBox.SelectedIndex == 0 ? ShiftType.AM : ShiftType.PM;

        var entry = new ShiftEntry
        {
            Department = Department.Bakery,
            Date = date,
            Shift = shift,
            Sales = ParseMoney(BakerySalesBox.Text),
            Payouts = ParseMoney(BakeryPayoutsBox.Text),
            Opening = 0m,
            Over = ParseMoney(BakeryOverBox.Text),
            Short = ParseMoney(BakeryShortBox.Text),
            Coffee = ParseMoney(BakeryCoffeeBox.Text),
            Visa = ParseMoney(BakeryVisaBox.Text),
            Delivery = ParseMoney(BakeryDeliveryBox.Text),
            Deposits = ParseMoney(BakeryDepositsBox.Text),
        };

        _db.UpsertShiftEntry(entry);
        RefreshBakeryDay(date);
    }

    private void OnRefreshBakeryDayClick(object sender, RoutedEventArgs e)
    {
        if (BakeryDatePicker.SelectedDate is null)
        {
            BakeryTotalsText.Text = "Select a date.";
            return;
        }

        RefreshBakeryDay(DateOnly.FromDateTime(BakeryDatePicker.SelectedDate.Value));
    }

    private void RefreshBakeryDay(DateOnly date)
    {
        var shifts = _db.ListShiftEntries(Department.Bakery, date);
        BakeryEntriesGrid.ItemsSource = shifts;

        var totals = DailyTotalsCalculator.Sum(Department.Bakery, date, shifts);
        BakeryTotalsText.Text =
            $"Sales: {totals.Sales:n0} | Payouts: {totals.Payouts:n0} | Over: {totals.Over:n0} | Short: {totals.Short:n0}\n" +
            $"Coffee: {totals.Coffee:n0} | VISA: {totals.Visa:n0} | Delivery: {totals.Delivery:n0} | Deposits: {totals.Deposits:n0}";
    }

    private static decimal ParseMoney(string raw)
    {
        var trimmed = raw.Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : 0m;
    }
}
