using System;
using System.Collections.Generic;
using System.Linq;
using HavRate.Core.Engine;
using HavRate.Core.Enums;
using HavRate.Core.Models;

namespace HavRate.Core.Store
{
    public sealed class HavocStore
    {
        public const int DefaultHistoryLimit = 50;
        public const string DefaultABigAmmoUnitPrice = "0.5";
        public const string DefaultTier6ArmorUnitPrice = "2";
        public static readonly int[] HistoryLimitOptions = new[] { 20, 50, 100 };

        private static readonly DateTime UnixEpochUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static class Keys
        {
            public const string AutoDetectUnit = "auto_detect_coin_unit";
            public const string ShowSpecialGoldSkin = "show_special_gold_skin";
            public const string ShowGoldSkin = "show_gold_skin";
            public const string HistoryJson = "calc_history_json";
            public const string StartPage = "default_start_page";
            public const string DefaultRate = "default_rate";
            public const string DefaultCoinUnit = "default_coin_unit";
            public const string AmountPrecision = "amount_precision";
            public const string AmountRounding = "amount_rounding";
            public const string RemarkSeparator = "remark_separator";
            public const string ThemeMode = "theme_mode";
            public const string DefaultShowSkinsLayer = "default_show_skins_layer";
            public const string DefaultShowSafeBoxLayer = "default_show_safebox_layer";
            public const string DefaultShowBaseLayer = "default_show_base_layer";
            public const string DefaultShowSpecialItemsLayer = "default_show_special_items_layer";
            public const string DefaultABigAmmoPrice = "default_a_big_ammo_price";
            public const string DefaultTier6ArmorPrice = "default_tier6_armor_price";
            public const string DefaultRedAmmoPrice = "default_red_ammo_price";
            public const string IncludeSpecialItemPriceInRemark = "include_special_item_price_in_remark";
            public const string AutoSaveHistory = "auto_save_history";
            public const string HistoryLimit = "history_limit";
        }

        private readonly ISettingsStorage _storage;

        public event EventHandler StateChanged;
        public event EventHandler ThemeChanged;

        private AppDestination _currentDestination;
        public AppDestination CurrentDestination
        {
            get { return _currentDestination; }
            set
            {
                if (_currentDestination != value)
                {
                    _currentDestination = value;
                    NotifyStateChanged();
                }
            }
        }

        public ThemeMode ThemeMode { get; private set; }
        public StartPageOption StartPage { get; private set; }
        public string DefaultRateText { get; private set; }
        public CoinUnit DefaultCoinUnit { get; private set; }
        public AmountPrecision AmountPrecision { get; private set; }
        public AmountRounding AmountRounding { get; private set; }
        public RemarkSeparator RemarkSeparator { get; private set; }
        public bool DefaultShowSkinsLayer { get; private set; }
        public bool DefaultShowSafeBoxLayer { get; private set; }
        public bool DefaultShowBaseLayer { get; private set; }
        public bool DefaultShowSpecialItemsLayer { get; private set; }
        public string DefaultABigAmmoPriceText { get; private set; }
        public string DefaultTier6ArmorPriceText { get; private set; }
        public string DefaultRedAmmoPriceText { get; private set; }
        public bool IncludeSpecialItemPriceInRemark { get; private set; }
        public bool AutoSaveHistory { get; private set; }
        public int HistoryLimit { get; private set; }

        public bool AutoDetectCoinUnit { get; private set; }
        public bool ShowSpecialGoldSkin { get; private set; }
        public bool ShowGoldSkin { get; private set; }

        private List<HistoryEntry> _historyEntries;
        public IList<HistoryEntry> HistoryEntries { get { return _historyEntries; } }

        public string PureCoinText { get; private set; }
        public CoinUnit PureCoinUnit { get; private set; }
        private bool _isPureUnitManuallySelected = true;
        public int PureUnitFlashTrigger { get; private set; }
        public string PureRateText { get; private set; }

        public string CoinText { get; private set; }
        public CoinUnit CoinUnit { get; private set; }
        private bool _isUnitManuallySelected = true;
        public int UnitFlashTrigger { get; private set; }
        public string RateText { get; private set; }

        private bool _hasRedSkin;
        public bool HasRedSkin { get { return _hasRedSkin; } set { if (_hasRedSkin != value) { _hasRedSkin = value; NotifyStateChanged(); } } }
        private List<string> _selectedRedSkins = new List<string>();
        public IList<string> SelectedRedSkins { get { return _selectedRedSkins; } }

