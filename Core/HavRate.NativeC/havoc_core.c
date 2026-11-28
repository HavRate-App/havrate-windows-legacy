#include "havoc_core.h"
#include "win_crt.h"

/* Pure 32-bit base-10000 arithmetic: 9999 * 9999 + 9999 + 10000 < 2^32 (zero uint64_t / zero libgcc) */
#define BASE 10000U

static const SkinCatalogItem kRedSkins[] = {
    {"蚀金玫瑰", "红狼"},
    {"水墨云图", "骇爪"},
    {"维什戴尔", "骇爪 · 明日方舟联动"},
    {"凌霄戍卫", "威龙"},
    {"黑·天际线", "露娜 · 明日方舟联动"},
    {"午夜邮差", "蛊 · 明日方舟联动"},
    {"安魂", "牧羊人"},
    {"狂怒", "乌鲁鲁"},
    {"雷霆之息", "银翼"}
};

static const SkinCatalogItem kSpecialGoldSkins[] = {
    {"飞虎", "威龙"},
    {"铁面判官", "威龙"},
    {"蛟龙突击队", "威龙"},
    {"电锯惊魂", "红狼 · 联动"},
    {"送葬人·无题密令", "蜂医 · S5通行证/明日方舟联动"}
};

static const SkinCatalogItem kGoldSkins[] = {
    {"壮志凌云", "威龙 · S3通行证"},
    {"街头之王", "牧羊人 · S2通行证"},
    {"守夜人", "无名 · 彩六联动"},
    {"裸蛇", "无名 · 潜龙谍影联动"},
    {"医生", "蜂医 · 彩六联动"},
    {"不破誓约", "深蓝 · S6通行证"},
    {"盾峰", "深蓝 · 彩六联动"},
    {"金牌射手", "露娜 · S7通行证"},
    {"荒原猎手", "乌鲁鲁 · S8通行证"},
    {"未结卷宗", "银翼 · S9通行证"},
    {"西部往事", "疾风 · S10通行证"},
    {"骇客少女", "骇爪 · S11通行证"},
    {"沙漠孤星", "比特 · S12通行证"},
    {"不羁人生", "蛊"}
};

static const SkinCatalogItem kKnifeSkins[] = {
    {"赤枭", "S1"},
    {"怜悯", "S2"},
    {"影锋", "S3"},
    {"黑海", "S4"},
    {"北极星", "S5"},
    {"电锯", "S6 · 电锯惊魂联动"},
    {"信条", "S7"},
    {"暗星", "S8"},
    {"坠星者", "S9"},
    {"挽歌", "S10"},
    {"重塑", "S11"},
    {"黑伤", "S12 · 影之刃零联动"}
};

const SkinCatalogItem *havoc_skin_catalog(SkinCategory cat, int *out_count) {
    switch (cat) {
        case SKIN_RED:
            *out_count = (int)(sizeof(kRedSkins) / sizeof(kRedSkins[0]));
            return kRedSkins;
        case SKIN_SPECIAL_GOLD:
            *out_count = (int)(sizeof(kSpecialGoldSkins) / sizeof(kSpecialGoldSkins[0]));
            return kSpecialGoldSkins;
        case SKIN_GOLD:
            *out_count = (int)(sizeof(kGoldSkins) / sizeof(kGoldSkins[0]));
            return kGoldSkins;
        case SKIN_KNIFE:
            *out_count = (int)(sizeof(kKnifeSkins) / sizeof(kKnifeSkins[0]));
            return kKnifeSkins;
        default:
            *out_count = 0;
            return NULL;
    }
}

const char *havoc_skin_cat_title(SkinCategory cat) {
    switch (cat) {
        case SKIN_RED: return "选择红皮";
        case SKIN_SPECIAL_GOLD: return "选择特殊金皮";
        case SKIN_GOLD: return "选择金皮";
        case SKIN_KNIFE: return "选择刀皮";
        default: return "选择皮肤";
    }
}

const char *havoc_unit_suffix(CoinUnit unit) {
    switch (unit) {
        case UNIT_K: return "K";
        case UNIT_M: return "M";
        case UNIT_B: return "B";
        default: return "";
    }
}

