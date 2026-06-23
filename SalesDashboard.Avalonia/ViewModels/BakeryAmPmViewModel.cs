using System.Collections.ObjectModel;
using System.Linq;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BakeryAmPmViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private DateTimeOffset _date = DateTimeOffset.Now;
    private string _amSales = "";
    private string _amStartAmount = "";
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
    private string _pmOpeningAmount = "";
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
    private bool _editingUnlocked;
    private bool _isDirty;
	private bool _suppressDirty;
    private SqliteAppDb.BankRow? _selectedBankToAdd;
    private SqliteAppDb.PartnerRow? _selectedPartnerToAdd;
    private SqliteAppDb.InhouseContactRow? _selectedInhouseContact;
    private SqliteAppDb.InhouseContactRow? _selectedInhouseContactToAdd;

		public BakeryAmPmViewModel(SqliteAppDb db)
		{
        _db = db;
        Entries = new ObservableCollection<DepartmentShiftEntry>();
        MatrixRows = new ObservableCollection<DailyMatrixRow>();

        Banks = new ObservableCollection<SqliteAppDb.BankRow>();
        BankPayments = new ObservableCollection<BankPaymentRow>();
        AddSelectedBankCommand = new SimpleCommand(AddSelectedBankPayment, () => SelectedBankToAdd is not null && !IsLocked);
        BankPayments.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems)
                {
                    if (item is BankPaymentRow row)
                    {
                        row.PropertyChanged -= OnBankPaymentRowChanged;
                    }
                }
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems)
                {
                    if (item is BankPaymentRow row)
                    {
                        row.PropertyChanged += OnBankPaymentRowChanged;
                    }
                }
            }

            RaisePropertyChanged(nameof(BanksVisaTotal));
            RaisePropertyChanged(nameof(AvailableBanks));
            RaiseBalanceChanged();
        };

        Partners = new ObservableCollection<SqliteAppDb.PartnerRow>();
        PartnerPayments = new ObservableCollection<PartnerPaymentRow>();
        AddSelectedPartnerCommand = new SimpleCommand(AddSelectedPartnerPayment, () => SelectedPartnerToAdd is not null && !IsLocked);
        PartnerPayments.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems)
                {
                    if (item is PartnerPaymentRow row)
                    {
                        row.PropertyChanged -= OnPartnerPaymentRowChanged;
                    }
                }
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems)
                {
                    if (item is PartnerPaymentRow row)
                    {
                        row.PropertyChanged += OnPartnerPaymentRowChanged;
                    }
                }
            }

            RaisePropertyChanged(nameof(AvailablePartners));
            RaisePropertyChanged(nameof(PartnersGrossTotal));
            RaisePropertyChanged(nameof(PercentagesOutTotal));
            RaisePropertyChanged(nameof(PartnerPayoutTotal));
            RaisePropertyChanged(nameof(PartnersNetTotal));
            RaiseBalanceChanged();
        };

        InhouseContacts = new ObservableCollection<SqliteAppDb.InhouseContactRow>();
        InhousePayments = new ObservableCollection<InhousePaymentRow>();
        AddSelectedInhouseCommand = new SimpleCommand(AddSelectedInhousePayment, () => SelectedInhouseContactToAdd is not null && !IsLocked);
        InhousePayments.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems)
                {
                    if (item is InhousePaymentRow row)
                    {
                        row.PropertyChanged -= OnInhousePaymentRowChanged;
                    }
                }
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems)
                {
                    if (item is InhousePaymentRow row)
                    {
                        row.PropertyChanged += OnInhousePaymentRowChanged;
                    }
                }
            }

            RaisePropertyChanged(nameof(InhouseTotal));
            RaisePropertyChanged(nameof(AvailableInhouseContacts));
            RaiseBalanceChanged();
        };

				SaveDayCommand = new SimpleCommand(SaveDay, CanSaveDay);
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
            _editingUnlocked = false;
            RaisePropertyChanged();
            RefreshDay();
        }
    }

    public DateTimeOffset Date
    {
        get => _date;
        set
        {
            if (_date == value) return;
            _date = value;
            _editingUnlocked = false;
            RaisePropertyChanged();
            RefreshDay();
        }
    }

    public string AmSales { get => _amSales; set { _amSales = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(AmSalesComputedFormatted)); RaisePropertyChanged(nameof(TotalSalesComputedFormatted)); RaiseBalanceChanged(); } }
    public string AmStartAmount { get => _amStartAmount; set { _amStartAmount = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(AmSalesComputedFormatted)); RaisePropertyChanged(nameof(TotalSalesComputedFormatted)); RaiseBalanceChanged(); } }
    public string AmPayouts { get => _amPayouts; set { _amPayouts = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmOver { get => _amOver; set { _amOver = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmShort { get => _amShort; set { _amShort = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmCoffee { get => _amCoffee; set { _amCoffee = value; RaisePropertyChanged(); } }
    public string AmVisa { get => _amVisa; set { _amVisa = value; RaisePropertyChanged(); } }
    public string AmVisaEquity { get => _amVisaEquity; set { _amVisaEquity = value; RaisePropertyChanged(); } }
    public string AmVisaBpr { get => _amVisaBpr; set { _amVisaBpr = value; RaisePropertyChanged(); } }
    public string AmDelivery { get => _amDelivery; set { _amDelivery = value; RaisePropertyChanged(); } }
    public string AmDeposits { get => _amDeposits; set { _amDeposits = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmImBank { get => _amImBank; set { _amImBank = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmBprBank { get => _amBprBank; set { _amBprBank = value; RaisePropertyChanged(); } }
    public string AmEquity { get => _amEquity; set { _amEquity = value; RaisePropertyChanged(); } }
    public string AmAmafiInkoko { get => _amAmafiInkoko; set { _amAmafiInkoko = value; RaisePropertyChanged(); } }
    public string AmVubaVubaNetReceived { get => _amVubaVubaNetReceived; set { _amVubaVubaNetReceived = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmExpenses { get => _amExpenses; set { _amExpenses = value; RaisePropertyChanged(); MarkDirty(); } }
    public string AmExtraIncome { get => _amExtraIncome; set { _amExtraIncome = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string AmStuff { get => _amStuff; set { _amStuff = value; RaisePropertyChanged(); MarkDirty(); } }
    public string AmInhouse { get => _amInhouse; set { _amInhouse = value; RaisePropertyChanged(); MarkDirty(); } }
    public string AmMeaning { get => _amMeaning; set { _amMeaning = value; RaisePropertyChanged(); MarkDirty(); } }

    public string PmSales { get => _pmSales; set { _pmSales = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(PmSalesComputedFormatted)); RaisePropertyChanged(nameof(TotalSalesComputedFormatted)); RaiseBalanceChanged(); } }
    public string PmOpeningAmount { get => _pmOpeningAmount; set { _pmOpeningAmount = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(PmSalesComputedFormatted)); RaisePropertyChanged(nameof(TotalSalesComputedFormatted)); RaiseBalanceChanged(); } }
    public string PmPayouts { get => _pmPayouts; set { _pmPayouts = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmOver { get => _pmOver; set { _pmOver = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmShort { get => _pmShort; set { _pmShort = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmCoffee { get => _pmCoffee; set { _pmCoffee = value; RaisePropertyChanged(); } }
    public string PmVisa { get => _pmVisa; set { _pmVisa = value; RaisePropertyChanged(); } }
    public string PmVisaEquity { get => _pmVisaEquity; set { _pmVisaEquity = value; RaisePropertyChanged(); } }
    public string PmVisaBpr { get => _pmVisaBpr; set { _pmVisaBpr = value; RaisePropertyChanged(); } }
    public string PmDelivery { get => _pmDelivery; set { _pmDelivery = value; RaisePropertyChanged(); } }
    public string PmDeposits { get => _pmDeposits; set { _pmDeposits = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmImBank { get => _pmImBank; set { _pmImBank = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmBprBank { get => _pmBprBank; set { _pmBprBank = value; RaisePropertyChanged(); } }
    public string PmEquity { get => _pmEquity; set { _pmEquity = value; RaisePropertyChanged(); } }
    public string PmAmafiInkoko { get => _pmAmafiInkoko; set { _pmAmafiInkoko = value; RaisePropertyChanged(); } }
    public string PmVubaVubaNetReceived { get => _pmVubaVubaNetReceived; set { _pmVubaVubaNetReceived = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmExpenses { get => _pmExpenses; set { _pmExpenses = value; RaisePropertyChanged(); MarkDirty(); } }
    public string PmExtraIncome { get => _pmExtraIncome; set { _pmExtraIncome = value; RaisePropertyChanged(); RaiseBalanceChanged(); } }
    public string PmStuff { get => _pmStuff; set { _pmStuff = value; RaisePropertyChanged(); MarkDirty(); } }
    public string PmInhouse { get => _pmInhouse; set { _pmInhouse = value; RaisePropertyChanged(); MarkDirty(); } }
    public string PmMeaning { get => _pmMeaning; set { _pmMeaning = value; RaisePropertyChanged(); MarkDirty(); } }

    public ObservableCollection<DepartmentShiftEntry> Entries { get; }
    public ObservableCollection<DailyMatrixRow> MatrixRows { get; }
    public ObservableCollection<SqliteAppDb.BankRow> Banks { get; }
    public ObservableCollection<BankPaymentRow> BankPayments { get; }
    public SimpleCommand AddSelectedBankCommand { get; }

    public ObservableCollection<SqliteAppDb.PartnerRow> Partners { get; }
    public ObservableCollection<PartnerPaymentRow> PartnerPayments { get; }
    public SimpleCommand AddSelectedPartnerCommand { get; }

    public ObservableCollection<SqliteAppDb.InhouseContactRow> InhouseContacts { get; }
    public ObservableCollection<InhousePaymentRow> InhousePayments { get; }
    public SimpleCommand AddSelectedInhouseCommand { get; }

    public IEnumerable<SqliteAppDb.BankRow> AvailableBanks
        => Banks.Where(b => b.Active && BankPayments.All(p => p.BankId != b.Id));

    public IEnumerable<SqliteAppDb.PartnerRow> AvailablePartners
        => Partners.Where(p => p.Active && PartnerPayments.All(x => x.PartnerId != p.Id));

    public IEnumerable<SqliteAppDb.InhouseContactRow> AvailableInhouseContacts
        => InhouseContacts.Where(c => c.Active && InhousePayments.All(p => p.InhouseContactId != c.Id));

    public SqliteAppDb.InhouseContactRow? SelectedInhouseContact
    {
        get => _selectedInhouseContact;
        set { _selectedInhouseContact = value; RaisePropertyChanged(); }
    }

    public SqliteAppDb.InhouseContactRow? SelectedInhouseContactToAdd
    {
        get => _selectedInhouseContactToAdd;
        set
        {
            _selectedInhouseContactToAdd = value;
            RaisePropertyChanged();
            AddSelectedInhouseCommand.RaiseCanExecuteChanged();
        }
    }

    public SqliteAppDb.BankRow? SelectedBankToAdd
    {
        get => _selectedBankToAdd;
        set
        {
            _selectedBankToAdd = value;
            RaisePropertyChanged();
            AddSelectedBankCommand.RaiseCanExecuteChanged();
        }
    }

    public SqliteAppDb.PartnerRow? SelectedPartnerToAdd
    {
        get => _selectedPartnerToAdd;
        set
        {
            _selectedPartnerToAdd = value;
            RaisePropertyChanged();
            AddSelectedPartnerCommand.RaiseCanExecuteChanged();
        }
    }

    public decimal BanksVisaTotal => BankPayments.Sum(x => x.AmAmount + x.PmAmount);
    public decimal PartnersGrossTotal => PartnerPayments.Sum(x => x.AmAmount + x.PmAmount);
    public decimal PercentagesOutTotal => PartnerPayments.Sum(x => x.PercentagesOutAm + x.PercentagesOutPm);
    public decimal PartnerPayoutTotal => PartnerPayments.Sum(x => x.PartnerPayoutAm + x.PartnerPayoutPm);
    public decimal PartnersNetTotal => PartnerPayments.Sum(x => x.NetAm + x.NetPm);
    public decimal InhouseTotal => InhousePayments.Sum(x => x.AmAmount + x.PmAmount);

    private void OnBankPaymentRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(BankPaymentRow.Bank) or nameof(BankPaymentRow.AmAmount) or nameof(BankPaymentRow.PmAmount))
        {
            RaisePropertyChanged(nameof(BanksVisaTotal));
            RaisePropertyChanged(nameof(AvailableBanks));
            RaiseBalanceChanged();
        }
    }

    private void OnInhousePaymentRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(InhousePaymentRow.Contact) or nameof(InhousePaymentRow.AmAmount) or nameof(InhousePaymentRow.PmAmount))
        {
            RaisePropertyChanged(nameof(InhouseTotal));
            RaisePropertyChanged(nameof(AvailableInhouseContacts));
            RaiseBalanceChanged();
        }
    }

    private void OnPartnerPaymentRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PartnerPaymentRow.Partner) or nameof(PartnerPaymentRow.AmAmount) or nameof(PartnerPaymentRow.PmAmount))
        {
            RaisePropertyChanged(nameof(AvailablePartners));
            RaisePropertyChanged(nameof(PartnersGrossTotal));
            RaisePropertyChanged(nameof(PercentagesOutTotal));
            RaisePropertyChanged(nameof(PartnerPayoutTotal));
            RaisePropertyChanged(nameof(PartnersNetTotal));
            RaiseBalanceChanged();
        }
    }

    // Sales adjustments:
    // - AM uses Start Amount + Sales
    // - PM uses Sales - Opening
    public decimal AmSalesComputed => ParseMoney(AmStartAmount) + ParseMoney(AmSales);
    public decimal PmSalesComputed => ParseMoney(PmSales) - ParseMoney(PmOpeningAmount);
    public decimal TotalSalesComputed => AmSalesComputed + PmSalesComputed;
    public string AmSalesComputedFormatted => AmSalesComputed.ToString("0.##");
    public string PmSalesComputedFormatted => PmSalesComputed.ToString("0.##");
    public string TotalSalesComputedFormatted => TotalSalesComputed.ToString("0.##");

    public decimal MissingAmount
    {
        get
        {
            var sales = TotalSalesComputed;
            // Opening / start amount is a cash float, not revenue.
            // It should not create missing by itself.
            var extraIncome = ParseMoney(AmExtraIncome) + ParseMoney(PmExtraIncome);
            var over = ParseMoney(AmOver) + ParseMoney(PmOver);
            // Support both the new dynamic rows (bank/inhouse) and any legacy single-field bindings.
            // (Some screens still load legacy values from older DB rows.)
            var visaTotal = BanksVisaTotal + ParseMoney(AmVisa) + ParseMoney(PmVisa);
            var hasDynamicInhouseRows = InhousePayments.Any(p => p.InhouseContactId > 0 && (p.AmAmount != 0m || p.PmAmount != 0m));
            var legacyInhouse = ParseMoney(AmInhouse) + ParseMoney(PmInhouse);
            var inhouseTotal = hasDynamicInhouseRows ? InhouseTotal : legacyInhouse;
            // Partners net can come from either:
            // - dynamic PartnerPayments rows (new)
            // - legacy VubaVubaNetReceived per-shift fields (old)
            // Never count both at once (otherwise Missing will flip sign after a save/refresh).
            var hasDynamicPartnerRows = PartnerPayments.Any(p => p.PartnerId > 0 && (p.AmAmount != 0m || p.PmAmount != 0m));
            var legacyPartnersNet = hasDynamicPartnerRows ? 0m : (ParseMoney(AmVubaVubaNetReceived) + ParseMoney(PmVubaVubaNetReceived));
            var partnersNet = PartnersNetTotal + legacyPartnersNet;
            var percentagesOut = PercentagesOutTotal;
            var partnerPayout = PartnerPayoutTotal;
            var subtract =
                ParseMoney(AmPayouts) + ParseMoney(PmPayouts) +
                ParseMoney(AmShort) + ParseMoney(PmShort) +
                ParseMoney(AmDeposits) + ParseMoney(PmDeposits) +
                visaTotal +
                partnersNet +
                inhouseTotal +
                partnerPayout;
            return (sales + extraIncome + over) - subtract;
        }
    }

    public string MissingFormatted => MissingAmount.ToString("0.##");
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
	            SaveDayCommand.RaiseCanExecuteChanged();
	            AddSelectedBankCommand.RaiseCanExecuteChanged();
	            AddSelectedPartnerCommand.RaiseCanExecuteChanged();
	            AddSelectedInhouseCommand.RaiseCanExecuteChanged();
			}
		}

    public bool HasSavedData { get; private set; }

    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (_isDirty == value) return;
            _isDirty = value;
            RaisePropertyChanged();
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
            if (MissingAmount != 0m)
            {
                Message = "Cannot save: Missing must be 0.";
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
            _editingUnlocked = false;
			IsLocked = true;
			Message = "Saved.";
		}

    private void Unlock()
	{
		ConfirmDialogService.ConfirmUnlockManager(_db, () =>
		{
            _editingUnlocked = true;
			IsLocked = false;
			Message = "Editing enabled.";
		});
	}

	    private void AddSelectedBankPayment()
	    {
        var selected = SelectedBankToAdd;
        if (selected is null) return;

        AddBankRowIfMissing(selected);
        // Clear selection so the next add doesn't feel like it "replaces" the previous bank.
        SelectedBankToAdd = null;
	    }

	    private void AddSelectedInhousePayment()
	    {
	        var selected = SelectedInhouseContactToAdd;
	        if (selected is null) return;

	        AddInhouseRowIfMissing(selected);
	        SelectedInhouseContactToAdd = null;
	    }

    private void AddInhouseRowIfMissing(SqliteAppDb.InhouseContactRow selected)
    {
        if (InhousePayments.Any(x => x.InhouseContactId == selected.Id)) return;
        var row = new InhousePaymentRow { Contact = selected };
        row.PropertyChanged += (_, __) =>
        {
            RaisePropertyChanged(nameof(InhouseTotal));
            RaiseBalanceChanged();
        };
        InhousePayments.Add(row);
        RaisePropertyChanged(nameof(AvailableInhouseContacts));
    }

    private void AddSelectedPartnerPayment()
    {
        if (SelectedPartnerToAdd is null) return;
        if (IsLocked) return;
        AddPartnerRowIfMissing(SelectedPartnerToAdd);
        SelectedPartnerToAdd = null;
        RaisePropertyChanged(nameof(AvailablePartners));
    }

    private void AddPartnerRowIfMissing(SqliteAppDb.PartnerRow selected)
    {
        if (PartnerPayments.Any(x => x.PartnerId == selected.Id)) return;
        var row = new PartnerPaymentRow { Partner = selected };
        row.PropertyChanged += (_, __) => RaiseBalanceChanged();
        PartnerPayments.Add(row);
        RaisePropertyChanged(nameof(AvailablePartners));
    }

    private void AddBankRowIfMissing(SqliteAppDb.BankRow selected)
    {
        if (BankPayments.Any(x => x.BankId == selected.Id)) return;
        var row = new BankPaymentRow { Bank = selected };
        row.PropertyChanged += (_, __) =>
        {
            RaisePropertyChanged(nameof(BanksVisaTotal));
            RaiseBalanceChanged();
        };
        BankPayments.Add(row);
        RaisePropertyChanged(nameof(AvailableBanks));
    }

    public sealed class BankPaymentRow : NotifyBase
	    {
	        private SqliteAppDb.BankRow? _bank;
	        private decimal _amAmount;
	        private decimal _pmAmount;
	        private string _amAmountText = "";
	        private string _pmAmountText = "";

	        public SqliteAppDb.BankRow? Bank
	        {
	            get => _bank;
	            set { _bank = value; RaisePropertyChanged(); }
	        }

	        public long BankId => Bank?.Id ?? 0;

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

    private bool SaveShiftIfHasInput(ShiftType shiftType)
    {
        bool HasText(string s) => !string.IsNullOrWhiteSpace(s);

			        if (shiftType == ShiftType.AM)
			        {
			            var hasAny =
			                HasText(AmSales) || HasText(AmStartAmount) || HasText(AmPayouts) || HasText(AmOver) || HasText(AmShort) ||
			                HasText(AmDeposits) || HasText(AmCoffee) || HasText(AmVisa) || HasText(AmVisaEquity) || HasText(AmVisaBpr) ||
			                HasText(AmImBank) || HasText(AmBprBank) || HasText(AmEquity) || HasText(AmAmafiInkoko) || HasText(AmVubaVubaNetReceived) || HasText(AmDelivery) ||
			                HasText(AmExtraIncome) || HasText(AmStuff) || HasText(AmMeaning);
			            hasAny |= BankPayments.Any(p => p.BankId > 0 && p.AmAmount != 0m);
			            hasAny |= PartnerPayments.Any(p => p.PartnerId > 0 && p.AmAmount != 0m);
			            hasAny |= InhousePayments.Any(p => p.InhouseContactId > 0 && p.AmAmount != 0m);
			            if (!hasAny) return false;
			            SaveShift(ShiftType.AM);
			            return true;
			        }

			        var hasAnyPm =
			            HasText(PmSales) || HasText(PmOpeningAmount) || HasText(PmPayouts) || HasText(PmOver) || HasText(PmShort) ||
			            HasText(PmDeposits) || HasText(PmCoffee) || HasText(PmVisa) || HasText(PmVisaEquity) || HasText(PmVisaBpr) ||
			            HasText(PmImBank) || HasText(PmBprBank) || HasText(PmEquity) || HasText(PmAmafiInkoko) || HasText(PmVubaVubaNetReceived) || HasText(PmDelivery) ||
			            HasText(PmExtraIncome) || HasText(PmStuff) || HasText(PmMeaning);
			        hasAnyPm |= BankPayments.Any(p => p.BankId > 0 && p.PmAmount != 0m);
			        hasAnyPm |= PartnerPayments.Any(p => p.PartnerId > 0 && p.PmAmount != 0m);
			        hasAnyPm |= InhousePayments.Any(p => p.InhouseContactId > 0 && p.PmAmount != 0m);
			        if (!hasAnyPm) return false;
			        SaveShift(ShiftType.PM);
			        return true;
			    }

		    private void SaveShift(ShiftType shiftType)
		    {
		        var date = DateOnly.FromDateTime(Date.DateTime);
		        var dayAdjustments = _db.ListDepartmentShiftEntries(DepartmentId, date).FirstOrDefault();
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

	        var shiftIndex = shiftType == ShiftType.AM ? 0 : 1;
	        var bankPayments = BankPayments
	            .Where(p => p.BankId > 0)
	            .Select(p => (BankId: p.BankId, Amount: shiftType == ShiftType.AM ? p.AmAmount : p.PmAmount))
	            .ToList();
	        _db.ReplaceShiftBankPayments(DepartmentId, date, shiftIndex, bankPayments);
		        var visaFromBanks = bankPayments.Sum(x => x.Amount);

	        var partnerPayments = PartnerPayments
	            .Where(p => p.PartnerId > 0)
	            .Select(p => (PartnerId: p.PartnerId, Amount: shiftType == ShiftType.AM ? p.AmAmount : p.PmAmount))
	            .ToList();
	        _db.ReplaceShiftPartnerPayments(DepartmentId, date, shiftIndex, partnerPayments.Select(x => (x.PartnerId, x.Amount)));

	        var percentOut = PartnerPayments.Sum(p => shiftType == ShiftType.AM ? p.PercentagesOutAm : p.PercentagesOutPm);
	        var partnerPayout = PartnerPayments.Sum(p => shiftType == ShiftType.AM ? p.PartnerPayoutAm : p.PartnerPayoutPm);
	        var partnersNet = PartnerPayments.Sum(p => shiftType == ShiftType.AM ? p.NetAm : p.NetPm);

		        var inhousePayments = InhousePayments
		            .Where(p => p.InhouseContactId > 0)
		            .Select(p => (InhouseContactId: p.InhouseContactId, Amount: shiftType == ShiftType.AM ? p.AmAmount : p.PmAmount))
		            .ToList();
		        _db.ReplaceShiftInhousePayments(DepartmentId, date, shiftIndex, inhousePayments.Select(x => (x.InhouseContactId, x.Amount)));
		        var inhouseFromContacts = inhousePayments.Sum(x => x.Amount);

			        var entry = new DepartmentShiftEntry
			        {
		            DepartmentId = DepartmentId,
		            Date = date,
            ShiftIndex = shiftIndex,
            Sales = sales,
            Payouts = payouts,
            // AM: Start Amount, PM: Opening (both stored in the same DB field, per shift).
            Opening = shiftType == ShiftType.AM ? ParseMoney(AmStartAmount) : ParseMoney(PmOpeningAmount),
            Over = over,
            Short = @short,
            Coffee = 0m,
	            Visa = visa + visaFromBanks,
	            VisaEquity = visaEquity,
	            VisaBpr = visaBpr,
            Delivery = ParseMoney(deliveryRaw),
            Deposits = ParseMoney(depositsRaw),
            ImBank = ParseMoneyNullable(imRaw),
            Bpr = ParseMoneyNullable(bprRaw),
            Equity = ParseMoneyNullable(equityRaw),
            AmafiInkoko = ParseMoneyNullable(amafiRaw),
            VubaVubaNetReceived = partnersNet,
	            PercentagesOut = partnerPayout,
	            // Expenses are edited in the Daily tab (not in AM/PM entry).
	            Expenses = dayAdjustments?.Expenses ?? 0m,
		            ExtraIncome = ParseMoney(extraRaw),
		            Stuff = ParseMoney(stuffRaw),
		            Inhouse = inhouseFromContacts,
		            Meaning = meaning,
		        };

        _db.UpsertDepartmentShiftEntry(entry);
    }

    public sealed class PartnerPaymentRow : NotifyBase
    {
        private SqliteAppDb.PartnerRow? _partner;
        private decimal _amAmount;
        private decimal _pmAmount;
        private string _amAmountText = "";
        private string _pmAmountText = "";

        public SqliteAppDb.PartnerRow? Partner
        {
            get => _partner;
            set { _partner = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(DiscountPercent)); RaisePropertyChanged(nameof(PercentagesOutAm)); RaisePropertyChanged(nameof(PercentagesOutPm)); RaisePropertyChanged(nameof(NetAm)); RaisePropertyChanged(nameof(NetPm)); }
        }

        public long PartnerId => Partner?.Id ?? 0;

        public decimal DiscountPercent => Partner?.DiscountPercent ?? 0m;

        public decimal AmAmount
        {
            get => _amAmount;
            set { _amAmount = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(PercentagesOutAm)); RaisePropertyChanged(nameof(NetAm)); }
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
            set { _pmAmount = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(PercentagesOutPm)); RaisePropertyChanged(nameof(NetPm)); }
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

        public decimal PercentagesOutAm => AmAmount * (DiscountPercent / 100m);
        public decimal PercentagesOutPm => PmAmount * (DiscountPercent / 100m);
        public decimal PartnerPayoutAm => PercentagesOutAm; // Partner's share goes to payout
        public decimal PartnerPayoutPm => PercentagesOutPm; // Partner's share goes to payout
        public decimal BusinessShareAm => 0m; // Business keeps nothing from partner payments
        public decimal BusinessSharePm => 0m; // Business keeps nothing from partner payments
        public decimal NetAm => AmAmount - PercentagesOutAm;
        public decimal NetPm => PmAmount - PercentagesOutPm;
    }

    private void ClearInputs()
    {
        AmSales = AmPayouts = AmOver = AmShort = AmVisa = AmVisaEquity = AmVisaBpr = AmDelivery = AmDeposits = AmImBank = AmBprBank = "";
        AmEquity = AmAmafiInkoko = AmVubaVubaNetReceived = "";
        AmExpenses = AmExtraIncome = AmStuff = AmInhouse = AmMeaning = "";

        PmSales = PmPayouts = PmOver = PmShort = PmVisa = PmVisaEquity = PmVisaBpr = PmDelivery = PmDeposits = PmImBank = PmBprBank = "";
        PmEquity = PmAmafiInkoko = PmVubaVubaNetReceived = "";
        PmExpenses = PmExtraIncome = PmStuff = PmInhouse = PmMeaning = "";
    }

	    private void RefreshDay()
	    {
	        _suppressDirty = true;
		if (DepartmentId == 0)
		{
			Entries.Clear();
			MatrixRows.Clear();
			IsLocked = false;
            RaiseBalanceChanged();
	            _suppressDirty = false;
	            IsDirty = false;
			return;
		}

        var date = DateOnly.FromDateTime(Date.DateTime);

        Banks.Clear();
        foreach (var b in _db.ListBanks(DepartmentId).Where(x => x.Active))
        {
            Banks.Add(b);
        }
        RaisePropertyChanged(nameof(AvailableBanks));

        Partners.Clear();
        foreach (var p in _db.ListPartners(DepartmentId).Where(x => x.Active))
        {
            Partners.Add(p);
        }
        RaisePropertyChanged(nameof(AvailablePartners));

	        InhouseContacts.Clear();
	        foreach (var c in _db.ListInhouseContacts(DepartmentId).Where(x => x.Active))
	        {
	            InhouseContacts.Add(c);
	        }
	        RaisePropertyChanged(nameof(AvailableInhouseContacts));

	        BankPayments.Clear();
        var amPayments = _db.ListShiftBankPayments(DepartmentId, date, 0).ToList();
        var pmPayments = _db.ListShiftBankPayments(DepartmentId, date, 1).ToList();
        var allBankIds = amPayments.Select(x => x.BankId).Concat(pmPayments.Select(x => x.BankId)).Distinct().Where(x => x > 0).ToList();
        foreach (var bankId in allBankIds)
        {
            var bank = Banks.FirstOrDefault(b => b.Id == bankId);
            if (bank is null) continue;
            var amAmount = amPayments.FirstOrDefault(x => x.BankId == bankId)?.Amount ?? 0m;
            var pmAmount = pmPayments.FirstOrDefault(x => x.BankId == bankId)?.Amount ?? 0m;
            var row = new BankPaymentRow
            {
                Bank = bank,
                AmAmount = amAmount,
                PmAmount = pmAmount,
                AmAmountText = amAmount == 0m ? "" : amAmount.ToString("0.##"),
                PmAmountText = pmAmount == 0m ? "" : pmAmount.ToString("0.##"),
            };
            row.PropertyChanged += (_, __) =>
            {
                RaisePropertyChanged(nameof(BanksVisaTotal));
                RaiseBalanceChanged();
            };
            BankPayments.Add(row);
        }
	        RaisePropertyChanged(nameof(AvailableBanks));

	        PartnerPayments.Clear();
        var amPartners = _db.ListShiftPartnerPayments(DepartmentId, date, 0).ToList();
        var pmPartners = _db.ListShiftPartnerPayments(DepartmentId, date, 1).ToList();
        var allPartnerIds = amPartners.Select(x => x.PartnerId).Concat(pmPartners.Select(x => x.PartnerId)).Distinct().Where(x => x > 0).ToList();
        foreach (var partnerId in allPartnerIds)
        {
            var partner = Partners.FirstOrDefault(p => p.Id == partnerId);
            if (partner is null) continue;
            var amAmount = amPartners.FirstOrDefault(x => x.PartnerId == partnerId)?.Amount ?? 0m;
            var pmAmount = pmPartners.FirstOrDefault(x => x.PartnerId == partnerId)?.Amount ?? 0m;
            var row = new PartnerPaymentRow
            {
                Partner = partner,
                AmAmount = amAmount,
                PmAmount = pmAmount,
                AmAmountText = amAmount == 0m ? "" : amAmount.ToString("0.##"),
                PmAmountText = pmAmount == 0m ? "" : pmAmount.ToString("0.##"),
            };
            row.PropertyChanged += (_, __) => RaiseBalanceChanged();
            PartnerPayments.Add(row);
        }
	        RaisePropertyChanged(nameof(AvailablePartners));

	        InhousePayments.Clear();
	        var amInhouse = _db.ListShiftInhousePayments(DepartmentId, date, 0).ToList();
	        var pmInhouse = _db.ListShiftInhousePayments(DepartmentId, date, 1).ToList();
	        var allContactIds = amInhouse.Select(x => x.InhouseContactId).Concat(pmInhouse.Select(x => x.InhouseContactId)).Distinct().Where(x => x > 0).ToList();
	        foreach (var contactId in allContactIds)
	        {
	            var contact = InhouseContacts.FirstOrDefault(c => c.Id == contactId);
	            if (contact is null) continue;
	            var amAmount = amInhouse.FirstOrDefault(x => x.InhouseContactId == contactId)?.Amount ?? 0m;
	            var pmAmount = pmInhouse.FirstOrDefault(x => x.InhouseContactId == contactId)?.Amount ?? 0m;
	            var row = new InhousePaymentRow
	            {
	                Contact = contact,
	                AmAmount = amAmount,
	                PmAmount = pmAmount,
	                AmAmountText = amAmount == 0m ? "" : amAmount.ToString("0.##"),
	                PmAmountText = pmAmount == 0m ? "" : pmAmount.ToString("0.##"),
	            };
	            row.PropertyChanged += (_, __) =>
	            {
	                RaisePropertyChanged(nameof(InhouseTotal));
	                RaiseBalanceChanged();
	            };
	            InhousePayments.Add(row);
	        }
	        RaisePropertyChanged(nameof(AvailableInhouseContacts));

	        var shifts = _db.ListDepartmentShiftEntries(DepartmentId, date);

        Entries.Clear();
		foreach (var s in shifts) Entries.Add(s);
        // Treat the day as "saved" only if there is at least one DB row with real (non-zero) values,
        // or at least one persisted bank payment row for the day.
	        // IMPORTANT: locking for Data Entry is based only on Data Entry fields.
	        // Daily tab adjustments (expenses/extra/stuff/inhouse/meaning/...) must NOT lock Data Entry.
	        HasSavedData =
	            Entries.Any(x => !IsEmptyForDataEntry(x)) ||
	            _db.ListShiftBankPayments(DepartmentId, date, 0).Any(x => x.BankId > 0 && x.Amount != 0m) ||
	            _db.ListShiftBankPayments(DepartmentId, date, 1).Any(x => x.BankId > 0 && x.Amount != 0m) ||
	            _db.ListShiftPartnerPayments(DepartmentId, date, 0).Any(x => x.PartnerId > 0 && x.Amount != 0m) ||
	            _db.ListShiftPartnerPayments(DepartmentId, date, 1).Any(x => x.PartnerId > 0 && x.Amount != 0m) ||
	            _db.ListShiftInhousePayments(DepartmentId, date, 0).Any(x => x.InhouseContactId > 0 && x.Amount != 0m) ||
	            _db.ListShiftInhousePayments(DepartmentId, date, 1).Any(x => x.InhouseContactId > 0 && x.Amount != 0m);
        RaisePropertyChanged(nameof(HasSavedData));
        // If there is no real saved data for the day, always start unlocked.
        // (Some code paths may create placeholder/zero rows; treat them as empty.)
        IsLocked = HasSavedData && !_editingUnlocked;
        if (!HasSavedData)
        {
            _editingUnlocked = false;
            IsLocked = false;
        }
        RaiseBalanceChanged();

        var am = shifts.FirstOrDefault(x => x.ShiftIndex == 0);
        var pm = shifts.FirstOrDefault(x => x.ShiftIndex == 1);

        // Load inputs from DB for the currently selected department/date.
        // If nothing exists for the day, clear the inputs so we don't "carry over" values from another department.
        AmStartAmount = FormatMoneyOrEmpty(am?.Opening);
        AmSales = FormatMoneyOrEmpty(am?.Sales);
        AmPayouts = FormatMoneyOrEmpty(am?.Payouts);
        AmOver = FormatMoneyOrEmpty(am?.Over);
        AmShort = FormatMoneyOrEmpty(am?.Short);
        AmDeposits = FormatMoneyOrEmpty(am?.Deposits);
        AmImBank = FormatMoneyOrEmpty(am?.ImBank);
        // Prefer dynamic PartnerPayments when available; legacy field is only for older saved days.
        // If we have no saved partner payments for the shift, keep showing the legacy value.
        AmVubaVubaNetReceived = amPartners.Any(x => x.PartnerId > 0 && x.Amount != 0m)
            ? ""
            : FormatMoneyOrEmpty(am?.VubaVubaNetReceived);
        AmExpenses = FormatMoneyOrEmpty(am?.Expenses);
	        AmExtraIncome = FormatMoneyOrEmpty(am?.ExtraIncome);
	        AmStuff = FormatMoneyOrEmpty(am?.Stuff);
	        AmInhouse = "";
	        AmMeaning = am?.Meaning ?? "";

        PmOpeningAmount = FormatMoneyOrEmpty(pm?.Opening);
        PmSales = FormatMoneyOrEmpty(pm?.Sales);
        PmPayouts = FormatMoneyOrEmpty(pm?.Payouts);
        PmOver = FormatMoneyOrEmpty(pm?.Over);
        PmShort = FormatMoneyOrEmpty(pm?.Short);
        PmDeposits = FormatMoneyOrEmpty(pm?.Deposits);
        PmImBank = FormatMoneyOrEmpty(pm?.ImBank);
        // Prefer dynamic PartnerPayments when available; legacy field is only for older saved days.
        // If we have no saved partner payments for the shift, keep showing the legacy value.
        PmVubaVubaNetReceived = pmPartners.Any(x => x.PartnerId > 0 && x.Amount != 0m)
            ? ""
            : FormatMoneyOrEmpty(pm?.VubaVubaNetReceived);
        PmExpenses = FormatMoneyOrEmpty(pm?.Expenses);
	        PmExtraIncome = FormatMoneyOrEmpty(pm?.ExtraIncome);
	        PmStuff = FormatMoneyOrEmpty(pm?.Stuff);
	        PmInhouse = "";
	        PmMeaning = pm?.Meaning ?? "";

        // Legacy fields not currently shown in UI.
        AmCoffee = PmCoffee = "";
        AmVisa = PmVisa = "";
        AmVisaEquity = PmVisaEquity = "";
        AmVisaBpr = PmVisaBpr = "";
        AmDelivery = PmDelivery = "";
        AmBprBank = PmBprBank = "";
        AmEquity = PmEquity = "";
        AmAmafiInkoko = PmAmafiInkoko = "";

        MatrixRows.Clear();
        var amSalesComputed = (am?.Opening ?? 0m) + (am?.Sales ?? 0m);
        var pmSalesComputed = (pm?.Sales ?? 0m) - (pm?.Opening ?? 0m);
        Add("Sales", amSalesComputed, pmSalesComputed);
        Add("Payouts", am?.Payouts, pm?.Payouts);
        Add("Over", am?.Over, pm?.Over);
        Add("Short", am?.Short, pm?.Short);
        Add("Deposited (Cash)", am?.Deposits, pm?.Deposits);
        // Coffee removed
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

	        _suppressDirty = false;
	        IsDirty = false;
    }

    private static string FormatMoneyOrEmpty(decimal? value)
        => value is null || value.Value == 0m ? "" : value.Value.ToString("0.##");

    private static bool IsEmptyForDataEntry(DepartmentShiftEntry entry)
    {
        if (entry.Sales != 0m) return false;
        if (entry.Payouts != 0m) return false;
        if (entry.Opening != 0m) return false;
        if (entry.Over != 0m) return false;
        if (entry.Short != 0m) return false;
        if (entry.Deposits != 0m) return false;
        if (entry.Delivery != 0m) return false;
        if (entry.Coffee != 0m) return false;
        if (entry.Visa != 0m) return false;
        if ((entry.VisaEquity ?? 0m) != 0m) return false;
        if ((entry.VisaBpr ?? 0m) != 0m) return false;
        if ((entry.ImBank ?? 0m) != 0m) return false;
        if ((entry.Bpr ?? 0m) != 0m) return false;
        if ((entry.Equity ?? 0m) != 0m) return false;
        if ((entry.AmafiInkoko ?? 0m) != 0m) return false;
        if ((entry.VubaVubaNetReceived ?? 0m) != 0m) return false;
        if (entry.PercentagesOut != 0m) return false;
        // Ignore Daily-tab-only adjustments fields here.
        return true;
    }

    private bool CanSaveDay() => CanEdit && !IsLocked && MissingAmount == 0m;

    private void RaiseBalanceChanged()
    {
        RaisePropertyChanged(nameof(MissingAmount));
        RaisePropertyChanged(nameof(MissingFormatted));
        SaveDayCommand.RaiseCanExecuteChanged();
        AddSelectedBankCommand.RaiseCanExecuteChanged();
        AddSelectedPartnerCommand.RaiseCanExecuteChanged();
        AddSelectedInhouseCommand.RaiseCanExecuteChanged();
        MarkDirty();
    }

    private void MarkDirty()
    {
        if (_suppressDirty) return;
        IsDirty = true;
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
