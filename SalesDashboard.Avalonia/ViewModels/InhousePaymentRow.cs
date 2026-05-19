using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class InhousePaymentRow : NotifyBase
{
    private SqliteAppDb.InhouseContactRow? _contact;
    private decimal _amAmount;
    private decimal _pmAmount;
    private string _amAmountText = "";
    private string _pmAmountText = "";

    public SqliteAppDb.InhouseContactRow? Contact
    {
        get => _contact;
        set { _contact = value; RaisePropertyChanged(); }
    }

    public long InhouseContactId => Contact?.Id ?? 0;

    public decimal AmAmount
    {
        get => _amAmount;
        set { _amAmount = value; RaisePropertyChanged(); }
    }

    public string AmAmountText
    {
        get => _amAmountText;
        set
        {
            _amAmountText = value;
            RaisePropertyChanged();
            if (decimal.TryParse((_amAmountText ?? "").Trim(), out var parsed))
            {
                AmAmount = parsed;
            }
            else if (string.IsNullOrWhiteSpace(_amAmountText))
            {
                AmAmount = 0m;
            }
        }
    }

    public decimal PmAmount
    {
        get => _pmAmount;
        set { _pmAmount = value; RaisePropertyChanged(); }
    }

    public string PmAmountText
    {
        get => _pmAmountText;
        set
        {
            _pmAmountText = value;
            RaisePropertyChanged();
            if (decimal.TryParse((_pmAmountText ?? "").Trim(), out var parsed))
            {
                PmAmount = parsed;
            }
            else if (string.IsNullOrWhiteSpace(_pmAmountText))
            {
                PmAmount = 0m;
            }
        }
    }
}