const char *havoc_unit_label(CoinUnit unit) {
    switch (unit) {
        case UNIT_K: return "K(千)";
        case UNIT_M: return "M(百万)";
        case UNIT_B: return "B(十亿)";
        default: return "无";
    }
}

const char *havoc_sep_text(RemarkSeparator sep) {
    switch (sep) {
        case SEP_SLASH: return " / ";
        case SEP_SPACE: return " ";
        case SEP_NEWLINE: return "\r\n";
        default: return " | ";
    }
}

int havoc_precision_scale(AmountPrecision prec) {
    switch (prec) {
        case PREC_ONE: return 1;
        case PREC_INT: return 0;
        default: return 2;
    }
}

/* ==================== BigUInt (pure 32-bit, base 10000) ==================== */

static void bu_zero(BigUInt *a) {
    crt_memset(a, 0, sizeof(*a));
}

static void bu_trim(BigUInt *a) {
    while (a->len > 0 && a->limbs[a->len - 1] == 0) {
        a->len--;
    }
}

static int bu_is_zero(const BigUInt *a) {
    return a->len == 0;
}

static void bu_from_u32(BigUInt *a, uint32_t v) {
    bu_zero(a);
    while (v > 0 && a->len < HAVOC_MAX_LIMBS) {
        a->limbs[a->len++] = v % BASE;
        v /= BASE;
    }
}

static int bu_cmp(const BigUInt *a, const BigUInt *b) {
    if (a->len != b->len) return (a->len < b->len) ? -1 : 1;
    for (int i = a->len - 1; i >= 0; i--) {
        if (a->limbs[i] != b->limbs[i]) return (a->limbs[i] < b->limbs[i]) ? -1 : 1;
    }
    return 0;
}

static void bu_add_u32(BigUInt *a, uint32_t v) {
    uint32_t carry = v;
    for (int i = 0; i < a->len && carry > 0; i++) {
        uint32_t sum = a->limbs[i] + carry;
        a->limbs[i] = sum % BASE;
        carry = sum / BASE;
    }
    while (carry > 0 && a->len < HAVOC_MAX_LIMBS) {
        a->limbs[a->len++] = carry % BASE;
        carry /= BASE;
    }
}

static void bu_mul_small(BigUInt *a, uint32_t m) {
    /* Requires m <= 10000 so limb * m + carry < 2^32 */
    if (m == 0 || a->len == 0) {
        bu_zero(a);
        return;
    }
    uint32_t carry = 0;
    for (int i = 0; i < a->len; i++) {
        uint32_t prod = a->limbs[i] * m + carry;
        a->limbs[i] = prod % BASE;
        carry = prod / BASE;
    }
    while (carry > 0 && a->len < HAVOC_MAX_LIMBS) {
        a->limbs[a->len++] = carry % BASE;
        carry /= BASE;
    }
}

static void bu_div_small(BigUInt *a, uint32_t d) {
    /* Exact integer division by small d (e.g., 10) where (d-1)*BASE + 9999 < 2^32 */
    uint32_t rem = 0;
    for (int i = a->len - 1; i >= 0; i--) {
        uint32_t cur = rem * BASE + a->limbs[i];
        a->limbs[i] = cur / d;
        rem = cur % d;
    }
    bu_trim(a);
}

static void bu_mul_pow10(BigUInt *a, int n) {
    if (n <= 0 || a->len == 0) return;
    while (n >= 4) {
        if (a->len < HAVOC_MAX_LIMBS) {
            crt_memmove(&a->limbs[1], &a->limbs[0], (size_t)a->len * sizeof(uint32_t));
            a->limbs[0] = 0;
            a->len++;
        }
        n -= 4;
    }
    uint32_t p = 1;
    while (n-- > 0) p *= 10U;
    if (p > 1U) bu_mul_small(a, p);
}

static void bu_add(const BigUInt *a, const BigUInt *b, BigUInt *out) {
    BigUInt r;
    bu_zero(&r);
    int n = (a->len > b->len) ? a->len : b->len;
    uint32_t carry = 0;
    for (int i = 0; i < n && i < HAVOC_MAX_LIMBS; i++) {
        uint32_t s = carry;
        if (i < a->len) s += a->limbs[i];
        if (i < b->len) s += b->limbs[i];
        r.limbs[i] = s % BASE;
        carry = s / BASE;
        r.len = i + 1;
    }
    if (carry > 0 && r.len < HAVOC_MAX_LIMBS) {
        r.limbs[r.len++] = carry;
    }
    bu_trim(&r);
    *out = r;
}