        private bool _hasSpecialGoldSkin;
        public bool HasSpecialGoldSkin { get { return _hasSpecialGoldSkin; } set { if (_hasSpecialGoldSkin != value) { _hasSpecialGoldSkin = value; NotifyStateChanged(); } } }
        private List<string> _selectedSpecialGoldSkins = new List<string>();
        public IList<string> SelectedSpecialGoldSkins { get { return _selectedSpecialGoldSkins; } }

        private bool _hasGoldSkin;
        public bool HasGoldSkin { get { return _hasGoldSkin; } set { if (_hasGoldSkin != value) { _hasGoldSkin = value; NotifyStateChanged(); } } }
        private List<string> _selectedGoldSkins = new List<string>();
        public IList<string> SelectedGoldSkins { get { return _selectedGoldSkins; } }

        private bool _hasKnifeSkin;
        public bool HasKnifeSkin { get { return _hasKnifeSkin; } set { if (_hasKnifeSkin != value) { _hasKnifeSkin = value; NotifyStateChanged(); } } }
        private List<string> _selectedKnifeSkins = new List<string>();
        public IList<string> SelectedKnifeSkins { get { return _selectedKnifeSkins; } }

        private int _safeSlots = 6;
        public int SafeSlots { get { return _safeSlots; } set { if (_safeSlots != value) { _safeSlots = value; NotifyStateChanged(); } } }

        private bool _hasNineSlotTrialCard;
        public bool HasNineSlotTrialCard { get { return _hasNineSlotTrialCard; } set { if (_hasNineSlotTrialCard != value) { _hasNineSlotTrialCard = value; NotifyStateChanged(); } } }
        public string NineSlotTrialCardCountText { get; private set; }

        private int _staminaLevel = 5;
        public int StaminaLevel { get { return _staminaLevel; } set { if (_staminaLevel != value) { _staminaLevel = value; NotifyStateChanged(); } } }

        private int _weightLevel = 5;
        public int WeightLevel { get { return _weightLevel; } set { if (_weightLevel != value) { _weightLevel = value; NotifyStateChanged(); } } }

        private int? _divingCenterLevel;
        public int? DivingCenterLevel { get { return _divingCenterLevel; } set { if (_divingCenterLevel != value) { _divingCenterLevel = value; NotifyStateChanged(); } } }

        private int? _decontaminationLevel;
        public int? DecontaminationLevel { get { return _decontaminationLevel; } set { if (_decontaminationLevel != value) { _decontaminationLevel = value; NotifyStateChanged(); } } }

        private bool _hasABigAmmo;
        public bool HasABigAmmo { get { return _hasABigAmmo; } set { if (_hasABigAmmo != value) { _hasABigAmmo = value; NotifyStateChanged(); } } }
        public string ABigAmmoCountText { get; private set; }
        public string ABigAmmoUnitPriceText { get; private set; }

        private bool _hasTier6Armor;
        public bool HasTier6Armor { get { return _hasTier6Armor; } set { if (_hasTier6Armor != value) { _hasTier6Armor = value; NotifyStateChanged(); } } }
        public string Tier6ArmorCountText { get; private set; }
        public string Tier6ArmorUnitPriceText { get; private set; }

        private bool _hasRedAmmo;
        public bool HasRedAmmo { get { return _hasRedAmmo; } set { if (_hasRedAmmo != value) { _hasRedAmmo = value; NotifyStateChanged(); } } }
        public string RedAmmoCountText { get; private set; }
        public string RedAmmoUnitPriceText { get; private set; }

        private bool _showSkinsLayer;
        public bool ShowSkinsLayer { get { return _showSkinsLayer; } set { if (_showSkinsLayer != value) { _showSkinsLayer = value; NotifyStateChanged(); } } }

        private bool _showSafeBoxLayer;
        public bool ShowSafeBoxLayer { get { return _showSafeBoxLayer; } set { if (_showSafeBoxLayer != value) { _showSafeBoxLayer = value; NotifyStateChanged(); } } }

        private bool _showBaseLayer;
        public bool ShowBaseLayer { get { return _showBaseLayer; } set { if (_showBaseLayer != value) { _showBaseLayer = value; NotifyStateChanged(); } } }

        private bool _showSpecialItemsLayer;
        public bool ShowSpecialItemsLayer { get { return _showSpecialItemsLayer; } set { if (_showSpecialItemsLayer != value) { _showSpecialItemsLayer = value; NotifyStateChanged(); } } }

