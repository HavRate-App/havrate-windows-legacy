using System.Collections.Generic;
using HavRate.Core.Engine;

namespace HavRate.Core.Enums
{
    public enum AppDestination
    {
        Pure,
        Advanced,
        History,
        Lab,
        Settings
    }

    public enum ThemeMode
    {
        System,
        Light,
        Dark
    }

    public enum StartPageOption
    {
        Pure,
        Advanced
    }

    public enum AmountPrecision
    {
        TwoDecimals,
        OneDecimal,
        Integer
    }

    public enum AmountRounding
    {
        HalfUp,
        Floor,
        Ceiling
    }

    public enum RemarkSeparator
    {
        Pipe,
        Slash,
        Space,
        Newline
    }

    public enum CoinUnit
    {
        None,
        K,
        M,
        B
    }

    public enum SkinCategory
    {
        Red,
        SpecialGold,
        Gold,
        Knife
    }

    public static class EnumExtensions
    {
        public static readonly ThemeMode[] AllThemeModes = new[]
        {
            ThemeMode.System, ThemeMode.Light, ThemeMode.Dark
        };

        public static readonly StartPageOption[] AllStartPageOptions = new[]
        {
            StartPageOption.Pure, StartPageOption.Advanced
        };

        public static readonly AmountPrecision[] AllAmountPrecisions = new[]
        {
            AmountPrecision.TwoDecimals, AmountPrecision.OneDecimal, AmountPrecision.Integer
        };

        public static readonly AmountRounding[] AllAmountRoundings = new[]
        {
            AmountRounding.HalfUp, AmountRounding.Floor, AmountRounding.Ceiling
        };

        public static readonly RemarkSeparator[] AllRemarkSeparators = new[]
        {
            RemarkSeparator.Pipe, RemarkSeparator.Slash, RemarkSeparator.Space, RemarkSeparator.Newline
        };

        public static readonly CoinUnit[] AllCoinUnits = new[]
        {
            CoinUnit.None, CoinUnit.K, CoinUnit.M, CoinUnit.B
        };

        public static string ToStorageValue(this ThemeMode mode)
        {
            switch (mode)
            {
                case ThemeMode.Light: return "LIGHT";
                case ThemeMode.Dark: return "DARK";
                default: return "SYSTEM";
            }
        }

        public static ThemeMode ParseThemeMode(string raw, ThemeMode fallback = ThemeMode.System)
        {
            switch (raw)
            {
                case "SYSTEM": return ThemeMode.System;
                case "LIGHT": return ThemeMode.Light;
                case "DARK": return ThemeMode.Dark;
                default: return fallback;
            }
        }

        public static string GetLabel(this ThemeMode mode)
        {
            switch (mode)
            {
                case ThemeMode.Light: return "浅色";
                case ThemeMode.Dark: return "深色";
                default: return "跟随系统";
            }
        }

        public static string ToStorageValue(this StartPageOption option)
        {
            return option == StartPageOption.Advanced ? "ADVANCED" : "PURE";
        }

        public static StartPageOption ParseStartPageOption(string raw, StartPageOption fallback = StartPageOption.Pure)
        {
            switch (raw)
            {
                case "PURE": return StartPageOption.Pure;
                case "ADVANCED": return StartPageOption.Advanced;
                default: return fallback;
            }
        }

        public static string GetLabel(this StartPageOption option)
        {
            return option == StartPageOption.Advanced ? "进阶折算" : "纯币折算";
        }

        public static AppDestination ToDestination(this StartPageOption option)
        {
            return option == StartPageOption.Advanced ? AppDestination.Advanced : AppDestination.Pure;
        }

        public static string ToStorageValue(this AmountPrecision precision)
        {
            switch (precision)
            {
                case AmountPrecision.OneDecimal: return "ONE_DECIMAL";
                case AmountPrecision.Integer: return "INTEGER";
                default: return "TWO_DECIMALS";
            }
        }

        public static AmountPrecision ParseAmountPrecision(string raw, AmountPrecision fallback = AmountPrecision.TwoDecimals)
        {
            switch (raw)
            {
                case "TWO_DECIMALS": return AmountPrecision.TwoDecimals;
                case "ONE_DECIMAL": return AmountPrecision.OneDecimal;
                case "INTEGER": return AmountPrecision.Integer;
                default: return fallback;
            }
        }

        public static string GetLabel(this AmountPrecision precision)
        {
            switch (precision)
            {
                case AmountPrecision.OneDecimal: return "1位小数";
                case AmountPrecision.Integer: return "取整";
                default: return "2位小数";
            }
        }

        public static int GetScale(this AmountPrecision precision)
        {
            switch (precision)
            {
                case AmountPrecision.OneDecimal: return 1;
                case AmountPrecision.Integer: return 0;
                default: return 2;
            }
        }