static void bu_sub(const BigUInt *a, const BigUInt *b, BigUInt *out) {
    /* Assumes a >= b */
    BigUInt r = *a;
    int32_t borrow = 0;
    for (int i = 0; i < r.len; i++) {
        int32_t diff = (int32_t)r.limbs[i] - borrow - (i < b->len ? (int32_t)b->limbs[i] : 0);
        if (diff < 0) {
            diff += (int32_t)BASE;
            borrow = 1;
        } else {
            borrow = 0;
        }
        r.limbs[i] = (uint32_t)diff;
    }
    bu_trim(&r);
    *out = r;
}

static void bu_mul(const BigUInt *a, const BigUInt *b, BigUInt *out) {
    BigUInt r;
    bu_zero(&r);
    if (a->len == 0 || b->len == 0) {
        *out = r;
        return;
    }
    for (int i = 0; i < a->len; i++) {
        uint32_t carry = 0;
        for (int j = 0; j < b->len && (i + j) < HAVOC_MAX_LIMBS; j++) {
            uint32_t cur = r.limbs[i + j] + a->limbs[i] * b->limbs[j] + carry;
            r.limbs[i + j] = cur % BASE;
            carry = cur / BASE;
            if (i + j + 1 > r.len) r.len = i + j + 1;
        }
        int k = i + b->len;
        while (carry > 0 && k < HAVOC_MAX_LIMBS) {
            uint32_t cur = r.limbs[k] + carry;
            r.limbs[k] = cur % BASE;
            carry = cur / BASE;
            k++;
            if (k > r.len) r.len = k;
        }
    }
    bu_trim(&r);
    *out = r;
}

static void bu_to_string(const BigUInt *a, char *out, size_t out_sz) {
    if (out_sz == 0) return;
    if (a->len == 0) {
        crt_snprintf(out, out_sz, "0");
        return;
    }
    char buf[HAVOC_MAX_LIMBS * 4 + 16];
    int pos = crt_snprintf(buf, sizeof(buf), "%u", (unsigned int)a->limbs[a->len - 1]);
    for (int i = a->len - 2; i >= 0; i--) {
        pos += crt_snprintf(buf + pos, sizeof(buf) - (size_t)pos, "%04u", (unsigned int)a->limbs[i]);
    }
    crt_snprintf(out, out_sz, "%s", buf);
}

static void bu_divmod(const BigUInt *a, const BigUInt *b, BigUInt *q_out, BigUInt *rem_out) {
    char a_digits[HAVOC_MAX_LIMBS * 4 + 16];
    bu_to_string(a, a_digits, sizeof(a_digits));

    BigUInt q, rem;
    bu_zero(&q);
    bu_zero(&rem);

    for (const char *p = a_digits; *p; p++) {
        bu_mul_small(&rem, 10U);
        bu_add_u32(&rem, (uint32_t)(*p - '0'));
        uint32_t digit = 0;
        while (bu_cmp(&rem, b) >= 0) {
            bu_sub(&rem, b, &rem);
            digit++;
        }
        bu_mul_small(&q, 10U);
        if (digit > 0) bu_add_u32(&q, digit);
    }
    bu_trim(&q);
    bu_trim(&rem);
    if (q_out) *q_out = q;
    if (rem_out) *rem_out = rem;
}

/* ==================== ExactDecimal ==================== */

void ed_zero(ExactDecimal *d) {
    bu_zero(&d->unscaled);
    d->scale = 0;
}

static void ed_normalize(ExactDecimal *d) {
    bu_trim(&d->unscaled);
    if (bu_is_zero(&d->unscaled)) {
        d->scale = 0;
        return;
    }
    while (d->scale > 0 && (d->unscaled.limbs[0] % 10U == 0U)) {
        bu_div_small(&d->unscaled, 10U);
        d->scale--;
    }
}

