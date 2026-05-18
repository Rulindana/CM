using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BakeryAmPmViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private DateTimeOffset _date = DateTimeOffset.Now;
    private string _amSales = "";
    private string _amPayouts = "";
    private string _amOver = "";
    private string _amShort = "";
    private string _amCoffee = "";
    private string _amVisa = "";
    private string _amVisaEquity = "";
    private string _amVisaBpr = "";
    private string _amDelivery = "";
    private string _amDeposits = "";
    private string _amImBank = "";
    private string _amBprBank = "";
    private string _amEquity = "";
    private string _amAmafiInkoko = "";
    private string _amVubaVubaNetReceived = "";
    private string _amExpenses = "";
    private string _amExtraIncome = "";
    private string _amStuff = "";
    private string _amInhouse = "";
    private string _amMeaning = "";

    private string _pmSales = "";
    private string _pmPayouts = "";
    private string _pmOver = "";
    private string _pmShort = "";
    private string _pmCoffee = "";
    private string _pmVisa = "";
    private string _pmVisaEquity = "";
    private string _pmVisaBpr = "";
    private string _pmDelivery = "";
    private string _pmDeposits = "";
    private string _pmImBank = "";
    private string _pmBprBank = "";
    private string _pmEquity = "";
    private string _pmAmafiInkoko = "";
    private string _pmVubaVubaNetReceived = "";
    private string _pmExpenses = "";
    private string _pmExtraIncome = "";
    private string _pmStuff = "";
    private string _pmInhouse = "";
    private string _pmMeaning = "";
	private bool _canEdit;
	private string _message = "";
	private bool _isLocked;

	public BakeryAmPmViewModel(SqliteAppDb db)
	{
        _db = db;
        Entries = new ObservableCollection<DepartmentShiftEntry>();
        MatrixRows = new ObservableCollection<DailyMatrixRow>();

		SaveDayCommand = new SimpleCommand(SaveDay, () => CanEdit);
		RefreshDayCommand = new SimpleCommand(RefreshDay);
		UnlockCommand = new SimpleCommand(Unlock, () => CanEdit && IsLocked);
	}

    public long DepartmentId
    {
        get => _departmentId;
        set
        {
            if (_departmentId == value) return;
            _departmentId = value;
            RaisePropertyChanged();
            RefreshDay();
        }
    }

    public DateTimeOffset Date
    {
        get => _date;
        set { _date = value; RaisePropertyChanged(); }
    }

    public string AmSales { get => _amSales; set { _amSales = value; RaisePropertyChanged(); } }
    public string AmPayouts { get => _amPayouts; set { _amPayouts = value; RaisePropertyChanged(); } }
    public string AmOver { get => _amOver; set { _amOver = value; RaisePropertyChanged(); } }
    public string AmShort { get => _amShort; set { _amShort = value; RaisePropertyChanged(); } }
    public string AmCoffee { get => _amCoffee; set { _amCoffee = value; RaisePropertyChanged(); } }
    public string AmVisa { get => _amVisa; set { _amVisa = value; RaisePropertyChanged(); } }
    public string AmVisaEquity { get => _amVisaEquity; set { _amVisaEquity = value; RaisePropertyChanged(); } }
    public string AmVisaBpr { get => _amVisaBpr; set { _amVisaBpr = value; RaisePropertyChanged(); } }
    public string AmDelivery { get => _amDelivery; set { _amDelivery = value; RaisePropertyChanged(); } }
    public string AmDeposits { get => _amDeposits; set { _amDeposits = value; RaisePropertyChanged(); } }
    public string AmImBank { get => _amImBank; set { _amImBank = value; RaisePropertyChanged(); } }
    public string AmBprBank { get => _amBprBank; set { _amBprBank = value; RaisePropertyChanged(); } }
    public string AmEquity { get => _amEquity; set { _amEquity = value; RaisePropertyChanged(); } }
    public string AmAmafiInkoko { get => _amAmafiInkoko; set { _amAmafiInkoko = value; RaisePropertyChanged(); } }
    public string AmVubaVubaNetReceived { get => _amVubaVubaNetReceived; set { _amVubaVubaNetReceived = value; RaisePropertyChanged(); } }
    public string AmExpenses { get => _amExpenses; set { _amExpenses = value; RaisePropertyChanged(); } }
    public string AmExtraIncome { get => _amExtraIncome; set { _amExtraIncome = value; RaisePropertyChanged(); } }
    public string AmStuff { get => _amStuff; set { _amStuff = value; RaisePropertyChanged(); } }
    public string AmInhouse { get => _amInhouse; set { _amInhouse = value; RaisePropertyChanged(); } }
    public string AmMeaning { get => _amMeaning; set { _amMeaning = value; RaisePropertyChanged(); } }

    public string PmSales { get => _pmSales; set { _pmSales = value; RaisePropertyChanged(); } }
    public string PmPayouts { get => _pmPayouts; set { _pmPayouts = value; RaisePropertyChanged(); } }
    public string PmOver { get => _pmOver; set { _pmOver = value; RaisePropertyChanged(); } }
    public string PmShort { get => _pmShort; set { _pmShort = value; RaisePropertyChanged(); } }
    public string PmCoffee { get => _pmCoffee; set { _pmCoffee = value; RaisePropertyChanged(); } }
    public string PmVisa { get => _pmVisa; set { _pmVisa = value; RaisePropertyChanged(); } }
    public string PmVisaEquity { get => _pmVisaEquity; set { _pmVisaEquity = value; RaisePropertyChanged(); } }
    public string PmVisaBpr { get => _pmVisaBpr; set { _pmVisaBpr = value; RaisePropertyChanged(); } }
    public string PmDelivery { get => _pmDelivery; set { _pmDelivery = value; RaisePropertyChanged(); } }
    public string PmDeposits { get => _pmDeposits; set { _pmDeposits = value; RaisePropertyChanged(); } }
    public string PmImBank { get => _pmImBank; set { _pmImBank = value; RaisePropertyChanged(); } }
    public string PmBprBank { get => _pmBprBank; set { _pmBprBank = value; RaisePropertyChanged(); } }
    public string PmEquity { get => _pmEquity; set { _pmEquity = value; RaisePropertyChanged(); } }
    public string PmAmafiInkoko { get => _pmAmafiInkoko; set { _pmAmafiInkoko = value; RaisePropertyChanged(); } }
    public string PmVubaVubaNetReceived { get => _pmVubaVubaNetReceived; set { _pmVubaVubaNetReceived = value; RaisePropertyChanged(); } }
    public string PmExpenses { get => _pmExpenses; set { _pmExpenses = value; RaisePropertyChanged(); } }
    public string PmExtraIncome { get => _pmExtraIncome; set { _pmExtraIncome = value; RaisePropertyChanged(); } }
    public string PmStuff { get => _pmStuff; set { _pmStuff = value; RaisePropertyChanged(); } }
    public string PmInhouse { get => _pmInhouse; set { _pmInhouse = value; RaisePropertyChanged(); } }
    public string PmMeaning { get => _pmMeaning; set { _pmMeaning = value; RaisePropertyChanged(); } }

    public ObservableCollection<DepartmentShiftEntry> Entries { get; }
    public ObservableCollection<DailyMatrixRow> MatrixRows { get; }
    public SimpleCommand SaveDayCommand { get; }
    public SimpleCommand RefreshDayCommand { get; }
    public event Action<DateTimeOffset>? DaySaved;

    public bool CanEdit
    {
        get => _canEdit;
        set
        {
            _canEdit = value;
            RaisePropertyChanged();
            SaveDayCommand.RaiseCanExecuteChanged();
        }
    }

	public string Message
	{
		get => _message;
		private set { _message = value; RaisePropertyChanged(); }
	}

	public bool IsLocked
	{
		get => _isLocked;
		private set
		{
			_isLocked = value;
			RaisePropertyChanged();
			UnlockCommand.RaiseCanExecuteChanged();
		}
	}

	public SimpleCommand UnlockCommand { get; }

		private void SaveDay()
		{
			ConfirmDialogService.ConfirmSave(SaveDayCore);
		}

		private void SaveDayCore()
		{
			if (IsLocked)
			{
				Message = "Click Edit to unlock before saving changes.";
				return;
			}
			if (DepartmentId == 0)
			{
				Message = "Select a department first.";
				return;
			}

	        var savedAny = false;
	        savedAny |= SaveShiftIfHasInput(ShiftType.AM);
	        savedAny |= SaveShiftIfHasInput(ShiftType.PM);

	        if (!savedAny)
	        {
	            Message = "Nothing to save (AM and PM are empty).";
	            return;
	        }

			RefreshDay();
			DaySaved?.Invoke(Date);
			IsLocked = true;
			Message = "Saved.";
		}

	private void Unlock()
	{
		IsLocked = false;
		Message = "Editing enabled.";
	}

    private bool SaveShiftIfHasInput(ShiftType shiftType)
    {
        bool HasText(string s) => !string.IsNullOrWhiteSpace(s);

        if (shiftType == ShiftType.AM)
        {
            var hasAny =
                HasText(AmSales) || HasText(AmPayouts) || HasText(AmOver) || HasText(AmShort) ||
                HasText(AmDeposits) || HasText(AmCoffee) || HasText(AmVisa) || HasText(AmVisaEquity) || HasText(AmVisaBpr) ||
                HasText(AmImBank) || HasText(AmBprBank) || HasText(AmEquity) || HasText(AmAmafiInkoko) || HasText(AmVubaVubaNetReceived) || HasText(AmDelivery) ||
                HasText(AmExpenses) || HasText(AmExtraIncome) || HasText(AmStuff) || HasText(AmInhouse) || HasText(AmMeaning);
            if (!hasAny) return false;
            SaveShift(ShiftType.AM);
            return true;
        }

        var hasAnyPm =
            HasText(PmSales) || HasText(PmPayouts) || HasText(PmOver) || HasText(PmShort) ||
            HasText(PmDeposits) || HasText(PmCoffee) || HasText(PmVisa) || HasText(PmVisaEquity) || HasText(PmVisaBpr) ||
            HasText(PmImBank) || HasText(PmBprBank) || HasText(PmEquity) || HasText(PmAmafiInkoko) || HasText(PmVubaVubaNetReceived) || HasText(PmDelivery) ||
            HasText(PmExpenses) || HasText(PmExtraIncome) || HasText(PmStuff) || HasText(PmInhouse) || HasText(PmMeaning);
        if (!hasAnyPm) return false;
        SaveShift(ShiftType.PM);
        return true;
    }

    private void SaveShift(ShiftType shiftType)
    {
        var date = DateOnly.FromDateTime(Date.DateTime);
        var (salesRaw, payoutsRaw, overRaw, shortRaw, coffeeRaw, visaRaw, deliveryRaw, depositsRaw, imRaw, bprRaw, equityRaw, amafiRaw, vubaRaw, expensesRaw, extraRaw, stuffRaw, inhouseRaw, meaningRaw) =
            shiftType == ShiftType.AM
                ? (AmSales, AmPayouts, AmOver, AmShort, AmCoffee, AmVisa, AmDelivery, AmDeposits, AmImBank, AmBprBank, AmEquity, AmAmafiInkoko, AmVubaVubaNetReceived, AmExpenses, AmExtraIncome, AmStuff, AmInhouse, AmMeaning)
                : (PmSales, PmPayouts, PmOver, PmShort, PmCoffee, PmVisa, PmDelivery, PmDeposits, PmImBank, PmBprBank, PmEquity, PmAmafiInkoko, PmVubaVubaNetReceived, PmExpenses, PmExtraIncome, PmStuff, PmInhouse, PmMeaning);

        var sales = ParseMoney(salesRaw);
        var payouts = ParseMoney(payoutsRaw);
        var over = ParseMoney(overRaw);
        var @short = ParseMoney(shortRaw);
        var visa = ParseMoney(visaRaw);
        var visaEquity = ParseMoneyNullable(shiftType == ShiftType.AM ? AmVisaEquity : PmVisaEquity);
        var visaBpr = ParseMoneyNullable(shiftType == ShiftType.AM ? AmVisaBpr : PmVisaBpr);
        var meaning = string.IsNullOrWhiteSpace(meaningRaw) ? null : meaningRaw.Trim();

        var entry = new DepartmentShiftEntry
        {
            DepartmentId = DepartmentId,
            Date = date,
            ShiftIndex = shiftType == ShiftType.AM ? 0 : 1,
            Sales = sales,
            Payouts = payouts,
            Opening = 0m,
            Over = over,
            Short = @short,
            Coffee = ParseMoney(coffeeRaw),
            Visa = visa,
            VisaEquity = visaEquity,
            VisaBpr = visaBpr,
            Delivery = ParseMoney(deliveryRaw),
            Deposits = ParseMoney(depositsRaw),
            ImBank = ParseMoneyNullable(imRaw),
            Bpr = ParseMoneyNullable(bprRaw),
            Equity = ParseMoneyNullable(equityRaw),
            AmafiInkoko = ParseMoneyNullable(amafiRaw),
            VubaVubaNetReceived = ParseMoneyNullable(vubaRaw),
            Expenses = ParseMoney(expensesRaw),
            ExtraIncome = ParseMoney(extraRaw),
            Stuff = ParseMoney(stuffRaw),
            Inhouse = ParseMoney(inhouseRaw),
            Meaning = meaning,
        };

        _db.UpsertDepartmentShiftEntry(entry);
    }

    private void ClearInputs()
    {
        AmSales = AmPayouts = AmOver = AmShort = AmCoffee = AmVisa = AmVisaEquity = AmVisaBpr = AmDelivery = AmDeposits = AmImBank = AmBprBank = "";
        AmEquity = AmAmafiInkoko = AmVubaVubaNetReceived = "";
        AmExpenses = AmExtraIncome = AmStuff = AmInhouse = AmMeaning = "";

        PmSales = PmPayouts = PmOver = PmShort = PmCoffee = PmVisa = PmVisaEquity = PmVisaBpr = PmDelivery = PmDeposits = PmImBank = PmBprBank = "";
        PmEquity = PmAmafiInkoko = PmVubaVubaNetReceived = "";
        PmExpenses = PmExtraIncome = PmStuff = PmInhouse = PmMeaning = "";
    }

	private void RefreshDay()
	{
		if (DepartmentId == 0)
		{
			Entries.Clear();
			MatrixRows.Clear();
			IsLocked = false;
			return;
		}

        var date = DateOnly.FromDateTime(Date.DateTime);
        var shifts = _db.ListDepartmentShiftEntries(DepartmentId, date);

        Entries.Clear();
		foreach (var s in shifts) Entries.Add(s);
		IsLocked = Entries.Count > 0;

        var am = shifts.FirstOrDefault(x => x.ShiftIndex == 0);
        var pm = shifts.FirstOrDefault(x => x.ShiftIndex == 1);

        MatrixRows.Clear();
        Add("Sales", am?.Sales, pm?.Sales);
        Add("Payouts", am?.Payouts, pm?.Payouts);
        Add("Over", am?.Over, pm?.Over);
        Add("Short", am?.Short, pm?.Short);
        Add("Deposited (Cash)", am?.Deposits, pm?.Deposits);
        Add("Coffee", am?.Coffee, pm?.Coffee);
        Add("VISA (BK)", am?.Visa, pm?.Visa);
        Add("VISA (Equity)", am?.VisaEquity, pm?.VisaEquity);
        Add("VISA (BPR)", am?.VisaBpr, pm?.VisaBpr);
        Add("I&M Bank", am?.ImBank, pm?.ImBank);
        Add("BPR Bank", am?.Bpr, pm?.Bpr);
        Add("Delivery", am?.Delivery, pm?.Delivery);
        Add("Expenses", am?.Expenses, pm?.Expenses);
        Add("Extra Income", am?.ExtraIncome, pm?.ExtraIncome);
        Add("Stuff", am?.Stuff, pm?.Stuff);
        Add("Inhouse", am?.Inhouse, pm?.Inhouse);

        void Add(string item, decimal? amVal, decimal? pmVal)
        {
            MatrixRows.Add(new DailyMatrixRow
            {
                Item = item,
                AM = amVal ?? 0m,
                PM = pmVal ?? 0m,
            });
	}
    }

    private static decimal ParseMoney(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : 0m;
    }

    private static decimal? ParseMoneyNullable(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : null;
    }
}