        public HavocStore(ISettingsStorage storage = null)
        {
            _storage = storage ?? new InMemorySettingsStorage();

            PureCoinText = string.Empty;
            CoinText = string.Empty;
            NineSlotTrialCardCountText = string.Empty;
            ABigAmmoCountText = string.Empty;
            Tier6ArmorCountText = string.Empty;
            RedAmmoCountText = string.Empty;

            ThemeMode = EnumExtensions.ParseThemeMode(_storage.GetString(Keys.ThemeMode), ThemeMode.System);
            StartPage = EnumExtensions.ParseStartPageOption(_storage.GetString(Keys.StartPage), StartPageOption.Pure);
            DefaultRateText = _storage.GetString(Keys.DefaultRate) ?? string.Empty;
            DefaultCoinUnit = EnumExtensions.ParseCoinUnit(_storage.GetString(Keys.DefaultCoinUnit), CoinUnit.M);
            AmountPrecision = EnumExtensions.ParseAmountPrecision(_storage.GetString(Keys.AmountPrecision), AmountPrecision.TwoDecimals);
            AmountRounding = EnumExtensions.ParseAmountRounding(_storage.GetString(Keys.AmountRounding), AmountRounding.HalfUp);
            RemarkSeparator = EnumExtensions.ParseRemarkSeparator(_storage.GetString(Keys.RemarkSeparator), RemarkSeparator.Pipe);
            DefaultShowSkinsLayer = _storage.GetBool(Keys.DefaultShowSkinsLayer) ?? true;
            DefaultShowSafeBoxLayer = _storage.GetBool(Keys.DefaultShowSafeBoxLayer) ?? true;
            DefaultShowBaseLayer = _storage.GetBool(Keys.DefaultShowBaseLayer) ?? true;
            DefaultShowSpecialItemsLayer = _storage.GetBool(Keys.DefaultShowSpecialItemsLayer) ?? true;
            DefaultABigAmmoPriceText = _storage.GetString(Keys.DefaultABigAmmoPrice) ?? DefaultABigAmmoUnitPrice;
            DefaultTier6ArmorPriceText = _storage.GetString(Keys.DefaultTier6ArmorPrice) ?? DefaultTier6ArmorUnitPrice;
            DefaultRedAmmoPriceText = _storage.GetString(Keys.DefaultRedAmmoPrice) ?? string.Empty;
            IncludeSpecialItemPriceInRemark = _storage.GetBool(Keys.IncludeSpecialItemPriceInRemark) ?? true;
            AutoSaveHistory = _storage.GetBool(Keys.AutoSaveHistory) ?? true;

            int? savedLimit = _storage.GetInt(Keys.HistoryLimit);
            HistoryLimit = (savedLimit.HasValue && HistoryLimitOptions.Contains(savedLimit.Value))
                ? savedLimit.Value
                : DefaultHistoryLimit;

            AutoDetectCoinUnit = _storage.GetBool(Keys.AutoDetectUnit) ?? false;
            ShowSpecialGoldSkin = _storage.GetBool(Keys.ShowSpecialGoldSkin) ?? false;
            ShowGoldSkin = _storage.GetBool(Keys.ShowGoldSkin) ?? false;

            _historyEntries = SimpleJson
                .DeserializeHistoryEntries(_storage.GetString(Keys.HistoryJson))
                .Take(HistoryLimit)
                .ToList();

            _currentDestination = StartPage.ToDestination();

            PureCoinUnit = DefaultCoinUnit;
            PureRateText = DefaultRateText;
            CoinUnit = DefaultCoinUnit;
            RateText = DefaultRateText;

            ABigAmmoUnitPriceText = DefaultABigAmmoPriceText;
            Tier6ArmorUnitPriceText = DefaultTier6ArmorPriceText;
            RedAmmoUnitPriceText = DefaultRedAmmoPriceText;

            _showSkinsLayer = DefaultShowSkinsLayer;
            _showSafeBoxLayer = DefaultShowSafeBoxLayer;
            _showBaseLayer = DefaultShowBaseLayer;
            _showSpecialItemsLayer = DefaultShowSpecialItemsLayer;
        }

        public string AttributesSummary
        {
            get
            {
                return HavocCalculator.FormatAttributesSummary(
                    _hasRedSkin, _selectedRedSkins,
                    ShowSpecialGoldSkin, _hasSpecialGoldSkin, _selectedSpecialGoldSkins,
                    ShowGoldSkin, _hasGoldSkin, _selectedGoldSkins,
                    _hasKnifeSkin, _selectedKnifeSkins,
                    _safeSlots, _hasNineSlotTrialCard, NineSlotTrialCardCountText,
                    _staminaLevel, _weightLevel, _divingCenterLevel, _decontaminationLevel,
                    _hasABigAmmo, ABigAmmoCountText, ABigAmmoUnitPriceText,
                    _hasTier6Armor, Tier6ArmorCountText, Tier6ArmorUnitPriceText,
                    _hasRedAmmo, RedAmmoCountText, RedAmmoUnitPriceText,
                    IncludeSpecialItemPriceInRemark);
            }
        }