int ed_is_positive(const ExactDecimal *d) {
    return !bu_is_zero(&d->unscaled);
}

int ed_parse(const char *raw, ExactDecimal *out) {
    ed_zero(out);
    if (!raw) return 0;
    while (*raw == ' ' || *raw == '\t') raw++;
    size_t len = crt_strlen(raw);
    while (len > 0 && (raw[len - 1] == ' ' || raw[len - 1] == '\t')) len--;
    if (len == 0) return 0;

    int seen_dot = 0;
    int seen_digit = 0;
    int scale = 0;
    BigUInt val;
    bu_zero(&val);

    for (size_t i = 0; i < len; i++) {
        char c = raw[i];
        if (c >= '0' && c <= '9') {
            seen_digit = 1;
            bu_mul_small(&val, 10U);
            bu_add_u32(&val, (uint32_t)(c - '0'));
            if (seen_dot) scale++;
        } else if (c == '.' && !seen_dot) {
            seen_dot = 1;
        } else {
            return 0;
        }
    }
    if (!seen_digit) return 0;
    out->unscaled = val;
    out->scale = scale;
    ed_normalize(out);
    return 1;
}

void ed_add(const ExactDecimal *a, const ExactDecimal *b, ExactDecimal *out) {
    ExactDecimal x = *a, y = *b;
    if (x.scale < y.scale) {
        bu_mul_pow10(&x.unscaled, y.scale - x.scale);
        x.scale = y.scale;
    } else if (y.scale < x.scale) {
        bu_mul_pow10(&y.unscaled, x.scale - y.scale);
        y.scale = x.scale;
    }
    bu_add(&x.unscaled, &y.unscaled, &out->unscaled);
    out->scale = x.scale;
    ed_normalize(out);
}

void ed_mul(const ExactDecimal *a, const ExactDecimal *b, ExactDecimal *out) {
    bu_mul(&a->unscaled, &b->unscaled, &out->unscaled);
    out->scale = a->scale + b->scale;
    ed_normalize(out);
}

static void format_scaled_bu(const BigUInt *unscaled, int scale, char *out, size_t out_sz) {
    char digits[HAVOC_MAX_LIMBS * 4 + 16];
    bu_to_string(unscaled, digits, sizeof(digits));
    if (scale <= 0) {
        crt_snprintf(out, out_sz, "%s", digits);
        return;
    }
    int dlen = (int)crt_strlen(digits);
    if (dlen <= scale) {
        char buf[HAVOC_MAX_LIMBS * 4 + 32];
        int p = crt_snprintf(buf, sizeof(buf), "0.");
        for (int i = 0; i < scale - dlen && p + 2 < (int)sizeof(buf); i++) buf[p++] = '0';
        crt_snprintf(buf + p, sizeof(buf) - (size_t)p, "%s", digits);
        crt_snprintf(out, out_sz, "%s", buf);
    } else {
        int int_len = dlen - scale;
        char buf[HAVOC_MAX_LIMBS * 4 + 32];
        crt_memcpy(buf, digits, (size_t)int_len);
        buf[int_len] = '.';
        crt_strcpy(buf + int_len + 1, digits + int_len);
        crt_snprintf(out, out_sz, "%s", buf);
    }
}

void ed_clean_string(const ExactDecimal *d, char *out, size_t out_sz) {
    ExactDecimal norm = *d;
    ed_normalize(&norm);
    format_scaled_bu(&norm.unscaled, norm.scale, out, out_sz);
}

int ed_divide_and_format(const ExactDecimal *num, const ExactDecimal *den,
                         int scale, AmountRounding rounding,
                         char *out, size_t out_sz) {
    if (bu_is_zero(&den->unscaled)) return 0;

    BigUInt n = num->unscaled;
    BigUInt d = den->unscaled;
    int pow_shift = den->scale + scale - num->scale;
    if (pow_shift > 0) {
        bu_mul_pow10(&n, pow_shift);
    } else if (pow_shift < 0) {
        bu_mul_pow10(&d, -pow_shift);
    }

    BigUInt q, rem;
    bu_divmod(&n, &d, &q, &rem);

    if (!bu_is_zero(&rem)) {
        if (rounding == ROUND_CEILING) {
            bu_add_u32(&q, 1U);
        } else if (rounding == ROUND_HALF_UP) {
            BigUInt twice_rem = rem;
            bu_mul_small(&twice_rem, 2U);
            if (bu_cmp(&twice_rem, &d) >= 0) {
                bu_add_u32(&q, 1U);
            }
        }
    }

    format_scaled_bu(&q, scale, out, out_sz);
    return 1;
}

