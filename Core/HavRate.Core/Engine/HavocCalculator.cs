using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HavRate.Core.Enums;
using HavRate.Core.Models;

namespace HavRate.Core.Engine
{
    public struct CoinParseResult
    {
        public string NumericOnly { get; private set; }
        public CoinUnit? DetectedUnit { get; private set; }

        public CoinParseResult(string numericOnly, CoinUnit? detectedUnit) : this()
        {
            NumericOnly = numericOnly;
            DetectedUnit = detectedUnit;
        }
    }

    public static class HavocCalculator
    {
        public static ExactDecimal? ParseDecimal(string raw)
        {
            ExactDecimal value;
            return ExactDecimal.TryParse(raw, out value) ? value : (ExactDecimal?)null;
        }

        public static string CleanString(ExactDecimal value)
        {
            return value.ToCleanString();
        }

        public static CoinParseResult ParseCoinInput(string rawInput)
        {
            if (string.IsNullOrEmpty(rawInput))
            {
                return new CoinParseResult(string.Empty, null);
            }

            var numberPart = new StringBuilder(rawInput.Length);
            bool hasDot = false;
            CoinUnit? detectedUnit = null;

            for (int i = 0; i < rawInput.Length; i++)
            {
                char ch = rawInput[i];
                if (ch >= '0' && ch <= '9')
                {
                    numberPart.Append(ch);
                }
                else if (ch == '.' && !hasDot)
                {
                    hasDot = true;
                    numberPart.Append(ch);
                }
                else if (ch == 'k' || ch == 'K')
                {
                    detectedUnit = CoinUnit.K;
                }
                else if (ch == 'm' || ch == 'M')
                {
                    detectedUnit = CoinUnit.M;
                }
                else if (ch == 'b' || ch == 'B')
                {
                    detectedUnit = CoinUnit.B;
                }
            }

            return new CoinParseResult(numberPart.ToString(), detectedUnit);
        }

        public static string SanitizeDecimalInput(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            var result = new StringBuilder(input.Length);
            bool hasDot = false;
            for (int i = 0; i < input.Length; i++)
            {
                char ch = input[i];
                if (ch >= '0' && ch <= '9')
                {
                    result.Append(ch);
                }
                else if (ch == '.' && !hasDot)
                {
                    hasDot = true;
                    result.Append(ch);
                }
            }
            return result.ToString();
        }

        public static string SanitizeIntegerInput(string input, int maxDigits = 4)
        {
            if (string.IsNullOrEmpty(input) || maxDigits <= 0) return string.Empty;

            var result = new StringBuilder(Math.Min(input.Length, maxDigits));
            for (int i = 0; i < input.Length; i++)
            {
                char ch = input[i];
                if (ch >= '0' && ch <= '9')
                {
                    result.Append(ch);
                    if (result.Length >= maxDigits) break;
                }
            }
            return result.ToString();
        }

        public static ExactDecimal CalcSpecialItemSubtotal(
            bool enabled,
            string countText,
            string unitPriceText)
        {
            if (!enabled) return ExactDecimal.Zero;
            int count;
            if (!int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out count) || count <= 0)
                return ExactDecimal.Zero;
            ExactDecimal unitPrice;
            if (!ExactDecimal.TryParse(unitPriceText, out unitPrice) || !unitPrice.IsPositive)
                return ExactDecimal.Zero;

            return unitPrice * ExactDecimal.FromInt64(count);
        }

        public static string FormatQuantityAttribute(
            string label,
            bool enabled,
            string countText,
            string unitSuffix,
            string unitPriceText = null,
            bool includeUnitPrice = true)
        {
            if (!enabled) return null;

            int? count = null;
            int parsedCount;
            if (int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out parsedCount) && parsedCount > 0)
            {
                count = parsedCount;
            }

            ExactDecimal? unitPrice = null;
            ExactDecimal parsedPrice;
            if (includeUnitPrice && ExactDecimal.TryParse(unitPriceText, out parsedPrice) && parsedPrice.IsPositive)
            {
                unitPrice = parsedPrice;
            }

