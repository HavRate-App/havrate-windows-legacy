using System;
using System.IO;
using System.Text.Json;
using HavRate.Core.Engine;
using HavRate.Core.Enums;
using HavRate.Core.Models;
using HavRate.Core.Store;
using Xunit;

namespace HavRate.Core.Tests;

public sealed class CoreParityTests
{
    [Fact]
    public void SharedSpecVectors_AllPass()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "calc_test_vectors.json");
        Assert.True(File.Exists(path));

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (JsonElement vec in doc.RootElement.GetProperty("vectors").EnumerateArray())
        {
            string name = vec.GetProperty("name").GetString() ?? "(unnamed)";
            string coinText = vec.GetProperty("coinText").GetString() ?? string.Empty;
            CoinUnit coinUnit = EnumExtensions.ParseCoinUnit(vec.GetProperty("coinUnit").GetString());
            string rateText = vec.GetProperty("rateText").GetString() ?? string.Empty;
            AmountPrecision precision = EnumExtensions.ParseAmountPrecision(vec.GetProperty("precision").GetString());
            AmountRounding rounding = EnumExtensions.ParseAmountRounding(vec.GetProperty("rounding").GetString());
            RemarkSeparator separator = EnumExtensions.ParseRemarkSeparator(vec.GetProperty("separator").GetString());
            ExactDecimal extraRmb = HavocCalculator.ParseDecimal(vec.GetProperty("extraRmb").GetString()) ?? ExactDecimal.Zero;
            string? attrs = vec.TryGetProperty("attributesSummary", out JsonElement attrEl) && attrEl.ValueKind == JsonValueKind.String
                ? attrEl.GetString()
                : null;

            CalcState result = HavocCalculator.CalculateResult(coinText, coinUnit, rateText, attrs, extraRmb, precision, rounding, separator);
            string expectedStatus = vec.GetProperty("expectedStatus").GetString()!;

            if (expectedStatus == "valid")
            {
                Assert.True(result.IsValid, $"Vector '{name}' failed: {result.ErrorMessage}");
                Assert.Equal(vec.GetProperty("expectedRmb").GetString(), result.RmbFormatted);
                Assert.Equal(vec.GetProperty("expectedRemark").GetString(), result.Remark);
                string? expectedBreakdown = vec.GetProperty("expectedBreakdown").ValueKind == JsonValueKind.String
                    ? vec.GetProperty("expectedBreakdown").GetString()
                    : null;
                Assert.Equal(expectedBreakdown, result.BreakdownText);
            }
            else if (expectedStatus == "incomplete")
            {
                Assert.True(result.IsIncomplete, $"Vector '{name}' expected incomplete");
            }
            else
            {
                Assert.True(result.IsError, $"Vector '{name}' expected error");
                Assert.Equal(vec.GetProperty("expectedError").GetString(), result.ErrorMessage);
            }
        }
    }

    [Fact]
    public void Store_HistoryAndJsonPersistence_WorksCleanly()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"havrate_legacy_test_{Guid.NewGuid():N}.json");
        try
        {
            var s1 = new HavocStore(new JsonFileSettingsStorage(tempPath));
            s1.SetDefaultRate("53");
            s1.SetThemeMode(ThemeMode.Dark);
            s1.RecordHistory("100.00", "53M | 1:53 | 100.00元", new DateTime(2026, 11, 28, 22, 0, 0));

            var s2 = new HavocStore(new JsonFileSettingsStorage(tempPath));
            Assert.Equal("53", s2.DefaultRateText);
            Assert.Equal(ThemeMode.Dark, s2.ThemeMode);
            Assert.Single(s2.HistoryEntries);
            Assert.Equal("11-28 22:00", s2.HistoryEntries[0].TimestampText);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}