/* ==================== Sanitization & Parsing ==================== */

void havoc_sanitize_decimal(const char *in, char *out, size_t out_sz) {
    if (!out || out_sz == 0) return;
    size_t pos = 0;
    int has_dot = 0;
    if (in) {
        for (const char *p = in; *p && pos + 1 < out_sz; p++) {
            if (*p >= '0' && *p <= '9') {
                out[pos++] = *p;
            } else if (*p == '.' && !has_dot) {
                has_dot = 1;
                out[pos++] = '.';
            }
        }
    }
    out[pos] = '\0';
}

void havoc_sanitize_int(const char *in, int max_digits, char *out, size_t out_sz) {
    if (!out || out_sz == 0) return;
    size_t pos = 0;
    if (in) {
        for (const char *p = in; *p && pos + 1 < out_sz && (int)pos < max_digits; p++) {
            if (*p >= '0' && *p <= '9') {
                out[pos++] = *p;
            }
        }
    }
    out[pos] = '\0';
}

int havoc_parse_coin_input(const char *in, char *num_out, size_t num_sz, CoinUnit *detected_unit) {
    size_t pos = 0;
    int has_dot = 0;
    int found_unit = 0;
    if (in) {
        for (const char *p = in; *p; p++) {
            if (*p >= '0' && *p <= '9') {
                if (pos + 1 < num_sz) num_out[pos++] = *p;
            } else if (*p == '.' && !has_dot) {
                has_dot = 1;
                if (pos + 1 < num_sz) num_out[pos++] = '.';
            } else if (*p == 'k' || *p == 'K') {
                found_unit = 1;
                if (detected_unit) *detected_unit = UNIT_K;
            } else if (*p == 'm' || *p == 'M') {
                found_unit = 1;
                if (detected_unit) *detected_unit = UNIT_M;
            } else if (*p == 'b' || *p == 'B') {
                found_unit = 1;
                if (detected_unit) *detected_unit = UNIT_B;
            }
        }
    }
    if (num_sz > 0) num_out[pos] = '\0';
    return found_unit;
}

/* ==================== Calculator & Attributes ==================== */

void havoc_calc_special_subtotal(int enabled, const char *count_text, const char *price_text, ExactDecimal *out) {
    ed_zero(out);
    if (!enabled || !count_text || !price_text) return;
    long count = crt_strtol10(count_text);
    if (count <= 0) return;
    ExactDecimal price;
    if (!ed_parse(price_text, &price) || !ed_is_positive(&price)) return;
    ExactDecimal cnt_dec;
    ed_zero(&cnt_dec);
    bu_from_u32(&cnt_dec.unscaled, (uint32_t)count);
    ed_mul(&price, &cnt_dec, out);
}

void havoc_calc_total_special_rmb(const AdvancedAttrs *attrs, ExactDecimal *out) {
    ed_zero(out);
    if (!attrs) return;
    ExactDecimal s1, s2, s3, tmp;
    havoc_calc_special_subtotal(attrs->has_abig_ammo, attrs->abig_count, attrs->abig_price, &s1);
    havoc_calc_special_subtotal(attrs->has_tier6_armor, attrs->tier6_count, attrs->tier6_price, &s2);
    havoc_calc_special_subtotal(attrs->has_red_ammo, attrs->red_ammo_count, attrs->red_ammo_price, &s3);
    ed_add(&s1, &s2, &tmp);
    ed_add(&tmp, &s3, out);
}

static void append_str(char *buf, size_t sz, const char *s) {
    size_t cur = crt_strlen(buf);
    if (cur + 1 < sz) {
        crt_snprintf(buf + cur, sz - cur, "%s", s);
    }
}