            string quantityPart = count.HasValue ? (count.Value.ToString(CultureInfo.InvariantCulture) + unitSuffix) : "有";
            string pricePart = unitPrice.HasValue ? ("(" + CleanString(unitPrice.Value) + "元/" + unitSuffix + ")") : string.Empty;
            return label + ":" + quantityPart + pricePart;
        }

        public static string FormatAttributesSummary(
            bool hasRedSkin,
            IList<string> selectedRedSkins,
            bool showSpecialGoldSkin,
            bool hasSpecialGoldSkin,
            IList<string> selectedSpecialGoldSkins,
            bool showGoldSkin,
            bool hasGoldSkin,
            IList<string> selectedGoldSkins,
            bool hasKnifeSkin,
            IList<string> selectedKnifeSkins,
            int safeSlots,
            bool hasNineSlotTrialCard,
            string nineSlotTrialCardCountText,
            int staminaLevel,
            int weightLevel,
            int? divingCenterLevel,
            int? decontaminationLevel,
            bool hasABigAmmo,
            string aBigAmmoCountText,
            string aBigAmmoUnitPriceText,
            bool hasTier6Armor,
            string tier6ArmorCountText,
            string tier6ArmorUnitPriceText,
            bool hasRedAmmo,
            string redAmmoCountText,
            string redAmmoUnitPriceText,
            bool includeSpecialItemPriceInRemark = true)
        {
            var parts = new List<string>(12);

            string redText = !hasRedSkin
                ? "无"
                : (selectedRedSkins.Count > 0 ? Net35Compat.Join("/", selectedRedSkins) : "有");
            parts.Add("红皮:" + redText);

            if (showSpecialGoldSkin && hasSpecialGoldSkin)
            {
                string specialGoldText = selectedSpecialGoldSkins.Count == 0
                    ? "有"
                    : Net35Compat.Join("/", selectedSpecialGoldSkins);
                parts.Add("特殊金皮:" + specialGoldText);
            }

            if (showGoldSkin && hasGoldSkin)
            {
                string goldText = selectedGoldSkins.Count == 0
                    ? "有"
                    : Net35Compat.Join("/", selectedGoldSkins);
                parts.Add("金皮:" + goldText);
            }

            string knifeText = !hasKnifeSkin
                ? "无"
                : (selectedKnifeSkins.Count > 0 ? Net35Compat.Join("/", selectedKnifeSkins) : "有");
            parts.Add("刀皮:" + knifeText);

            parts.Add("保险:" + safeSlots.ToString(CultureInfo.InvariantCulture) + "格");

            string trialCard = FormatQuantityAttribute(
                "9格体验卡",
                hasNineSlotTrialCard,
                nineSlotTrialCardCountText,
                "张");
            if (trialCard != null) parts.Add(trialCard);

            parts.Add("体力:" + staminaLevel.ToString(CultureInfo.InvariantCulture) + "级");
            parts.Add("负重:" + weightLevel.ToString(CultureInfo.InvariantCulture) + "级");

            if (divingCenterLevel.HasValue)
            {
                parts.Add("潜水中心:" + divingCenterLevel.Value.ToString(CultureInfo.InvariantCulture) + "级");
            }
            if (decontaminationLevel.HasValue)
            {
                parts.Add("洗消舱:" + decontaminationLevel.Value.ToString(CultureInfo.InvariantCulture) + "级");
            }

            string aBigAmmo = FormatQuantityAttribute(
                "A大子弹",
                hasABigAmmo,
                aBigAmmoCountText,
                "发",
                aBigAmmoUnitPriceText,
                includeSpecialItemPriceInRemark);
            if (aBigAmmo != null) parts.Add(aBigAmmo);

            string tier6Armor = FormatQuantityAttribute(
                "六套",
                hasTier6Armor,
                tier6ArmorCountText,
                "套",
                tier6ArmorUnitPriceText,
                includeSpecialItemPriceInRemark);
            if (tier6Armor != null) parts.Add(tier6Armor);

            string redAmmo = FormatQuantityAttribute(
                "红弹",
                hasRedAmmo,
                redAmmoCountText,
                "组",
                redAmmoUnitPriceText,
                includeSpecialItemPriceInRemark);
            if (redAmmo != null) parts.Add(redAmmo);

            return Net35Compat.Join(" ", parts);
        }

        public static CalcState CalculateResult(
            string coinText,
            CoinUnit coinUnit,
            string rateText,
            string attributesSummary = null,
            ExactDecimal extraRmb = default(ExactDecimal),
            AmountPrecision precision = AmountPrecision.TwoDecimals,
            AmountRounding rounding = AmountRounding.HalfUp,
            RemarkSeparator remarkSeparator = RemarkSeparator.Pipe)
        {
            string trimmedCoin = (coinText ?? string.Empty).Trim();
            string trimmedRate = (rateText ?? string.Empty).Trim();
            if (trimmedCoin.Length == 0 || trimmedRate.Length == 0)
            {
                return CalcState.Incomplete();
            }

            ExactDecimal coinsInput;
            if (!ExactDecimal.TryParse(trimmedCoin, out coinsInput))
            {
                return CalcState.Error("请输入有效的哈夫币数量");
            }
            ExactDecimal rate;
            if (!ExactDecimal.TryParse(trimmedRate, out rate))
            {
                return CalcState.Error("请输入有效的比例");
            }
            if (!rate.IsPositive)
            {
                return CalcState.Error("比例必须大于 0");
            }

            try
            {
                ExactDecimal coinsInWan = coinsInput * coinUnit.GetToWanMultiplier();
                bool hasExtra = extraRmb.IsPositive;
                ExactDecimal totalNumerator = hasExtra ? (coinsInWan + (rate * extraRmb)) : coinsInWan;

                int scale = precision.GetScale();
                string rmbFormatted = ExactDecimal.DivideAndFormat(totalNumerator, rate, scale, rounding);

                string breakdownText = null;
                if (hasExtra)
                {
                    string coinOnlyFormatted = ExactDecimal.DivideAndFormat(coinsInWan, rate, scale, rounding);
                    breakdownText = "纯币 ¥" + coinOnlyFormatted + " + 特殊物品 ¥" + CleanString(extraRmb);
                }

                var remarkParts = new List<string>(4)
                {
                    CleanString(coinsInput) + coinUnit.GetSuffix(),
                    "1:" + CleanString(rate),
                    rmbFormatted + "元"
                };
                if (!Net35Compat.IsNullOrWhiteSpace(attributesSummary))
                {
                    remarkParts.Add(attributesSummary.Trim());
                }

                return CalcState.Valid(
                    rmbFormatted,
                    Net35Compat.Join(remarkSeparator.GetSeparatorText(), remarkParts),
                    breakdownText);
            }
            catch
            {
                return CalcState.Error("数值超出计算范围");
            }
        }

        public static string FormatTimestamp(DateTime? dateTime = null)
        {
            DateTime dt = dateTime ?? DateTime.Now;
            return dt.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