        public ExactDecimal SpecialItemsRmb
        {
            get
            {
                return HavocCalculator.CalcSpecialItemSubtotal(_hasABigAmmo, ABigAmmoCountText, ABigAmmoUnitPriceText)
                    + HavocCalculator.CalcSpecialItemSubtotal(_hasTier6Armor, Tier6ArmorCountText, Tier6ArmorUnitPriceText)
                    + HavocCalculator.CalcSpecialItemSubtotal(_hasRedAmmo, RedAmmoCountText, RedAmmoUnitPriceText);
            }
        }

        public CalcState PureCalcState
        {
            get
            {
                return HavocCalculator.CalculateResult(
                    PureCoinText, PureCoinUnit, PureRateText,
                    null, ExactDecimal.Zero,
                    AmountPrecision, AmountRounding, RemarkSeparator);
            }
        }

        public CalcState AdvancedCalcState
        {
            get
            {
                return HavocCalculator.CalculateResult(
                    CoinText, CoinUnit, RateText,
                    AttributesSummary, SpecialItemsRmb,
                    AmountPrecision, AmountRounding, RemarkSeparator);
            }
        }

        public CalcState SettingsSampleCalcState
        {
            get
            {
                return HavocCalculator.CalculateResult(
                    "53.05", CoinUnit.M, "53",
                    null, ExactDecimal.Zero,
                    AmountPrecision, AmountRounding, RemarkSeparator);
            }
        }

        public bool IsPureRateInvalid { get { return IsRateZeroOrInvalid(PureRateText); } }
        public bool IsAdvancedRateInvalid { get { return IsRateZeroOrInvalid(RateText); } }
        public bool IsDefaultRateInvalid { get { return IsRateZeroOrInvalid(DefaultRateText); } }

        public int ActiveLabFeatureCount
        {
            get
            {
                return (AutoDetectCoinUnit ? 1 : 0)
                    + (ShowSpecialGoldSkin ? 1 : 0)
                    + (ShowGoldSkin ? 1 : 0);
            }
        }

        private static bool IsRateZeroOrInvalid(string text)
        {
            string trimmed = (text ?? string.Empty).Trim();
            if (trimmed.Length == 0) return false;
            ExactDecimal? value = HavocCalculator.ParseDecimal(trimmed);
            return !value.HasValue || !value.Value.IsPositive;
        }

        public void UpdatePureCoinInput(string rawInput)
        {
            if (AutoDetectCoinUnit)
            {
                CoinParseResult parsed = HavocCalculator.ParseCoinInput(rawInput);
                PureCoinText = parsed.NumericOnly;
                if (parsed.DetectedUnit.HasValue)
                {
                    PureCoinUnit = parsed.DetectedUnit.Value;
                    _isPureUnitManuallySelected = false;
                    PureUnitFlashTrigger++;
                }
                else if (parsed.NumericOnly.Length == 0 && !_isPureUnitManuallySelected)
                {
                    PureCoinUnit = CoinUnit.None;
                }
            }
            else
            {
                PureCoinText = HavocCalculator.SanitizeDecimalInput(rawInput);
            }
            NotifyStateChanged();
        }

        public void SelectPureCoinUnit(CoinUnit newUnit)
        {
            PureCoinUnit = newUnit;
            _isPureUnitManuallySelected = true;
            if (newUnit != CoinUnit.None) PureUnitFlashTrigger++;
            NotifyStateChanged();
        }

        public void UpdatePureRate(string rawInput)
        {
            PureRateText = HavocCalculator.SanitizeDecimalInput(rawInput);
            NotifyStateChanged();
        }

        public void ResetPure()
        {
            PureCoinText = string.Empty;
            PureCoinUnit = AutoDetectCoinUnit ? CoinUnit.None : DefaultCoinUnit;
            _isPureUnitManuallySelected = !AutoDetectCoinUnit;
            PureRateText = DefaultRateText;
            NotifyStateChanged();
        }

        public void UpdateAdvancedCoinInput(string rawInput)
        {
            if (AutoDetectCoinUnit)
            {
                CoinParseResult parsed = HavocCalculator.ParseCoinInput(rawInput);
                CoinText = parsed.NumericOnly;
                if (parsed.DetectedUnit.HasValue)
                {
                    CoinUnit = parsed.DetectedUnit.Value;
                    _isUnitManuallySelected = false;
                    UnitFlashTrigger++;
                }
                else if (parsed.NumericOnly.Length == 0 && !_isUnitManuallySelected)
                {
                    CoinUnit = CoinUnit.None;
                }
            }
            else
            {
                CoinText = HavocCalculator.SanitizeDecimalInput(rawInput);
            }
            NotifyStateChanged();
        }