static void append_skin_part(char *buf, size_t sz, const char *label, int has_skin,
                             SkinCategory cat, uint32_t mask, int emit_when_off) {
    if (!has_skin) {
        if (!emit_when_off) return;
        if (buf[0] != '\0') append_str(buf, sz, " ");
        append_str(buf, sz, label);
        append_str(buf, sz, ":无");
        return;
    }
    if (buf[0] != '\0') append_str(buf, sz, " ");
    append_str(buf, sz, label);
    append_str(buf, sz, ":");

    int count = 0;
    const SkinCatalogItem *items = havoc_skin_catalog(cat, &count);
    int any = 0;
    for (int i = 0; i < count; i++) {
        if (mask & (1U << i)) {
            if (any) append_str(buf, sz, "/");
            append_str(buf, sz, items[i].name);
            any = 1;
        }
    }
    if (!any) append_str(buf, sz, "有");
}

static void append_qty_part(char *buf, size_t sz, const char *label, int enabled,
                            const char *count_text, const char *unit_suffix,
                            const char *price_text, int include_price) {
    if (!enabled) return;
    if (buf[0] != '\0') append_str(buf, sz, " ");
    append_str(buf, sz, label);
    append_str(buf, sz, ":");

    long cnt = (count_text && count_text[0]) ? crt_strtol10(count_text) : 0;
    if (cnt > 0) {
        char num[32];
        crt_snprintf(num, sizeof(num), "%ld%s", cnt, unit_suffix);
        append_str(buf, sz, num);
    } else {
        append_str(buf, sz, "有");
    }

    if (include_price && price_text && price_text[0]) {
        ExactDecimal p;
        if (ed_parse(price_text, &p) && ed_is_positive(&p)) {
            char pstr[64], tail[96];
            ed_clean_string(&p, pstr, sizeof(pstr));
            crt_snprintf(tail, sizeof(tail), "(%s元/%s)", pstr, unit_suffix);
            append_str(buf, sz, tail);
        }
    }
}

void havoc_format_attributes_summary(const AdvancedAttrs *attrs, char *out, size_t out_sz) {
    if (!out || out_sz == 0) return;
    out[0] = '\0';
    if (!attrs) return;

    append_skin_part(out, out_sz, "红皮", attrs->has_red_skin, SKIN_RED, attrs->red_mask, 1);
    if (attrs->show_special_gold) {
        append_skin_part(out, out_sz, "特殊金皮", attrs->has_special_gold, SKIN_SPECIAL_GOLD, attrs->special_gold_mask, 0);
    }
    if (attrs->show_gold) {
        append_skin_part(out, out_sz, "金皮", attrs->has_gold, SKIN_GOLD, attrs->gold_mask, 0);
    }
    append_skin_part(out, out_sz, "刀皮", attrs->has_knife_skin, SKIN_KNIFE, attrs->knife_mask, 1);

    char tmp[64];
    crt_snprintf(tmp, sizeof(tmp), " 保险:%d格", attrs->safe_slots);
    append_str(out, out_sz, tmp);

    append_qty_part(out, out_sz, "9格体验卡", attrs->has_trial_card, attrs->trial_card_count, "张", NULL, 0);

    crt_snprintf(tmp, sizeof(tmp), " 体力:%d级 负重:%d级", attrs->stamina_level, attrs->weight_level);
    append_str(out, out_sz, tmp);

    if (attrs->diving_level > 0) {
        crt_snprintf(tmp, sizeof(tmp), " 潜水中心:%d级", attrs->diving_level);
        append_str(out, out_sz, tmp);
    }
    if (attrs->decontam_level > 0) {
        crt_snprintf(tmp, sizeof(tmp), " 洗消舱:%d级", attrs->decontam_level);
        append_str(out, out_sz, tmp);
    }

    append_qty_part(out, out_sz, "A大子弹", attrs->has_abig_ammo, attrs->abig_count, "发",
                    attrs->abig_price, attrs->include_special_price);
    append_qty_part(out, out_sz, "六套", attrs->has_tier6_armor, attrs->tier6_count, "套",
                    attrs->tier6_price, attrs->include_special_price);
    append_qty_part(out, out_sz, "红弹", attrs->has_red_ammo, attrs->red_ammo_count, "组",
                    attrs->red_ammo_price, attrs->include_special_price);
}

