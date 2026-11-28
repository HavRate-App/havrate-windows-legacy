#ifndef HAVOC_CORE_H
#define HAVOC_CORE_H

#include <stddef.h>
#include <stdint.h>

/* Base 10000 (4 decimal digits per limb): 144 limbs = 576 decimal digits, pure 32-bit math (zero uint64_t div / zero libgcc) */
#define HAVOC_MAX_LIMBS 144
#define HAVOC_MAX_SKINS 16
#define HAVOC_MAX_HISTORY 100

typedef enum {
    UNIT_NONE = 0,
    UNIT_K = 1,
    UNIT_M = 2,
    UNIT_B = 3
} CoinUnit;

typedef enum {
    PREC_TWO = 0,
    PREC_ONE = 1,
    PREC_INT = 2
} AmountPrecision;

typedef enum {
    ROUND_HALF_UP = 0,
    ROUND_FLOOR = 1,
    ROUND_CEILING = 2
} AmountRounding;

typedef enum {
    SEP_PIPE = 0,
    SEP_SLASH = 1,
    SEP_SPACE = 2,
    SEP_NEWLINE = 3
} RemarkSeparator;

typedef enum {
    SKIN_RED = 0,
    SKIN_SPECIAL_GOLD = 1,
    SKIN_GOLD = 2,
    SKIN_KNIFE = 3
} SkinCategory;

typedef struct {
    const char *name;
    const char *subtitle;
} SkinCatalogItem;

typedef struct {
    uint32_t limbs[HAVOC_MAX_LIMBS]; /* base 10000, little-endian */
    int len;
} BigUInt;

typedef struct {
    BigUInt unscaled;
    int scale;
} ExactDecimal;

typedef enum {
    CALC_INCOMPLETE = 0,
    CALC_ERROR = 1,
    CALC_VALID = 2
} CalcStatus;

typedef struct {
    CalcStatus status;
    char error_msg[128];
    char rmb_formatted[128];
    char remark[1024];
    char breakdown[256];
} CalcResult;

typedef struct {
    int has_red_skin;
    uint32_t red_mask;
    int show_special_gold;
    int has_special_gold;
    uint32_t special_gold_mask;
    int show_gold;
    int has_gold;
    uint32_t gold_mask;
    int has_knife_skin;
    uint32_t knife_mask;

    int safe_slots;
    int has_trial_card;
    char trial_card_count[16];

    int stamina_level;
    int weight_level;
    int diving_level;    /* 0 = none, 1..3 */
    int decontam_level;  /* 0 = none, 1..3 */

    int has_abig_ammo;
    char abig_count[16];
    char abig_price[32];

    int has_tier6_armor;
    char tier6_count[16];
    char tier6_price[32];

    int has_red_ammo;
    char red_ammo_count[16];
    char red_ammo_price[32];

    int include_special_price;
} AdvancedAttrs;

/* Catalog accessors (exact 40-skin parity) */
const SkinCatalogItem *havoc_skin_catalog(SkinCategory cat, int *out_count);
const char *havoc_skin_cat_title(SkinCategory cat);
const char *havoc_unit_suffix(CoinUnit unit);
const char *havoc_unit_label(CoinUnit unit);
const char *havoc_sep_text(RemarkSeparator sep);
int havoc_precision_scale(AmountPrecision prec);

/* Input sanitization & auto-unit detection */
void havoc_sanitize_decimal(const char *in, char *out, size_t out_sz);
void havoc_sanitize_int(const char *in, int max_digits, char *out, size_t out_sz);
/* Returns 1 if a unit letter K/M/B was detected */
int havoc_parse_coin_input(const char *in, char *num_out, size_t num_sz, CoinUnit *detected_unit);

/* Exact decimal API */
void ed_zero(ExactDecimal *d);
int ed_is_positive(const ExactDecimal *d);
int ed_parse(const char *raw, ExactDecimal *out);
void ed_add(const ExactDecimal *a, const ExactDecimal *b, ExactDecimal *out);
void ed_mul(const ExactDecimal *a, const ExactDecimal *b, ExactDecimal *out);
void ed_clean_string(const ExactDecimal *d, char *out, size_t out_sz);
int ed_divide_and_format(const ExactDecimal *num, const ExactDecimal *den,
                         int scale, AmountRounding rounding,
                         char *out, size_t out_sz);

/* Calculator API */
void havoc_calc_special_subtotal(int enabled, const char *count_text, const char *price_text, ExactDecimal *out);
void havoc_calc_total_special_rmb(const AdvancedAttrs *attrs, ExactDecimal *out);
void havoc_format_attributes_summary(const AdvancedAttrs *attrs, char *out, size_t out_sz);

void havoc_calculate(const char *coin_text, CoinUnit coin_unit, const char *rate_text,
                     const char *attrs_summary, const ExactDecimal *extra_rmb,
                     AmountPrecision precision, AmountRounding rounding, RemarkSeparator sep,
                     CalcResult *out);

#endif