        public void SelectAdvancedCoinUnit(CoinUnit newUnit)
        {
            CoinUnit = newUnit;
            _isUnitManuallySelected = true;
            if (newUnit != CoinUnit.None) UnitFlashTrigger++;
            NotifyStateChanged();
        }

        public void UpdateAdvancedRate(string rawInput)
        {
            RateText = HavocCalculator.SanitizeDecimalInput(rawInput);
            NotifyStateChanged();
        }

        public void UpdateNineSlotTrialCardCount(string rawInput)
        {
            NineSlotTrialCardCountText = HavocCalculator.SanitizeIntegerInput(rawInput, 4);
            NotifyStateChanged();
        }

        public void UpdateABigAmmoCount(string rawInput)
        {
            ABigAmmoCountText = HavocCalculator.SanitizeIntegerInput(rawInput, 6);
            NotifyStateChanged();
        }

        public void UpdateABigAmmoUnitPrice(string rawInput)
        {
            ABigAmmoUnitPriceText = HavocCalculator.SanitizeDecimalInput(rawInput);
            NotifyStateChanged();
        }

        public void UpdateTier6ArmorCount(string rawInput)
        {
            Tier6ArmorCountText = HavocCalculator.SanitizeIntegerInput(rawInput, 6);
            NotifyStateChanged();
        }

        public void UpdateTier6ArmorUnitPrice(string rawInput)
        {
            Tier6ArmorUnitPriceText = HavocCalculator.SanitizeDecimalInput(rawInput);
            NotifyStateChanged();
        }

        public void UpdateRedAmmoCount(string rawInput)
        {
            RedAmmoCountText = HavocCalculator.SanitizeIntegerInput(rawInput, 6);
            NotifyStateChanged();
        }

        public void UpdateRedAmmoUnitPrice(string rawInput)
        {
            RedAmmoUnitPriceText = HavocCalculator.SanitizeDecimalInput(rawInput);
            NotifyStateChanged();
        }

        public bool HasSkin(SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: return _hasRedSkin;
                case SkinCategory.SpecialGold: return _hasSpecialGoldSkin;
                case SkinCategory.Gold: return _hasGoldSkin;
                case SkinCategory.Knife: return _hasKnifeSkin;
                default: return false;
            }
        }