        public static string ToStorageValue(this AmountRounding rounding)
        {
            switch (rounding)
            {
                case AmountRounding.Floor: return "FLOOR";
                case AmountRounding.Ceiling: return "CEILING";
                default: return "HALF_UP";
            }
        }

        public static AmountRounding ParseAmountRounding(string raw, AmountRounding fallback = AmountRounding.HalfUp)
        {
            switch (raw)
            {
                case "HALF_UP": return AmountRounding.HalfUp;
                case "FLOOR": return AmountRounding.Floor;
                case "CEILING": return AmountRounding.Ceiling;
                default: return fallback;
            }
        }

        public static string GetLabel(this AmountRounding rounding)
        {
            switch (rounding)
            {
                case AmountRounding.Floor: return "向下取整";
                case AmountRounding.Ceiling: return "向上取整";
                default: return "四舍五入";
            }
        }

        public static string ToStorageValue(this RemarkSeparator separator)
        {
            switch (separator)
            {
                case RemarkSeparator.Slash: return "SLASH";
                case RemarkSeparator.Space: return "SPACE";
                case RemarkSeparator.Newline: return "NEWLINE";
                default: return "PIPE";
            }
        }

        public static RemarkSeparator ParseRemarkSeparator(string raw, RemarkSeparator fallback = RemarkSeparator.Pipe)
        {
            switch (raw)
            {
                case "PIPE": return RemarkSeparator.Pipe;
                case "SLASH": return RemarkSeparator.Slash;
                case "SPACE": return RemarkSeparator.Space;
                case "NEWLINE": return RemarkSeparator.Newline;
                default: return fallback;
            }
        }

        public static string GetLabel(this RemarkSeparator separator)
        {
            switch (separator)
            {
                case RemarkSeparator.Slash: return "斜杠 /";
                case RemarkSeparator.Space: return "空格";
                case RemarkSeparator.Newline: return "换行";
                default: return "竖线 |";
            }
        }

        public static string GetSeparatorText(this RemarkSeparator separator)
        {
            switch (separator)
            {
                case RemarkSeparator.Slash: return " / ";
                case RemarkSeparator.Space: return " ";
                case RemarkSeparator.Newline: return "\n";
                default: return " | ";
            }
        }

        public static string ToStorageValue(this CoinUnit unit)
        {
            switch (unit)
            {
                case CoinUnit.None: return "NONE";
                case CoinUnit.K: return "K";
                case CoinUnit.B: return "B";
                default: return "M";
            }
        }

        public static CoinUnit ParseCoinUnit(string raw, CoinUnit fallback = CoinUnit.M)
        {
            switch (raw)
            {
                case "NONE": return CoinUnit.None;
                case "K": return CoinUnit.K;
                case "M": return CoinUnit.M;
                case "B": return CoinUnit.B;
                default: return fallback;
            }
        }

        public static string GetButtonLabel(this CoinUnit unit)
        {
            switch (unit)
            {
                case CoinUnit.None: return "无";
                case CoinUnit.K: return "K(千)";
                case CoinUnit.B: return "B(十亿)";
                default: return "M(百万)";
            }
        }

        public static string GetSuffix(this CoinUnit unit)
        {
            switch (unit)
            {
                case CoinUnit.K: return "K";
                case CoinUnit.M: return "M";
                case CoinUnit.B: return "B";
                default: return "";
            }
        }

        public static string GetPlaceholder(this CoinUnit unit)
        {
            switch (unit)
            {
                case CoinUnit.None: return "例如 530000";
                case CoinUnit.K: return "例如 530";
                case CoinUnit.B: return "例如 1.2";
                default: return "例如 53";
            }
        }

        public static ExactDecimal GetToWanMultiplier(this CoinUnit unit)
        {
            switch (unit)
            {
                case CoinUnit.None: return new ExactDecimal(1, 4);
                case CoinUnit.K: return new ExactDecimal(1, 1);
                case CoinUnit.B: return new ExactDecimal(100000, 0);
                default: return new ExactDecimal(100, 0);
            }
        }

        public static string GetSelectTitle(this SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: return "选择红皮";
                case SkinCategory.SpecialGold: return "选择特殊金皮";
                case SkinCategory.Gold: return "选择金皮";
                case SkinCategory.Knife: return "选择刀皮";
                default: return "选择皮肤";
            }
        }

        public static string GetLabel(this SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: return "红皮";
                case SkinCategory.SpecialGold: return "特殊金皮";
                case SkinCategory.Gold: return "金皮";
                case SkinCategory.Knife: return "刀皮";
                default: return "皮肤";
            }
        }
    }
}