static void get_unit_to_wan_mult(CoinUnit unit, ExactDecimal *out) {
    ed_zero(out);
    switch (unit) {
        case UNIT_NONE: bu_from_u32(&out->unscaled, 1U); out->scale = 4; break;
        case UNIT_K:    bu_from_u32(&out->unscaled, 1U); out->scale = 1; break;
        case UNIT_B:    bu_from_u32(&out->unscaled, 100000U); out->scale = 0; break;
        default:        bu_from_u32(&out->unscaled, 100U); out->scale = 0; break;
    }
}

void havoc_calculate(const char *coin_text, CoinUnit coin_unit, const char *rate_text,
                     const char *attrs_summary, const ExactDecimal *extra_rmb,
                     AmountPrecision precision, AmountRounding rounding, RemarkSeparator sep,
                     CalcResult *out) {
    crt_memset(out, 0, sizeof(*out));
    if (!coin_text || !rate_text) {
        out->status = CALC_INCOMPLETE;
        return;
    }
    while (*coin_text == ' ') coin_text++;
    while (*rate_text == ' ') rate_text++;
    if (coin_text[0] == '\0' || rate_text[0] == '\0') {
        out->status = CALC_INCOMPLETE;
        return;
    }

    ExactDecimal coins_in, rate;
    if (!ed_parse(coin_text, &coins_in)) {
        out->status = CALC_ERROR;
        crt_snprintf(out->error_msg, sizeof(out->error_msg), "请输入有效的哈夫币数量");
        return;
    }
    if (!ed_parse(rate_text, &rate)) {
        out->status = CALC_ERROR;
        crt_snprintf(out->error_msg, sizeof(out->error_msg), "请输入有效的比例");
        return;
    }
    if (!ed_is_positive(&rate)) {
        out->status = CALC_ERROR;
        crt_snprintf(out->error_msg, sizeof(out->error_msg), "比例必须大于 0");
        return;
    }

    ExactDecimal mult, coins_wan, total_num;
    get_unit_to_wan_mult(coin_unit, &mult);
    ed_mul(&coins_in, &mult, &coins_wan);

    int has_extra = (extra_rmb != NULL && ed_is_positive(extra_rmb));
    if (has_extra) {
        ExactDecimal extra_num;
        ed_mul(&rate, extra_rmb, &extra_num);
        ed_add(&coins_wan, &extra_num, &total_num);
    } else {
        total_num = coins_wan;
    }

    int scale = havoc_precision_scale(precision);
    if (!ed_divide_and_format(&total_num, &rate, scale, rounding, out->rmb_formatted, sizeof(out->rmb_formatted))) {
        out->status = CALC_ERROR;
        crt_snprintf(out->error_msg, sizeof(out->error_msg), "数值超出计算范围");
        return;
    }

    if (has_extra) {
        char coin_only[128], extra_str[64];
        ed_divide_and_format(&coins_wan, &rate, scale, rounding, coin_only, sizeof(coin_only));
        ed_clean_string(extra_rmb, extra_str, sizeof(extra_str));
        crt_snprintf(out->breakdown, sizeof(out->breakdown), "纯币 ¥%s + 特殊物品 ¥%s", coin_only, extra_str);
    }

    char clean_coin[128], clean_rate[128];
    ed_clean_string(&coins_in, clean_coin, sizeof(clean_coin));
    ed_clean_string(&rate, clean_rate, sizeof(clean_rate));

    const char *s = (sep == SEP_NEWLINE) ? "\n" : havoc_sep_text(sep);
    if (attrs_summary && attrs_summary[0] != '\0') {
        crt_snprintf(out->remark, sizeof(out->remark), "%s%s%s1:%s%s%s元%s%s",
                     clean_coin, havoc_unit_suffix(coin_unit), s,
                     clean_rate, s, out->rmb_formatted, s, attrs_summary);
    } else {
        crt_snprintf(out->remark, sizeof(out->remark), "%s%s%s1:%s%s%s元",
                     clean_coin, havoc_unit_suffix(coin_unit), s,
                     clean_rate, s, out->rmb_formatted);
    }

    out->status = CALC_VALID;
}