        public void SetHasSkin(bool enabled, SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: _hasRedSkin = enabled; break;
                case SkinCategory.SpecialGold: _hasSpecialGoldSkin = enabled; break;
                case SkinCategory.Gold: _hasGoldSkin = enabled; break;
                case SkinCategory.Knife: _hasKnifeSkin = enabled; break;
            }
            NotifyStateChanged();
        }

        public IList<string> SelectedSkins(SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: return _selectedRedSkins;
                case SkinCategory.SpecialGold: return _selectedSpecialGoldSkins;
                case SkinCategory.Gold: return _selectedGoldSkins;
                case SkinCategory.Knife: return _selectedKnifeSkins;
                default: return new string[0];
            }
        }

        public void ToggleSkin(string skinName, SkinCategory category)
        {
            List<string> updated = SkinCatalog.ToggleSelection(
                SelectedSkins(category),
                skinName,
                SkinCatalog.GetCatalog(category));

            switch (category)
            {
                case SkinCategory.Red: _selectedRedSkins = updated; break;
                case SkinCategory.SpecialGold: _selectedSpecialGoldSkins = updated; break;
                case SkinCategory.Gold: _selectedGoldSkins = updated; break;
                case SkinCategory.Knife: _selectedKnifeSkins = updated; break;
            }

            if (updated.Count > 0 && !HasSkin(category))
            {
                SetHasSkin(true, category);
                return;
            }
            NotifyStateChanged();
        }

        public void ClearSkins(SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: _selectedRedSkins = new List<string>(); break;
                case SkinCategory.SpecialGold: _selectedSpecialGoldSkins = new List<string>(); break;
                case SkinCategory.Gold: _selectedGoldSkins = new List<string>(); break;
                case SkinCategory.Knife: _selectedKnifeSkins = new List<string>(); break;
            }
            NotifyStateChanged();
        }

        public void ResetAdvanced()
        {
            CoinText = string.Empty;
            CoinUnit = AutoDetectCoinUnit ? CoinUnit.None : DefaultCoinUnit;
            _isUnitManuallySelected = !AutoDetectCoinUnit;
            RateText = DefaultRateText;

            _hasRedSkin = false;
            _selectedRedSkins = new List<string>();
            _hasSpecialGoldSkin = false;
            _selectedSpecialGoldSkins = new List<string>();
            _hasGoldSkin = false;
            _selectedGoldSkins = new List<string>();
            _hasKnifeSkin = false;
            _selectedKnifeSkins = new List<string>();

            _safeSlots = 6;
            _hasNineSlotTrialCard = false;
            NineSlotTrialCardCountText = string.Empty;

            _staminaLevel = 5;
            _weightLevel = 5;
            _divingCenterLevel = null;
            _decontaminationLevel = null;

            _hasABigAmmo = false;
            ABigAmmoCountText = string.Empty;
            ABigAmmoUnitPriceText = DefaultABigAmmoPriceText;

            _hasTier6Armor = false;
            Tier6ArmorCountText = string.Empty;
            Tier6ArmorUnitPriceText = DefaultTier6ArmorPriceText;

            _hasRedAmmo = false;
            RedAmmoCountText = string.Empty;
            RedAmmoUnitPriceText = DefaultRedAmmoPriceText;

            _showSkinsLayer = DefaultShowSkinsLayer;
            _showSafeBoxLayer = DefaultShowSafeBoxLayer;
            _showBaseLayer = DefaultShowBaseLayer;
            _showSpecialItemsLayer = DefaultShowSpecialItemsLayer;

            NotifyStateChanged();
        }

        public void RecordHistory(string rmbFormatted, string remark, DateTime? timestamp = null)
        {
            if (!AutoSaveHistory) return;

            DateTime now = timestamp ?? DateTime.Now;
            long nowMillis = (long)(now.ToUniversalTime() - UnixEpochUtc).TotalMilliseconds;
            long maxExistingId = _historyEntries.Count > 0 ? _historyEntries.Max(e => e.Id) : 0;
            long uniqueId = Math.Max(nowMillis, maxExistingId + 1);

            var entry = new HistoryEntry(
                uniqueId,
                HavocCalculator.FormatTimestamp(now),
                rmbFormatted,
                remark);

            var updated = new List<HistoryEntry>(Math.Min(HistoryLimit, _historyEntries.Count + 1)) { entry };
            for (int i = 0; i < _historyEntries.Count && updated.Count < HistoryLimit; i++)
            {
                if (!string.Equals(_historyEntries[i].Remark, remark, StringComparison.Ordinal))
                {
                    updated.Add(_historyEntries[i]);
                }
            }

            _historyEntries = updated;
            SaveHistory();
            NotifyStateChanged();
        }

        public void DeleteHistoryEntry(long id)
        {
            _historyEntries.RemoveAll(e => e.Id == id);
            SaveHistory();
            NotifyStateChanged();
        }

        public void ClearHistory()
        {
            _historyEntries = new List<HistoryEntry>();
            SaveHistory();
            NotifyStateChanged();
        }

        public void SetAutoDetectCoinUnit(bool enabled)
        {
            AutoDetectCoinUnit = enabled;
            _storage.SetBool(Keys.AutoDetectUnit, enabled);
            if (!enabled)
            {
                _isUnitManuallySelected = true;
                _isPureUnitManuallySelected = true;
            }
            NotifyStateChanged();
        }

        public void SetShowSpecialGoldSkin(bool enabled)
        {
            ShowSpecialGoldSkin = enabled;
            _storage.SetBool(Keys.ShowSpecialGoldSkin, enabled);
            NotifyStateChanged();
        }

        public void SetShowGoldSkin(bool enabled)
        {
            ShowGoldSkin = enabled;
            _storage.SetBool(Keys.ShowGoldSkin, enabled);
            NotifyStateChanged();
        }

        public void SetStartPage(StartPageOption option)
        {
            StartPage = option;
            _storage.SetString(Keys.StartPage, option.ToStorageValue());
            NotifyStateChanged();
        }

        public void SetDefaultRate(string raw)
        {
            string cleaned = HavocCalculator.SanitizeDecimalInput(raw);
            string oldDefault = DefaultRateText;
            DefaultRateText = cleaned;
            _storage.SetString(Keys.DefaultRate, cleaned);
            if (PureRateText.Length == 0 || string.Equals(PureRateText, oldDefault, StringComparison.Ordinal))
                PureRateText = cleaned;
            if (RateText.Length == 0 || string.Equals(RateText, oldDefault, StringComparison.Ordinal))
                RateText = cleaned;
            NotifyStateChanged();
        }

        public void SetDefaultCoinUnit(CoinUnit unit)
        {
            DefaultCoinUnit = unit;
            _storage.SetString(Keys.DefaultCoinUnit, unit.ToStorageValue());
            if (PureCoinText.Length == 0) PureCoinUnit = unit;
            if (CoinText.Length == 0) CoinUnit = unit;
            NotifyStateChanged();
        }

        public void SetDefaultABigAmmoPrice(string raw)
        {
            string cleaned = HavocCalculator.SanitizeDecimalInput(raw);
            string oldDefault = DefaultABigAmmoPriceText;
            DefaultABigAmmoPriceText = cleaned;
            _storage.SetString(Keys.DefaultABigAmmoPrice, cleaned);
            if (ABigAmmoUnitPriceText.Length == 0 || string.Equals(ABigAmmoUnitPriceText, oldDefault, StringComparison.Ordinal))
                ABigAmmoUnitPriceText = cleaned;
            NotifyStateChanged();
        }

        public void SetDefaultTier6ArmorPrice(string raw)
        {
            string cleaned = HavocCalculator.SanitizeDecimalInput(raw);
            string oldDefault = DefaultTier6ArmorPriceText;
            DefaultTier6ArmorPriceText = cleaned;
            _storage.SetString(Keys.DefaultTier6ArmorPrice, cleaned);
            if (Tier6ArmorUnitPriceText.Length == 0 || string.Equals(Tier6ArmorUnitPriceText, oldDefault, StringComparison.Ordinal))
                Tier6ArmorUnitPriceText = cleaned;
            NotifyStateChanged();
        }

        public void SetDefaultRedAmmoPrice(string raw)
        {
            string cleaned = HavocCalculator.SanitizeDecimalInput(raw);
            string oldDefault = DefaultRedAmmoPriceText;
            DefaultRedAmmoPriceText = cleaned;
            _storage.SetString(Keys.DefaultRedAmmoPrice, cleaned);
            if (RedAmmoUnitPriceText.Length == 0 || string.Equals(RedAmmoUnitPriceText, oldDefault, StringComparison.Ordinal))
                RedAmmoUnitPriceText = cleaned;
            NotifyStateChanged();
        }

        public void SetAmountPrecision(AmountPrecision precision)
        {
            AmountPrecision = precision;
            _storage.SetString(Keys.AmountPrecision, precision.ToStorageValue());
            NotifyStateChanged();
        }

        public void SetAmountRounding(AmountRounding rounding)
        {
            AmountRounding = rounding;
            _storage.SetString(Keys.AmountRounding, rounding.ToStorageValue());
            NotifyStateChanged();
        }

        public void SetRemarkSeparator(RemarkSeparator separator)
        {
            RemarkSeparator = separator;
            _storage.SetString(Keys.RemarkSeparator, separator.ToStorageValue());
            NotifyStateChanged();
        }

        public void SetIncludeSpecialItemPriceInRemark(bool enabled)
        {
            IncludeSpecialItemPriceInRemark = enabled;
            _storage.SetBool(Keys.IncludeSpecialItemPriceInRemark, enabled);
            NotifyStateChanged();
        }

        public void SetThemeMode(ThemeMode mode)
        {
            ThemeMode = mode;
            _storage.SetString(Keys.ThemeMode, mode.ToStorageValue());
            EventHandler handler = ThemeChanged;
            if (handler != null) handler(this, EventArgs.Empty);
            NotifyStateChanged();
        }

        public void SetDefaultShowSkinsLayer(bool visible)
        {
            DefaultShowSkinsLayer = visible;
            _showSkinsLayer = visible;
            _storage.SetBool(Keys.DefaultShowSkinsLayer, visible);
            NotifyStateChanged();
        }

        public void SetDefaultShowSafeBoxLayer(bool visible)
        {
            DefaultShowSafeBoxLayer = visible;
            _showSafeBoxLayer = visible;
            _storage.SetBool(Keys.DefaultShowSafeBoxLayer, visible);
            NotifyStateChanged();
        }

        public void SetDefaultShowBaseLayer(bool visible)
        {
            DefaultShowBaseLayer = visible;
            _showBaseLayer = visible;
            _storage.SetBool(Keys.DefaultShowBaseLayer, visible);
            NotifyStateChanged();
        }

        public void SetDefaultShowSpecialItemsLayer(bool visible)
        {
            DefaultShowSpecialItemsLayer = visible;
            _showSpecialItemsLayer = visible;
            _storage.SetBool(Keys.DefaultShowSpecialItemsLayer, visible);
            NotifyStateChanged();
        }

        public void SetAutoSaveHistory(bool enabled)
        {
            AutoSaveHistory = enabled;
            _storage.SetBool(Keys.AutoSaveHistory, enabled);
            NotifyStateChanged();
        }

        public void SetHistoryLimit(int limit)
        {
            if (!HistoryLimitOptions.Contains(limit)) return;
            HistoryLimit = limit;
            _storage.SetInt(Keys.HistoryLimit, limit);
            if (_historyEntries.Count > limit)
            {
                _historyEntries = _historyEntries.Take(limit).ToList();
                SaveHistory();
            }
            NotifyStateChanged();
        }

        public void ResetDefaultSettings()
        {
            string oldDefaultRate = DefaultRateText;
            string oldDefaultABigAmmoPrice = DefaultABigAmmoPriceText;
            string oldDefaultTier6ArmorPrice = DefaultTier6ArmorPriceText;
            string oldDefaultRedAmmoPrice = DefaultRedAmmoPriceText;

            StartPage = StartPageOption.Pure;
            DefaultRateText = string.Empty;
            if (string.Equals(PureRateText, oldDefaultRate, StringComparison.Ordinal)) PureRateText = string.Empty;
            if (string.Equals(RateText, oldDefaultRate, StringComparison.Ordinal)) RateText = string.Empty;

            DefaultCoinUnit = CoinUnit.M;
            if (PureCoinText.Length == 0) PureCoinUnit = CoinUnit.M;
            if (CoinText.Length == 0) CoinUnit = CoinUnit.M;

            DefaultABigAmmoPriceText = DefaultABigAmmoUnitPrice;
            if (string.Equals(ABigAmmoUnitPriceText, oldDefaultABigAmmoPrice, StringComparison.Ordinal))
                ABigAmmoUnitPriceText = DefaultABigAmmoUnitPrice;

            DefaultTier6ArmorPriceText = DefaultTier6ArmorUnitPrice;
            if (string.Equals(Tier6ArmorUnitPriceText, oldDefaultTier6ArmorPrice, StringComparison.Ordinal))
                Tier6ArmorUnitPriceText = DefaultTier6ArmorUnitPrice;

            DefaultRedAmmoPriceText = string.Empty;
            if (string.Equals(RedAmmoUnitPriceText, oldDefaultRedAmmoPrice, StringComparison.Ordinal))
                RedAmmoUnitPriceText = string.Empty;

            AmountPrecision = AmountPrecision.TwoDecimals;
            AmountRounding = AmountRounding.HalfUp;
            RemarkSeparator = RemarkSeparator.Pipe;
            IncludeSpecialItemPriceInRemark = true;
            ThemeMode = ThemeMode.System;

            DefaultShowSkinsLayer = true;
            _showSkinsLayer = true;
            DefaultShowSafeBoxLayer = true;
            _showSafeBoxLayer = true;
            DefaultShowBaseLayer = true;
            _showBaseLayer = true;
            DefaultShowSpecialItemsLayer = true;
            _showSpecialItemsLayer = true;

            AutoSaveHistory = true;
            HistoryLimit = DefaultHistoryLimit;

            _storage.SetString(Keys.StartPage, StartPageOption.Pure.ToStorageValue());
            _storage.SetString(Keys.DefaultRate, string.Empty);
            _storage.SetString(Keys.DefaultCoinUnit, CoinUnit.M.ToStorageValue());
            _storage.SetString(Keys.DefaultABigAmmoPrice, DefaultABigAmmoUnitPrice);
            _storage.SetString(Keys.DefaultTier6ArmorPrice, DefaultTier6ArmorUnitPrice);
            _storage.SetString(Keys.DefaultRedAmmoPrice, string.Empty);
            _storage.SetString(Keys.AmountPrecision, AmountPrecision.TwoDecimals.ToStorageValue());
            _storage.SetString(Keys.AmountRounding, AmountRounding.HalfUp.ToStorageValue());
            _storage.SetString(Keys.RemarkSeparator, RemarkSeparator.Pipe.ToStorageValue());
            _storage.SetBool(Keys.IncludeSpecialItemPriceInRemark, true);
            _storage.SetString(Keys.ThemeMode, ThemeMode.System.ToStorageValue());
            _storage.SetBool(Keys.DefaultShowSkinsLayer, true);
            _storage.SetBool(Keys.DefaultShowSafeBoxLayer, true);
            _storage.SetBool(Keys.DefaultShowBaseLayer, true);
            _storage.SetBool(Keys.DefaultShowSpecialItemsLayer, true);
            _storage.SetBool(Keys.AutoSaveHistory, true);
            _storage.SetInt(Keys.HistoryLimit, DefaultHistoryLimit);

            EventHandler themeHandler = ThemeChanged;
            if (themeHandler != null) themeHandler(this, EventArgs.Empty);
            NotifyStateChanged();
        }

        private void SaveHistory()
        {
            List<HistoryEntry> trimmed = _historyEntries.Take(HistoryLimit).ToList();
            _storage.SetString(Keys.HistoryJson, SimpleJson.SerializeHistoryEntries(trimmed));
        }

        private void NotifyStateChanged()
        {
            EventHandler handler = StateChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }
}
