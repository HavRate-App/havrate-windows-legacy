#include "../havoc_core.h"
#include "../win_crt.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static int g_failures = 0;

static void check_eq(const char *case_id, const char *field, const char *actual, const char *expected) {
    if (strcmp(actual, expected) != 0) {
        fprintf(stderr, "FAIL [%s] %s: expected '%s', got '%s'\n", case_id, field, expected, actual);
        g_failures++;
    }
}

int main(void) {
    /* 1. Exact 40-skin catalog parity check */
    int c_red = 0, c_sg = 0, c_g = 0, c_k = 0;
    havoc_skin_catalog(SKIN_RED, &c_red);
    havoc_skin_catalog(SKIN_SPECIAL_GOLD, &c_sg);
    havoc_skin_catalog(SKIN_GOLD, &c_g);
    havoc_skin_catalog(SKIN_KNIFE, &c_k);
    if (c_red + c_sg + c_g + c_k != 40) {
        fprintf(stderr, "FAIL skin catalog count: expected 40, got %d\n", c_red + c_sg + c_g + c_k);
        g_failures++;
    }

    /* 2. Verify mini-CRT formatting, string helpers, and UTF-8 <-> UTF-16 roundtrip */
    char fmt_buf[64];
    crt_snprintf(fmt_buf, sizeof(fmt_buf), "%04u-%02d-%s-%ld", 7U, 5, "ok", 123456L);
    check_eq("crt_snprintf", "basic", fmt_buf, "0007-05-ok-123456");
    if (crt_strtol10("  42 ") != 42L || crt_strtol10("-17") != -17L || !crt_stristr_ascii("53.05M | 1:53", "53.05m")) {
        fprintf(stderr, "FAIL mini-CRT helper check\n");
        g_failures++;
    }
    uint16_t u16[128];
    char u8_rt[256];
    const char *sample_u8 = "哈夫币折算器 ¥100.09 · 蚀金玫瑰";
    crt_utf8_to_utf16(sample_u8, u16, 128);
    crt_utf16_to_utf8(u16, u8_rt, sizeof(u8_rt));
    check_eq("utf8_utf16_rt", "roundtrip", u8_rt, sample_u8);

    /* 3. Exact parity with spec/calc_test_vectors.json */
    struct {
        const char *id;
        const char *coin;
        CoinUnit unit;
        const char *rate;
        const char *extra;
        const char *attrs;
        AmountPrecision prec;
        AmountRounding rnd;
        RemarkSeparator sep;
        CalcStatus expected_status;
        const char *expected_rmb;
        const char *expected_remark;
        const char *expected_breakdown;
    } cases[] = {
        {"pure_basic_m", "53", UNIT_M, "53", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "100.00", "53M | 1:53 | 100.00元", ""},
        {"pure_fractional_half_up", "53.05", UNIT_M, "53", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "100.09", "53.05M | 1:53 | 100.09元", ""},
        {"pure_fractional_ceiling", "53.05", UNIT_M, "53", "0", NULL, PREC_TWO, ROUND_CEILING, SEP_PIPE,
         CALC_VALID, "100.10", "53.05M | 1:53 | 100.10元", ""},
        {"pure_fractional_floor_one_decimal", "53.05", UNIT_M, "53", "0", NULL, PREC_ONE, ROUND_FLOOR, SEP_SLASH,
         CALC_VALID, "100.0", "53.05M / 1:53 / 100.0元", ""},
        {"pure_integer_ceiling", "53.05", UNIT_M, "53", "0", NULL, PREC_INT, ROUND_CEILING, SEP_SPACE,
         CALC_VALID, "101", "53.05M 1:53 101元", ""},
        {"unit_k", "530", UNIT_K, "53", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "1.00", "530K | 1:53 | 1.00元", ""},
        {"unit_b", "1.06", UNIT_B, "53", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "2000.00", "1.06B | 1:53 | 2000.00元", ""},
        {"unit_none", "530000", UNIT_NONE, "53", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "1.00", "530000 | 1:53 | 1.00元", ""},
        {"with_extra_rmb_and_attrs", "53", UNIT_M, "53", "11", "红皮:蚀金玫瑰 刀皮:赤枭 保险:6格 体力:5级 负重:5级 A大子弹:10发(0.5元/发) 六套:3套(2元/套)",
         PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "111.00", "53M | 1:53 | 111.00元 | 红皮:蚀金玫瑰 刀皮:赤枭 保险:6格 体力:5级 负重:5级 A大子弹:10发(0.5元/发) 六套:3套(2元/套)",
         "纯币 ¥100.00 + 特殊物品 ¥11"},
        {"newline_separator", "53", UNIT_M, "53", "0", "红皮:无 刀皮:无 保险:6格 体力:5级 负重:5级",
         PREC_TWO, ROUND_HALF_UP, SEP_NEWLINE,
         CALC_VALID, "100.00", "53M\n1:53\n100.00元\n红皮:无 刀皮:无 保险:6格 体力:5级 负重:5级", ""},
        {"zero_rate_error", "53", UNIT_M, "0", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_ERROR, "", "", ""},
        {"incomplete_empty", "", UNIT_M, "53", "0", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_INCOMPLETE, "", "", ""},
        {"high_precision_huge_value", "999999999.123456", UNIT_B, "53.125", "1234.56", NULL, PREC_TWO, ROUND_HALF_UP, SEP_PIPE,
         CALC_VALID, "1882352940761.07", "999999999.123456B | 1:53.125 | 1882352940761.07元", "纯币 ¥1882352939526.51 + 特殊物品 ¥1234.56"}
    };

    int n = (int)(sizeof(cases) / sizeof(cases[0]));
    for (int i = 0; i < n; i++) {
        ExactDecimal extra;
        ed_parse(cases[i].extra, &extra);
        CalcResult res;
        havoc_calculate(cases[i].coin, cases[i].unit, cases[i].rate,
                        cases[i].attrs, &extra,
                        cases[i].prec, cases[i].rnd, cases[i].sep, &res);
        if (res.status != cases[i].expected_status) {
            fprintf(stderr, "FAIL [%s] status: expected %d, got %d\n", cases[i].id, cases[i].expected_status, res.status);
            g_failures++;
            continue;
        }
        if (res.status == CALC_VALID) {
            check_eq(cases[i].id, "rmb", res.rmb_formatted, cases[i].expected_rmb);
            check_eq(cases[i].id, "remark", res.remark, cases[i].expected_remark);
            check_eq(cases[i].id, "breakdown", res.breakdown, cases[i].expected_breakdown);
        }
    }

    /* 4. Verify FormatAttributesSummary parity */
    AdvancedAttrs attrs;
    memset(&attrs, 0, sizeof(attrs));
    attrs.has_red_skin = 1;
    attrs.red_mask = 1U << 0; /* 蚀金玫瑰 */
    attrs.has_knife_skin = 1;
    attrs.knife_mask = 1U << 0; /* 赤枭 */
    attrs.safe_slots = 6;
    attrs.stamina_level = 5;
    attrs.weight_level = 5;
    attrs.has_abig_ammo = 1; strcpy(attrs.abig_count, "10"); strcpy(attrs.abig_price, "0.5");
    attrs.has_tier6_armor = 1; strcpy(attrs.tier6_count, "3"); strcpy(attrs.tier6_price, "2");
    attrs.include_special_price = 1;

    char summary[512];
    havoc_format_attributes_summary(&attrs, summary, sizeof(summary));
    check_eq("attrs_summary", "summary", summary,
             "红皮:蚀金玫瑰 刀皮:赤枭 保险:6格 体力:5级 负重:5级 A大子弹:10发(0.5元/发) 六套:3套(2元/套)");

    if (g_failures == 0) {
        printf("ALL %d PURE-32BIT ZERO-CRT CORE PARITY TESTS + 40-SKIN CATALOG PASSED!\n", n + 2);
        return 0;
    }
    return 1;
}
