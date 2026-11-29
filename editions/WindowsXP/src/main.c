#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <commctrl.h>

#include "havoc_core.h"
#include "win_crt.h"
#include "resource.h"

/*
 * HavRate — Windows XP Luna Edition
 * Pure C99 Win32 + ComCtl32 v6 Visual Styles (Zero .NET / Zero msvcrt.dll / Zero libgcc).
 * Boots natively on a bare fresh 2001 Windows XP RTM / SP1 / SP2 / SP3 installation
 * as well as Windows Vista / 7 / 8 / 10 / 11 with zero external runtime downloads.
 */

#define APP_CLASS_NAME  L"HavRateWinXPLunaWnd"
#define PAGE_CLASS_NAME L"HavRateWinXPLunaPage"
#define SKIN_CLASS_NAME L"HavRateWinXPSkinDlg"
#define TIMER_STATUS_ID 9001

/* Authentic Windows XP Luna Blue Color Palette */
#define CLR_LUNA_CANVAS     RGB(236, 233, 216)  /* #ECE9D8 Luna Beige */
#define CLR_LUNA_WHITE      RGB(255, 255, 255)  /* #FFFFFF */
#define CLR_LUNA_BORDER     RGB(127, 157, 185)  /* #7F9DB9 Luna Steel Blue */
#define CLR_LUNA_BLUE_TITLE RGB(0, 70, 213)     /* #0046D5 Luna Section Blue */
#define CLR_LUNA_NAVY       RGB(0, 60, 116)     /* #003C74 Luna Deep Navy */
#define CLR_LUNA_LINK       RGB(33, 93, 198)    /* #215DC6 Explorer Task Link */
#define CLR_LUNA_LINK_HOV   RGB(66, 142, 255)   /* #428EFF Explorer Link Hover */
#define CLR_LUNA_ORANGE     RGB(249, 177, 25)   /* #F9B119 Luna Warm Orange */
#define CLR_LUNA_CARD_BG    RGB(214, 223, 247)  /* #D6DFF7 Explorer Card Body */
#define CLR_LUNA_TEXT       RGB(20, 24, 32)     /* Dark readable text */
#define CLR_LUNA_MUTED      RGB(92, 98, 112)    /* Secondary muted text */
#define CLR_LUNA_DANGER     RGB(196, 43, 28)    /* Validation error red */
#define CLR_LUNA_GREEN      RGB(46, 125, 50)    /* Subtotal accent green */

#define TOOLBAR_H           34
#define SIDEBAR_W           188
#define STATUS_H            24
#define WIN_CLIENT_W        836
#define WIN_CLIENT_H        568

typedef struct {
    char timestamp[32];
    char rmb[64];
    char remark[512];
} HistoryItem;

typedef struct {
    int start_page; /* 0 = Pure, 1 = Advanced */
    CoinUnit default_unit;
    char default_rate[32];
    char default_abig_price[32];
    char default_tier6_price[32];
    char default_redammo_price[32];
    AmountPrecision precision;
    AmountRounding rounding;
    RemarkSeparator separator;
    int include_special_price;
    int auto_save_history;
    int history_limit;

    /* Lab */
    int auto_detect_unit;
    int show_special_gold;
    int show_gold;

    /* Pure state */
    char pure_coin[64];
    CoinUnit pure_unit;
    char pure_rate[32];

    /* Advanced state */
    char adv_coin[64];
    CoinUnit adv_unit;
    char adv_rate[32];
    AdvancedAttrs attrs;

    /* History */
    HistoryItem history[HAVOC_MAX_HISTORY];
    int history_count;
} AppState;

typedef struct {
    RECT rc;
    int cmd_id;
    int page_idx; /* >=0 for nav item, -1 for action link */
    const char *label;
} TaskLink;

static AppState g_state;
static HistoryItem g_histScratch[HAVOC_MAX_HISTORY];
static HINSTANCE g_hInst = NULL;
static HWND g_hwndMain = NULL;
static HWND g_hwndStatus = NULL;
static HWND g_pages[5] = {NULL, NULL, NULL, NULL, NULL};

static HFONT g_fontUi = NULL;
static HFONT g_fontBold = NULL;
static HFONT g_fontUnderline = NULL;
static HFONT g_fontTitle = NULL;
static HFONT g_fontBigRmb = NULL;

static HBRUSH g_brCanvas = NULL;
static HBRUSH g_brWhite = NULL;

static int g_currentPage = 0;
static int g_hoverLink = -1;
static int g_syncing = 0;
static int g_topmost = 0;
static WCHAR g_iniPath[MAX_PATH] = {0};
static char g_pureRmbCache[64] = {0};
static char g_advRmbCache[64] = {0};

static TaskLink g_taskLinks[10];
static int g_taskLinkCount = 0;

/* Filtered history indices currently displayed in IDC_HIST_LIST */
static int g_histMap[HAVOC_MAX_HISTORY];
static int g_histMapCount = 0;

/* Modal skin picker state */
static SkinCategory g_skinCat = SKIN_RED;
static int g_skinVisibleIdx[HAVOC_MAX_SKINS];
static int g_skinVisibleCount = 0;
static int g_skinModalDone = 0;

/* ==================== UTF-8 <-> UTF-16 & Control Helpers ==================== */

static void u8_to_w(const char *u8, WCHAR *out, int out_cap) {
    if (!out || out_cap <= 0) return;
    if (!u8 || !u8[0]) {
        out[0] = L'\0';
        return;
    }
    crt_utf8_to_utf16(u8, (uint16_t *)out, out_cap);
}

static void w_to_u8(const WCHAR *w, char *out, int out_cap) {
    if (!out || out_cap <= 0) return;
    if (!w || !w[0]) {
        out[0] = '\0';
        return;
    }
    crt_utf16_to_utf8((const uint16_t *)w, out, out_cap);
}

static void set_ctrl_text(HWND parent, int id, const char *u8) {
    WCHAR buf[2048];
    u8_to_w(u8, buf, 2048);
    SetDlgItemTextW(parent, id, buf);
}

static void set_ctrl_multiline(HWND parent, int id, const char *u8) {
    char crlf[2048];
    size_t j = 0;
    if (u8) {
        for (size_t i = 0; u8[i] && j + 2 < sizeof(crlf); i++) {
            if (u8[i] == '\n' && (i == 0 || u8[i - 1] != '\r')) {
                crlf[j++] = '\r';
            }
            crlf[j++] = u8[i];
        }
    }
    crlf[j] = '\0';
    set_ctrl_text(parent, id, crlf);
}

static void get_ctrl_text(HWND parent, int id, char *out, int out_cap) {
    WCHAR buf[1024];
    GetDlgItemTextW(parent, id, buf, 1024);
    w_to_u8(buf, out, out_cap);
}

static void set_font(HWND hwnd, HFONT font) {
    SendMessageW(hwnd, WM_SETFONT, (WPARAM)font, TRUE);
}

static HWND make_ctrl(HWND parent, const char *cls_ascii, const char *text_u8,
                      DWORD style, DWORD exStyle, int x, int y, int w, int h, int id) {
    WCHAR wcls[64], wtext[512];
    u8_to_w(cls_ascii, wcls, 64);
    u8_to_w(text_u8 ? text_u8 : "", wtext, 512);
    HWND hw = CreateWindowExW(exStyle, wcls, wtext, style | WS_CHILD | WS_VISIBLE,
                              x, y, w, h, parent, (HMENU)(INT_PTR)id, g_hInst, NULL);
    if (hw && g_fontUi) set_font(hw, g_fontUi);
    return hw;
}

static void combo_add(HWND cb, const char *u8) {
    WCHAR w[256];
    u8_to_w(u8, w, 256);
    SendMessageW(cb, CB_ADDSTRING, 0, (LPARAM)w);
}

static void show_status(const char *msg_u8, int temporary) {
    if (!g_hwndStatus) return;
    WCHAR w[512];
    u8_to_w(msg_u8, w, 512);
    SendMessageW(g_hwndStatus, SB_SETTEXTW, 0, (LPARAM)w);
    if (temporary) {
        KillTimer(g_hwndMain, TIMER_STATUS_ID);
        SetTimer(g_hwndMain, TIMER_STATUS_ID, 2600, NULL);
    }
}

static int copy_to_clipboard(const char *u8) {
    if (!u8) return 0;
    WCHAR tmp[2048];
    int wlen = crt_utf8_to_utf16(u8, (uint16_t *)tmp, 2048);
    if (wlen <= 0) return 0;
    if (!OpenClipboard(g_hwndMain)) return 0;
    EmptyClipboard();
    HGLOBAL hMem = GlobalAlloc(GMEM_MOVEABLE, (size_t)wlen * sizeof(WCHAR));
    if (hMem) {
        WCHAR *ptr = (WCHAR *)GlobalLock(hMem);
        if (ptr) {
            crt_memcpy(ptr, tmp, (size_t)wlen * sizeof(WCHAR));
            GlobalUnlock(hMem);
            SetClipboardData(CF_UNICODETEXT, hMem);
        } else {
            GlobalFree(hMem);
        }
    }
    CloseClipboard();
    return 1;
}

/* ==================== GDI Gradient & Luna Chrome Drawing ==================== */

static void fill_grad_h(HDC hdc, const RECT *rc, COLORREF c1, COLORREF c2) {
    int w = rc->right - rc->left;
    if (w <= 0) return;
    int steps = (w > 96) ? 96 : w;
    int r1 = (int)(c1 & 0xFF), g1 = (int)((c1 >> 8) & 0xFF), b1 = (int)((c1 >> 16) & 0xFF);
    int r2 = (int)(c2 & 0xFF), g2 = (int)((c2 >> 8) & 0xFF), b2 = (int)((c2 >> 16) & 0xFF);
    for (int i = 0; i < steps; i++) {
        int x0 = rc->left + (w * i) / steps;
        int x1 = rc->left + (w * (i + 1)) / steps;
        int r = r1 + ((r2 - r1) * i) / steps;
        int g = g1 + ((g2 - g1) * i) / steps;
        int b = b1 + ((b2 - b1) * i) / steps;
        HBRUSH br = CreateSolidBrush(RGB(r, g, b));
        RECT s = {x0, rc->top, x1, rc->bottom};
        FillRect(hdc, &s, br);
        DeleteObject(br);
    }
}

static void fill_grad_v(HDC hdc, const RECT *rc, COLORREF c1, COLORREF c2) {
    int h = rc->bottom - rc->top;
    if (h <= 0) return;
    int steps = (h > 80) ? 80 : h;
    int r1 = (int)(c1 & 0xFF), g1 = (int)((c1 >> 8) & 0xFF), b1 = (int)((c1 >> 16) & 0xFF);
    int r2 = (int)(c2 & 0xFF), g2 = (int)((c2 >> 8) & 0xFF), b2 = (int)((c2 >> 16) & 0xFF);
    for (int i = 0; i < steps; i++) {
        int y0 = rc->top + (h * i) / steps;
        int y1 = rc->top + (h * (i + 1)) / steps;
        int r = r1 + ((r2 - r1) * i) / steps;
        int g = g1 + ((g2 - g1) * i) / steps;
        int b = b1 + ((b2 - b1) * i) / steps;
        HBRUSH br = CreateSolidBrush(RGB(r, g, b));
        RECT s = {rc->left, y0, rc->right, y1};
        FillRect(hdc, &s, br);
        DeleteObject(br);
    }
}

static void draw_luna_owner_button(const DRAWITEMSTRUCT *dis, int is_header_btn, int active_highlight) {
    HDC hdc = dis->hDC;
    RECT rc = dis->rcItem;
    int pressed = (dis->itemState & ODS_SELECTED) ? 1 : 0;
    int disabled = (dis->itemState & ODS_DISABLED) ? 1 : 0;
    int focused = (dis->itemState & ODS_FOCUS) ? 1 : 0;

    if (is_header_btn) {
        /* Compact Windows XP Luna Rebar / Toolbar Button */
        COLORREF top = active_highlight ? RGB(255, 224, 130) : (pressed ? RGB(210, 222, 240) : RGB(255, 255, 252));
        COLORREF bot = active_highlight ? RGB(246, 182, 54) : (pressed ? RGB(234, 240, 248) : RGB(226, 223, 208));
        COLORREF border = active_highlight ? RGB(196, 128, 16) : (pressed ? CLR_LUNA_LINK : RGB(154, 164, 178));
        RECT inner = {rc.left + 1, rc.top + 1, rc.right - 1, rc.bottom - 1};
        fill_grad_v(hdc, &inner, top, bot);
        HPEN pen = CreatePen(PS_SOLID, 1, border);
        HPEN oldP = (HPEN)SelectObject(hdc, pen);
        MoveToEx(hdc, rc.left + 1, rc.top, NULL); LineTo(hdc, rc.right - 1, rc.top);
        MoveToEx(hdc, rc.left + 1, rc.bottom - 1, NULL); LineTo(hdc, rc.right - 1, rc.bottom - 1);
        MoveToEx(hdc, rc.left, rc.top + 1, NULL); LineTo(hdc, rc.left, rc.bottom - 1);
        MoveToEx(hdc, rc.right - 1, rc.top + 1, NULL); LineTo(hdc, rc.right - 1, rc.bottom - 1);
        SelectObject(hdc, oldP);
        DeleteObject(pen);

        WCHAR text[64];
        GetWindowTextW(dis->hwndItem, text, 64);
        SetBkMode(hdc, TRANSPARENT);
        SetTextColor(hdc, active_highlight ? RGB(74, 40, 0) : CLR_LUNA_NAVY);
        HFONT oldF = (HFONT)SelectObject(hdc, active_highlight ? g_fontBold : g_fontUi);
        if (pressed) OffsetRect(&rc, 1, 1);
        DrawTextW(hdc, text, -1, &rc, DT_CENTER | DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX);
        SelectObject(hdc, oldF);
        return;
    }

    /* Classic Windows XP Luna Glossy Push Button with Warm Orange Accent Ring */
    RECT inner = {rc.left + 1, rc.top + 1, rc.right - 1, rc.bottom - 1};
    if (disabled) {
        HBRUSH br = CreateSolidBrush(RGB(245, 244, 234));
        FillRect(hdc, &inner, br);
        DeleteObject(br);
    } else if (pressed) {
        fill_grad_v(hdc, &inner, RGB(222, 228, 240), RGB(242, 244, 249));
    } else {
        fill_grad_v(hdc, &inner, RGB(255, 255, 255), RGB(226, 224, 211));
    }

    /* Inner warm Luna orange ring on active primary button */
    if (!disabled && (active_highlight || focused)) {
        HPEN penOrg = CreatePen(PS_SOLID, 1, pressed ? RGB(105, 148, 216) : CLR_LUNA_ORANGE);
        HPEN oldP = (HPEN)SelectObject(hdc, penOrg);
        RECT ring = {rc.left + 1, rc.top + 1, rc.right - 1, rc.bottom - 1};
        MoveToEx(hdc, ring.left + 1, ring.top, NULL); LineTo(hdc, ring.right - 1, ring.top);
        MoveToEx(hdc, ring.left + 1, ring.bottom - 1, NULL); LineTo(hdc, ring.right - 1, ring.bottom - 1);
        MoveToEx(hdc, ring.left, ring.top + 1, NULL); LineTo(hdc, ring.left, ring.bottom - 1);
        MoveToEx(hdc, ring.right - 1, ring.top + 1, NULL); LineTo(hdc, ring.right - 1, ring.bottom - 1);
        SelectObject(hdc, oldP);
        DeleteObject(penOrg);
    }

    /* Outer Luna Navy border */
    HPEN penBorder = CreatePen(PS_SOLID, 1, disabled ? RGB(180, 178, 166) : CLR_LUNA_NAVY);
    HPEN oldPen = (HPEN)SelectObject(hdc, penBorder);
    MoveToEx(hdc, rc.left + 2, rc.top, NULL); LineTo(hdc, rc.right - 2, rc.top);
    MoveToEx(hdc, rc.left + 2, rc.bottom - 1, NULL); LineTo(hdc, rc.right - 2, rc.bottom - 1);
    MoveToEx(hdc, rc.left, rc.top + 2, NULL); LineTo(hdc, rc.left, rc.bottom - 2);
    MoveToEx(hdc, rc.right - 1, rc.top + 2, NULL); LineTo(hdc, rc.right - 1, rc.bottom - 2);
    SelectObject(hdc, oldPen);
    DeleteObject(penBorder);

    WCHAR text[64];
    GetWindowTextW(dis->hwndItem, text, 64);
    SetBkMode(hdc, TRANSPARENT);
    SetTextColor(hdc, disabled ? RGB(145, 142, 130) : (active_highlight ? CLR_LUNA_NAVY : CLR_LUNA_TEXT));
    HFONT oldF = (HFONT)SelectObject(hdc, active_highlight ? g_fontBold : g_fontUi);
    if (pressed) OffsetRect(&rc, 1, 1);
    DrawTextW(hdc, text, -1, &rc, DT_CENTER | DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX);
    SelectObject(hdc, oldF);
}

/* ==================== INI Persistence ==================== */

static void init_ini_path(void) {
    WCHAR exePath[MAX_PATH];
    DWORD len = GetModuleFileNameW(NULL, exePath, MAX_PATH);
    if (len > 0 && len < MAX_PATH) {
        WCHAR *slash = crt_wcsrchr(exePath, L'\\');
        if (slash) {
            slash[1] = 0;
            WCHAR candidate[MAX_PATH];
            crt_wcsncpy(candidate, exePath, MAX_PATH - 1);
            candidate[MAX_PATH - 1] = 0;
            crt_wcsncat(candidate, L"havrate-winxp.ini", MAX_PATH - crt_wcslen(candidate) - 1);
            HANDLE hf = CreateFileW(candidate, GENERIC_WRITE, FILE_SHARE_READ, NULL,
                                    OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
            if (hf != INVALID_HANDLE_VALUE) {
                CloseHandle(hf);
                crt_wcsncpy(g_iniPath, candidate, MAX_PATH - 1);
                return;
            }
        }
    }
    WCHAR appData[MAX_PATH];
    if (GetEnvironmentVariableW(L"APPDATA", appData, MAX_PATH) > 0) {
        WCHAR dir[MAX_PATH];
        crt_wcsncpy(dir, appData, MAX_PATH - 1);
        dir[MAX_PATH - 1] = 0;
        crt_wcsncat(dir, L"\\HavRate", MAX_PATH - crt_wcslen(dir) - 1);
        CreateDirectoryW(dir, NULL);
        crt_wcsncpy(g_iniPath, dir, MAX_PATH - 1);
        crt_wcsncat(g_iniPath, L"\\havrate-winxp.ini", MAX_PATH - crt_wcslen(g_iniPath) - 1);
    } else {
        crt_wcscpy(g_iniPath, L"havrate-winxp.ini");
    }
}

static void ini_write_str(const char *sec, const char *key, const char *val) {
    WCHAR wsec[64], wkey[64], wval[1024];
    u8_to_w(sec, wsec, 64);
    u8_to_w(key, wkey, 64);
    u8_to_w(val ? val : "", wval, 1024);
    WritePrivateProfileStringW(wsec, wkey, wval, g_iniPath);
}

static void ini_write_int(const char *sec, const char *key, int v) {
    char buf[32];
    crt_snprintf(buf, sizeof(buf), "%d", v);
    ini_write_str(sec, key, buf);
}

static void ini_read_str(const char *sec, const char *key, const char *def_val, char *out, int cap) {
    WCHAR wsec[64], wkey[64], wdef[256], wbuf[1024];
    u8_to_w(sec, wsec, 64);
    u8_to_w(key, wkey, 64);
    u8_to_w(def_val ? def_val : "", wdef, 256);
    GetPrivateProfileStringW(wsec, wkey, wdef, wbuf, 1024, g_iniPath);
    w_to_u8(wbuf, out, cap);
}

static int ini_read_int(const char *sec, const char *key, int def_val) {
    WCHAR wsec[64], wkey[64];
    u8_to_w(sec, wsec, 64);
    u8_to_w(key, wkey, 64);
    return (int)GetPrivateProfileIntW(wsec, wkey, def_val, g_iniPath);
}

/* ==================== State Management ==================== */

static void init_default_settings(int preserve_lab) {
    int lab_auto = g_state.auto_detect_unit;
    int lab_sg = g_state.show_special_gold;
    int lab_g = g_state.show_gold;

    g_state.start_page = 0;
    g_state.default_unit = UNIT_M;
    g_state.default_rate[0] = '\0';
    crt_strcpy(g_state.default_abig_price, "0.5");
    crt_strcpy(g_state.default_tier6_price, "2");
    g_state.default_redammo_price[0] = '\0';
    g_state.precision = PREC_TWO;
    g_state.rounding = ROUND_HALF_UP;
    g_state.separator = SEP_PIPE;
    g_state.include_special_price = 1;
    g_state.auto_save_history = 1;
    g_state.history_limit = 50;

    if (preserve_lab) {
        g_state.auto_detect_unit = lab_auto;
        g_state.show_special_gold = lab_sg;
        g_state.show_gold = lab_g;
    } else {
        g_state.auto_detect_unit = 0;
        g_state.show_special_gold = 0;
        g_state.show_gold = 0;
    }
}

static void reset_pure_state(void) {
    g_state.pure_coin[0] = '\0';
    g_state.pure_unit = g_state.default_unit;
    crt_snprintf(g_state.pure_rate, sizeof(g_state.pure_rate), "%s", g_state.default_rate);
}

static void reset_adv_state(void) {
    g_state.adv_coin[0] = '\0';
    g_state.adv_unit = g_state.default_unit;
    crt_snprintf(g_state.adv_rate, sizeof(g_state.adv_rate), "%s", g_state.default_rate);
    crt_memset(&g_state.attrs, 0, sizeof(g_state.attrs));
    g_state.attrs.safe_slots = 6;
    g_state.attrs.stamina_level = 5;
    g_state.attrs.weight_level = 5;
    crt_snprintf(g_state.attrs.abig_price, sizeof(g_state.attrs.abig_price), "%s", g_state.default_abig_price);
    crt_snprintf(g_state.attrs.tier6_price, sizeof(g_state.attrs.tier6_price), "%s", g_state.default_tier6_price);
    crt_snprintf(g_state.attrs.red_ammo_price, sizeof(g_state.attrs.red_ammo_price), "%s", g_state.default_redammo_price);
    g_state.attrs.show_special_gold = g_state.show_special_gold;
    g_state.attrs.show_gold = g_state.show_gold;
    g_state.attrs.include_special_price = g_state.include_special_price;
}

static void save_settings(void) {
    ini_write_int("Settings", "StartPage", g_state.start_page);
    ini_write_int("Settings", "DefaultUnit", (int)g_state.default_unit);
    ini_write_str("Settings", "DefaultRate", g_state.default_rate);
    ini_write_str("Settings", "DefaultABigPrice", g_state.default_abig_price);
    ini_write_str("Settings", "DefaultTier6Price", g_state.default_tier6_price);
    ini_write_str("Settings", "DefaultRedAmmoPrice", g_state.default_redammo_price);
    ini_write_int("Settings", "Precision", (int)g_state.precision);
    ini_write_int("Settings", "Rounding", (int)g_state.rounding);
    ini_write_int("Settings", "Separator", (int)g_state.separator);
    ini_write_int("Settings", "IncludeSpecialPrice", g_state.include_special_price);
    ini_write_int("Settings", "AutoSaveHistory", g_state.auto_save_history);
    ini_write_int("Settings", "HistoryLimit", g_state.history_limit);
    ini_write_int("Lab", "AutoDetectUnit", g_state.auto_detect_unit);
    ini_write_int("Lab", "ShowSpecialGold", g_state.show_special_gold);
    ini_write_int("Lab", "ShowGold", g_state.show_gold);
}

static void save_history(void) {
    ini_write_int("History", "Count", g_state.history_count);
    for (int i = 0; i < g_state.history_count; i++) {
        char kt[32], kr[32], km[32];
        crt_snprintf(kt, sizeof(kt), "T%d", i);
        crt_snprintf(kr, sizeof(kr), "R%d", i);
        crt_snprintf(km, sizeof(km), "M%d", i);
        ini_write_str("History", kt, g_state.history[i].timestamp);
        ini_write_str("History", kr, g_state.history[i].rmb);
        char esc[1024];
        size_t p = 0;
        const char *src = g_state.history[i].remark;
        for (size_t k = 0; src[k] && p + 2 < sizeof(esc); k++) {
            if (src[k] == '\n') { esc[p++] = '\\'; esc[p++] = 'n'; }
            else if (src[k] != '\r') esc[p++] = src[k];
        }
        esc[p] = '\0';
        ini_write_str("History", km, esc);
    }
}

static void load_all_state(void) {
    init_default_settings(0);
    g_state.start_page = ini_read_int("Settings", "StartPage", 0) ? 1 : 0;
    int du = ini_read_int("Settings", "DefaultUnit", (int)UNIT_M);
    g_state.default_unit = (du >= 0 && du <= 3) ? (CoinUnit)du : UNIT_M;
    ini_read_str("Settings", "DefaultRate", "", g_state.default_rate, sizeof(g_state.default_rate));
    ini_read_str("Settings", "DefaultABigPrice", "0.5", g_state.default_abig_price, sizeof(g_state.default_abig_price));
    ini_read_str("Settings", "DefaultTier6Price", "2", g_state.default_tier6_price, sizeof(g_state.default_tier6_price));
    ini_read_str("Settings", "DefaultRedAmmoPrice", "", g_state.default_redammo_price, sizeof(g_state.default_redammo_price));

    int pr = ini_read_int("Settings", "Precision", 0);
    g_state.precision = (pr >= 0 && pr <= 2) ? (AmountPrecision)pr : PREC_TWO;
    int rn = ini_read_int("Settings", "Rounding", 0);
    g_state.rounding = (rn >= 0 && rn <= 2) ? (AmountRounding)rn : ROUND_HALF_UP;
    int sp = ini_read_int("Settings", "Separator", 0);
    g_state.separator = (sp >= 0 && sp <= 3) ? (RemarkSeparator)sp : SEP_PIPE;
    g_state.include_special_price = ini_read_int("Settings", "IncludeSpecialPrice", 1) ? 1 : 0;
    g_state.auto_save_history = ini_read_int("Settings", "AutoSaveHistory", 1) ? 1 : 0;
    int hl = ini_read_int("Settings", "HistoryLimit", 50);
    g_state.history_limit = (hl == 20 || hl == 50 || hl == 100) ? hl : 50;

    g_state.auto_detect_unit = ini_read_int("Lab", "AutoDetectUnit", 0) ? 1 : 0;
    g_state.show_special_gold = ini_read_int("Lab", "ShowSpecialGold", 0) ? 1 : 0;
    g_state.show_gold = ini_read_int("Lab", "ShowGold", 0) ? 1 : 0;

    int hc = ini_read_int("History", "Count", 0);
    if (hc < 0) hc = 0;
    if (hc > g_state.history_limit) hc = g_state.history_limit;
    if (hc > HAVOC_MAX_HISTORY) hc = HAVOC_MAX_HISTORY;
    g_state.history_count = hc;
    for (int i = 0; i < hc; i++) {
        char kt[32], kr[32], km[32];
        crt_snprintf(kt, sizeof(kt), "T%d", i);
        crt_snprintf(kr, sizeof(kr), "R%d", i);
        crt_snprintf(km, sizeof(km), "M%d", i);
        ini_read_str("History", kt, "", g_state.history[i].timestamp, sizeof(g_state.history[i].timestamp));
        ini_read_str("History", kr, "", g_state.history[i].rmb, sizeof(g_state.history[i].rmb));
        char esc[1024];
        ini_read_str("History", km, "", esc, sizeof(esc));
        size_t p = 0;
        for (size_t k = 0; esc[k] && p + 1 < sizeof(g_state.history[i].remark); k++) {
            if (esc[k] == '\\' && esc[k + 1] == 'n') {
                g_state.history[i].remark[p++] = '\n';
                k++;
            } else {
                g_state.history[i].remark[p++] = esc[k];
            }
        }
        g_state.history[i].remark[p] = '\0';
    }

    reset_pure_state();
    reset_adv_state();
}

static void record_history(const char *rmb, const char *remark) {
    if (!g_state.auto_save_history) return;
    SYSTEMTIME st;
    GetLocalTime(&st);

    HistoryItem item;
    crt_snprintf(item.timestamp, sizeof(item.timestamp), "%02d-%02d %02d:%02d", st.wMonth, st.wDay, st.wHour, st.wMinute);
    crt_snprintf(item.rmb, sizeof(item.rmb), "%s", rmb);
    crt_snprintf(item.remark, sizeof(item.remark), "%s", remark);

    int nextCount = 0;
    g_histScratch[nextCount++] = item;
    for (int i = 0; i < g_state.history_count && nextCount < g_state.history_limit; i++) {
        if (crt_strcmp(g_state.history[i].remark, remark) != 0) {
            g_histScratch[nextCount++] = g_state.history[i];
        }
    }
    g_state.history_count = nextCount;
    crt_memcpy(g_state.history, g_histScratch, (size_t)nextCount * sizeof(HistoryItem));
    save_history();
}

/* ==================== UI Sync Forward Decls ==================== */

static void sync_pure_ui(void);
static void sync_adv_ui(void);
static void sync_history_ui(void);
static void sync_lab_ui(void);
static void sync_settings_ui(void);

static void sync_all_ui(void) {
    g_state.attrs.show_special_gold = g_state.show_special_gold;
    g_state.attrs.show_gold = g_state.show_gold;
    g_state.attrs.include_special_price = g_state.include_special_price;
    sync_pure_ui();
    sync_adv_ui();
    sync_history_ui();
    sync_lab_ui();
    sync_settings_ui();
}

static void update_toolbar_readout(void) {
    if (!g_hwndMain) return;
    char buf[96];
    if (g_currentPage == 0) {
        if (g_pureRmbCache[0]) crt_snprintf(buf, sizeof(buf), " 纯币折算：¥ %s", g_pureRmbCache);
        else crt_snprintf(buf, sizeof(buf), " 纯币折算：等待输入");
    } else if (g_currentPage == 1) {
        if (g_advRmbCache[0]) crt_snprintf(buf, sizeof(buf), " 进阶折算：¥ %s", g_advRmbCache);
        else crt_snprintf(buf, sizeof(buf), " 进阶折算：等待输入");
    } else if (g_currentPage == 2) {
        crt_snprintf(buf, sizeof(buf), " 历史记录：%d / %d 条", g_state.history_count, g_state.history_limit);
    } else if (g_currentPage == 3) {
        int active = (g_state.auto_detect_unit ? 1 : 0) + (g_state.show_special_gold ? 1 : 0) + (g_state.show_gold ? 1 : 0);
        crt_snprintf(buf, sizeof(buf), " 实验室：已启用 %d 项", active);
    } else {
        crt_snprintf(buf, sizeof(buf), " 偏好设置 · 本机离线");
    }
    set_ctrl_text(g_hwndMain, IDC_TB_READOUT, buf);
}

static void select_page(int idx) {
    if (idx < 0 || idx > 4) return;
    g_currentPage = idx;
    for (int i = 0; i < 5; i++) {
        if (g_pages[i] && i != idx) ShowWindow(g_pages[i], SW_HIDE);
    }
    if (g_pages[idx]) {
        ShowWindow(g_pages[idx], SW_SHOW);
        RedrawWindow(g_pages[idx], NULL, NULL,
                     RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN | RDW_UPDATENOW);
    }
    update_toolbar_readout();
    RECT sideRc = {0, TOOLBAR_H, SIDEBAR_W, WIN_CLIENT_H - STATUS_H};
    InvalidateRect(g_hwndMain, &sideRc, FALSE);
}

/* ==================== Modal 40-Skin Picker ==================== */

static uint32_t *get_skin_mask_ptr(SkinCategory cat) {
    switch (cat) {
        case SKIN_RED: return &g_state.attrs.red_mask;
        case SKIN_SPECIAL_GOLD: return &g_state.attrs.special_gold_mask;
        case SKIN_GOLD: return &g_state.attrs.gold_mask;
        case SKIN_KNIFE: return &g_state.attrs.knife_mask;
        default: return &g_state.attrs.red_mask;
    }
}

static int *get_skin_enabled_ptr(SkinCategory cat) {
    switch (cat) {
        case SKIN_RED: return &g_state.attrs.has_red_skin;
        case SKIN_SPECIAL_GOLD: return &g_state.attrs.has_special_gold;
        case SKIN_GOLD: return &g_state.attrs.has_gold;
        case SKIN_KNIFE: return &g_state.attrs.has_knife_skin;
        default: return &g_state.attrs.has_red_skin;
    }
}

static void rebuild_skin_dialog_list(HWND dlg) {
    char query[128];
    get_ctrl_text(dlg, IDC_SKIN_SEARCH, query, sizeof(query));
    HWND lb = GetDlgItem(dlg, IDC_SKIN_LIST);
    int topIdx = (int)SendMessageW(lb, LB_GETTOPINDEX, 0, 0);
    SendMessageW(lb, WM_SETREDRAW, FALSE, 0);
    SendMessageW(lb, LB_RESETCONTENT, 0, 0);

    int total = 0;
    const SkinCatalogItem *items = havoc_skin_catalog(g_skinCat, &total);
    uint32_t mask = *get_skin_mask_ptr(g_skinCat);
    g_skinVisibleCount = 0;
    int selected_total = 0;

    for (int i = 0; i < total; i++) {
        if (mask & (1U << i)) selected_total++;
        if (crt_stristr_ascii(items[i].name, query) || crt_stristr_ascii(items[i].subtitle, query)) {
            char line[256];
            crt_snprintf(line, sizeof(line), "[%s] %s (%s)", (mask & (1U << i)) ? "√" : "  ", items[i].name, items[i].subtitle);
            WCHAR wline[256];
            u8_to_w(line, wline, 256);
            int row = (int)SendMessageW(lb, LB_ADDSTRING, 0, (LPARAM)wline);
            if (mask & (1U << i)) SendMessageW(lb, LB_SETSEL, TRUE, row);
            g_skinVisibleIdx[g_skinVisibleCount++] = i;
        }
    }
    if (topIdx > 0 && topIdx < g_skinVisibleCount) {
        SendMessageW(lb, LB_SETTOPINDEX, (WPARAM)topIdx, 0);
    }
    SendMessageW(lb, WM_SETREDRAW, TRUE, 0);
    InvalidateRect(lb, NULL, TRUE);

    char sum[128];
    crt_snprintf(sum, sizeof(sum), "已选 %d / %d 款（单击切换多选）", selected_total, total);
    set_ctrl_text(dlg, IDC_SKIN_SUMMARY, sum);
}

static LRESULT CALLBACK SkinDlgProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam) {
    switch (msg) {
        case WM_CREATE:
            make_ctrl(hwnd, "STATIC", "筛选：", 0, 0, 12, 15, 42, 18, 0);
            make_ctrl(hwnd, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 54, 12, 320, 22, IDC_SKIN_SEARCH);
            make_ctrl(hwnd, "STATIC", "", 0, 0, 12, 42, 260, 18, IDC_SKIN_SUMMARY);
            make_ctrl(hwnd, "BUTTON", "清空已选", WS_TABSTOP, 0, 294, 38, 80, 24, IDC_SKIN_CLEAR);
            make_ctrl(hwnd, "LISTBOX", "", WS_TABSTOP | WS_VSCROLL | LBS_NOTIFY | LBS_MULTIPLESEL | LBS_NOINTEGRALHEIGHT,
                      WS_EX_CLIENTEDGE, 12, 68, 362, 282, IDC_SKIN_LIST);
            make_ctrl(hwnd, "BUTTON", "确定", WS_TABSTOP | BS_OWNERDRAW, 0, 290, 358, 84, 28, IDC_SKIN_OK);
            rebuild_skin_dialog_list(hwnd);
            return 0;

        case WM_CTLCOLORSTATIC:
            SetBkColor((HDC)wParam, CLR_LUNA_CANVAS);
            SetTextColor((HDC)wParam, CLR_LUNA_TEXT);
            return (LRESULT)g_brCanvas;

        case WM_DRAWITEM: {
            const DRAWITEMSTRUCT *dis = (const DRAWITEMSTRUCT *)lParam;
            if (dis && dis->CtlID == IDC_SKIN_OK) {
                draw_luna_owner_button(dis, 0, 1);
                return TRUE;
            }
            break;
        }

        case WM_COMMAND: {
            int id = LOWORD(wParam);
            int code = HIWORD(wParam);
            if (id == IDC_SKIN_SEARCH && code == EN_CHANGE) {
                rebuild_skin_dialog_list(hwnd);
            } else if (id == IDC_SKIN_LIST && code == LBN_SELCHANGE) {
                HWND lb = GetDlgItem(hwnd, IDC_SKIN_LIST);
                uint32_t *mask = get_skin_mask_ptr(g_skinCat);
                for (int i = 0; i < g_skinVisibleCount; i++) {
                    int sel = (int)SendMessageW(lb, LB_GETSEL, (WPARAM)i, 0);
                    int catIdx = g_skinVisibleIdx[i];
                    if (sel > 0) *mask |= (1U << catIdx);
                    else *mask &= ~(1U << catIdx);
                }
                if (*mask != 0) *get_skin_enabled_ptr(g_skinCat) = 1;
                rebuild_skin_dialog_list(hwnd);
            } else if (id == IDC_SKIN_CLEAR) {
                *get_skin_mask_ptr(g_skinCat) = 0;
                rebuild_skin_dialog_list(hwnd);
            } else if (id == IDC_SKIN_OK || id == IDCANCEL) {
                g_skinModalDone = 1;
                DestroyWindow(hwnd);
            }
            return 0;
        }

        case WM_CLOSE:
            g_skinModalDone = 1;
            DestroyWindow(hwnd);
            return 0;
    }
    return DefWindowProcW(hwnd, msg, wParam, lParam);
}

static void open_skin_modal(SkinCategory cat) {
    g_skinCat = cat;
    g_skinModalDone = 0;

    RECT rc;
    GetWindowRect(g_hwndMain, &rc);
    int w = 396, h = 426;
    int x = rc.left + ((rc.right - rc.left) - w) / 2;
    int y = rc.top + ((rc.bottom - rc.top) - h) / 2;

    WCHAR title[64];
    u8_to_w(havoc_skin_cat_title(cat), title, 64);

    EnableWindow(g_hwndMain, FALSE);
    HWND dlg = CreateWindowExW(WS_EX_DLGMODALFRAME, SKIN_CLASS_NAME, title,
                               WS_POPUP | WS_CAPTION | WS_SYSMENU | WS_VISIBLE,
                               x, y, w, h, g_hwndMain, NULL, g_hInst, NULL);
    MSG msg;
    while (!g_skinModalDone && IsWindow(dlg) && GetMessageW(&msg, NULL, 0, 0) > 0) {
        if (msg.message == WM_KEYDOWN && msg.wParam == VK_ESCAPE) {
            DestroyWindow(dlg);
            g_skinModalDone = 1;
            break;
        }
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
    EnableWindow(g_hwndMain, TRUE);
    SetForegroundWindow(g_hwndMain);
    sync_adv_ui();
}

/* ==================== Actions ==================== */

static void do_pure_copy_amount(void) {
    CalcResult res;
    havoc_calculate(g_state.pure_coin, g_state.pure_unit, g_state.pure_rate, NULL, NULL,
                    g_state.precision, g_state.rounding, g_state.separator, &res);
    if (res.status != CALC_VALID) return;
    if (copy_to_clipboard(res.rmb_formatted)) {
        record_history(res.rmb_formatted, res.remark);
        sync_history_ui();
        char msg[128];
        crt_snprintf(msg, sizeof(msg), "已复制金额：¥ %s", res.rmb_formatted);
        show_status(msg, 1);
    }
}

static void do_pure_copy_remark(void) {
    CalcResult res;
    havoc_calculate(g_state.pure_coin, g_state.pure_unit, g_state.pure_rate, NULL, NULL,
                    g_state.precision, g_state.rounding, g_state.separator, &res);
    if (res.status != CALC_VALID) return;
    if (copy_to_clipboard(res.remark)) {
        record_history(res.rmb_formatted, res.remark);
        sync_history_ui();
        show_status("已复制交易备注", 1);
    }
}

static void do_adv_copy_amount(void) {
    char attrs[512];
    ExactDecimal extra;
    havoc_format_attributes_summary(&g_state.attrs, attrs, sizeof(attrs));
    havoc_calc_total_special_rmb(&g_state.attrs, &extra);
    CalcResult res;
    havoc_calculate(g_state.adv_coin, g_state.adv_unit, g_state.adv_rate, attrs, &extra,
                    g_state.precision, g_state.rounding, g_state.separator, &res);
    if (res.status != CALC_VALID) return;
    if (copy_to_clipboard(res.rmb_formatted)) {
        record_history(res.rmb_formatted, res.remark);
        sync_history_ui();
        char msg[128];
        crt_snprintf(msg, sizeof(msg), "已复制金额：¥ %s", res.rmb_formatted);
        show_status(msg, 1);
    }
}

static void do_adv_copy_remark(void) {
    char attrs[512];
    ExactDecimal extra;
    havoc_format_attributes_summary(&g_state.attrs, attrs, sizeof(attrs));
    havoc_calc_total_special_rmb(&g_state.attrs, &extra);
    CalcResult res;
    havoc_calculate(g_state.adv_coin, g_state.adv_unit, g_state.adv_rate, attrs, &extra,
                    g_state.precision, g_state.rounding, g_state.separator, &res);
    if (res.status != CALC_VALID) return;
    if (copy_to_clipboard(res.remark)) {
        record_history(res.rmb_formatted, res.remark);
        sync_history_ui();
        show_status("已复制完整备注", 1);
    }
}

static void do_reset_current(void) {
    if (g_currentPage == 0) {
        reset_pure_state();
        sync_pure_ui();
        show_status("已重置纯币折算", 1);
    } else if (g_currentPage == 1) {
        reset_adv_state();
        sync_adv_ui();
        show_status("已重置进阶折算", 1);
    }
}

static void do_toggle_topmost(void) {
    g_topmost = !g_topmost;
    SetWindowPos(g_hwndMain, g_topmost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
    CheckMenuItem(GetMenu(g_hwndMain), IDM_FILE_TOPMOST, MF_BYCOMMAND | (g_topmost ? MF_CHECKED : MF_UNCHECKED));
    HWND hBtn = GetDlgItem(g_hwndMain, IDC_HDR_TOPMOST);
    if (hBtn) {
        WCHAR lbl[32];
        u8_to_w(g_topmost ? "已置顶" : "窗口置顶", lbl, 32);
        SetWindowTextW(hBtn, lbl);
        InvalidateRect(hBtn, NULL, TRUE);
    }
    show_status(g_topmost ? "窗口已置顶" : "已取消窗口置顶", 1);
}

static void show_about_dialog(void) {
    WCHAR msg[1024], title[64];
    u8_to_w("关于哈夫币折算器", title, 64);
    u8_to_w(
        "哈夫币折算器 V1.0\n\n"
        "运行架构：x86\n\n"
        "所有折算均在本机离线完成，不联网、不收集任何个人数据。"
        "历史记录与偏好设置仅保存在本机。\n\n"
        "天空属于哈夫克！",
        msg, 1024);
    MessageBoxW(g_hwndMain, msg, title, MB_OK | MB_ICONINFORMATION);
}

/* ==================== Sync Functions ==================== */

static void sync_pure_ui(void) {
    HWND p = g_pages[0];
    if (!p) return;
    g_syncing = 1;

    char cur[64];
    get_ctrl_text(p, IDC_PURE_COIN, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.pure_coin) != 0) set_ctrl_text(p, IDC_PURE_COIN, g_state.pure_coin);

    get_ctrl_text(p, IDC_PURE_RATE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.pure_rate) != 0) set_ctrl_text(p, IDC_PURE_RATE, g_state.pure_rate);

    CheckRadioButton(p, IDC_PURE_UNIT_NONE, IDC_PURE_UNIT_B, IDC_PURE_UNIT_NONE + (int)g_state.pure_unit);
    ShowWindow(GetDlgItem(p, IDC_PURE_AUTO_HINT), g_state.auto_detect_unit ? SW_SHOW : SW_HIDE);

    ExactDecimal rdec;
    int rate_invalid = (g_state.pure_rate[0] != '\0') && (!ed_parse(g_state.pure_rate, &rdec) || !ed_is_positive(&rdec));
    ShowWindow(GetDlgItem(p, IDC_PURE_RATE_ERR), rate_invalid ? SW_SHOW : SW_HIDE);

    CalcResult res;
    havoc_calculate(g_state.pure_coin, g_state.pure_unit, g_state.pure_rate, NULL, NULL,
                    g_state.precision, g_state.rounding, g_state.separator, &res);

    if (res.status == CALC_VALID) {
        char money[160];
        crt_snprintf(money, sizeof(money), "¥ %s", res.rmb_formatted);
        crt_snprintf(g_pureRmbCache, sizeof(g_pureRmbCache), "%s", res.rmb_formatted);
        set_ctrl_text(p, IDC_PURE_RMB, money);
        set_ctrl_text(p, IDC_PURE_STATUS, "折算完成 · 可一键复制金额或交易备注");
        set_ctrl_multiline(p, IDC_PURE_REMARK, res.remark);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_AMT), TRUE);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_RMK), TRUE);
    } else if (res.status == CALC_ERROR) {
        g_pureRmbCache[0] = '\0';
        set_ctrl_text(p, IDC_PURE_RMB, "¥ --");
        set_ctrl_text(p, IDC_PURE_STATUS, res.error_msg);
        set_ctrl_text(p, IDC_PURE_REMARK, "");
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_AMT), FALSE);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_RMK), FALSE);
    } else {
        g_pureRmbCache[0] = '\0';
        set_ctrl_text(p, IDC_PURE_RMB, "¥ --");
        set_ctrl_text(p, IDC_PURE_STATUS, "请输入哈夫币数量与折算比例");
        set_ctrl_text(p, IDC_PURE_REMARK, "");
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_AMT), FALSE);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_RMK), FALSE);
    }
    InvalidateRect(GetDlgItem(p, IDC_PURE_COPY_AMT), NULL, TRUE);
    InvalidateRect(GetDlgItem(p, IDC_PURE_COPY_RMK), NULL, TRUE);
    update_toolbar_readout();
    g_syncing = 0;
}

static void format_skin_preview(int enabled, SkinCategory cat, uint32_t mask, char *out, size_t sz) {
    if (!enabled) {
        crt_snprintf(out, sz, "未开启");
        return;
    }
    int count = 0;
    const SkinCatalogItem *items = havoc_skin_catalog(cat, &count);
    out[0] = '\0';
    int any = 0;
    for (int i = 0; i < count; i++) {
        if (mask & (1U << i)) {
            if (any) crt_strncat(out, "、", sz - crt_strlen(out) - 1);
            crt_strncat(out, items[i].name, sz - crt_strlen(out) - 1);
            any = 1;
        }
    }
    if (!any) crt_snprintf(out, sz, "已开启（未指定款式）");
}

static void sync_adv_ui(void) {
    HWND p = g_pages[1];
    if (!p) return;
    g_syncing = 1;

    char cur[64];
    get_ctrl_text(p, IDC_ADV_COIN, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.adv_coin) != 0) set_ctrl_text(p, IDC_ADV_COIN, g_state.adv_coin);
    SendMessageW(GetDlgItem(p, IDC_ADV_UNIT), CB_SETCURSEL, (WPARAM)g_state.adv_unit, 0);

    get_ctrl_text(p, IDC_ADV_RATE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.adv_rate) != 0) set_ctrl_text(p, IDC_ADV_RATE, g_state.adv_rate);

    ExactDecimal rdec;
    int rate_invalid = (g_state.adv_rate[0] != '\0') && (!ed_parse(g_state.adv_rate, &rdec) || !ed_is_positive(&rdec));
    ShowWindow(GetDlgItem(p, IDC_ADV_RATE_ERR), rate_invalid ? SW_SHOW : SW_HIDE);

    /* Skins */
    CheckDlgButton(p, IDC_ADV_CB_RED, g_state.attrs.has_red_skin ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_ADV_CB_SGOLD, g_state.attrs.has_special_gold ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_ADV_CB_GOLD, g_state.attrs.has_gold ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_ADV_CB_KNIFE, g_state.attrs.has_knife_skin ? BST_CHECKED : BST_UNCHECKED);

    char prev[256];
    format_skin_preview(g_state.attrs.has_red_skin, SKIN_RED, g_state.attrs.red_mask, prev, sizeof(prev));
    set_ctrl_text(p, IDC_ADV_LBL_RED, prev);
    format_skin_preview(g_state.attrs.has_special_gold, SKIN_SPECIAL_GOLD, g_state.attrs.special_gold_mask, prev, sizeof(prev));
    set_ctrl_text(p, IDC_ADV_LBL_SGOLD, g_state.show_special_gold ? prev : "（实验室未开启）");
    format_skin_preview(g_state.attrs.has_gold, SKIN_GOLD, g_state.attrs.gold_mask, prev, sizeof(prev));
    set_ctrl_text(p, IDC_ADV_LBL_GOLD, g_state.show_gold ? prev : "（实验室未开启）");
    format_skin_preview(g_state.attrs.has_knife_skin, SKIN_KNIFE, g_state.attrs.knife_mask, prev, sizeof(prev));
    set_ctrl_text(p, IDC_ADV_LBL_KNIFE, prev);

    EnableWindow(GetDlgItem(p, IDC_ADV_CB_SGOLD), g_state.show_special_gold ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_BTN_SGOLD), g_state.show_special_gold ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_CB_GOLD), g_state.show_gold ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_BTN_GOLD), g_state.show_gold ? TRUE : FALSE);

    /* SafeBox & Base */
    int safeIdx = (g_state.attrs.safe_slots == 2) ? 0 : (g_state.attrs.safe_slots == 4) ? 1 : (g_state.attrs.safe_slots == 9) ? 3 : 2;
    SendMessageW(GetDlgItem(p, IDC_ADV_SAFE), CB_SETCURSEL, (WPARAM)safeIdx, 0);
    CheckDlgButton(p, IDC_ADV_CB_TRIAL, g_state.attrs.has_trial_card ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_TRIAL_CNT), g_state.attrs.has_trial_card ? TRUE : FALSE);
    get_ctrl_text(p, IDC_ADV_TRIAL_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.trial_card_count) != 0) set_ctrl_text(p, IDC_ADV_TRIAL_CNT, g_state.attrs.trial_card_count);

    SendMessageW(GetDlgItem(p, IDC_ADV_STAMINA), CB_SETCURSEL, (WPARAM)(g_state.attrs.stamina_level - 1), 0);
    SendMessageW(GetDlgItem(p, IDC_ADV_WEIGHT), CB_SETCURSEL, (WPARAM)(g_state.attrs.weight_level - 1), 0);
    SendMessageW(GetDlgItem(p, IDC_ADV_DIVING), CB_SETCURSEL, (WPARAM)g_state.attrs.diving_level, 0);
    SendMessageW(GetDlgItem(p, IDC_ADV_DECONTAM), CB_SETCURSEL, (WPARAM)g_state.attrs.decontam_level, 0);

    /* Special Items */
    CheckDlgButton(p, IDC_ADV_CB_ABIG, g_state.attrs.has_abig_ammo ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_ABIG_CNT), g_state.attrs.has_abig_ammo ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_ABIG_PRICE), g_state.attrs.has_abig_ammo ? TRUE : FALSE);
    get_ctrl_text(p, IDC_ADV_ABIG_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.abig_count) != 0) set_ctrl_text(p, IDC_ADV_ABIG_CNT, g_state.attrs.abig_count);
    get_ctrl_text(p, IDC_ADV_ABIG_PRICE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.abig_price) != 0) set_ctrl_text(p, IDC_ADV_ABIG_PRICE, g_state.attrs.abig_price);

    CheckDlgButton(p, IDC_ADV_CB_TIER6, g_state.attrs.has_tier6_armor ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_TIER6_CNT), g_state.attrs.has_tier6_armor ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_TIER6_PRICE), g_state.attrs.has_tier6_armor ? TRUE : FALSE);
    get_ctrl_text(p, IDC_ADV_TIER6_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.tier6_count) != 0) set_ctrl_text(p, IDC_ADV_TIER6_CNT, g_state.attrs.tier6_count);
    get_ctrl_text(p, IDC_ADV_TIER6_PRICE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.tier6_price) != 0) set_ctrl_text(p, IDC_ADV_TIER6_PRICE, g_state.attrs.tier6_price);

    CheckDlgButton(p, IDC_ADV_CB_REDAMMO, g_state.attrs.has_red_ammo ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_REDAMMO_CNT), g_state.attrs.has_red_ammo ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_REDAMMO_PRICE), g_state.attrs.has_red_ammo ? TRUE : FALSE);
    get_ctrl_text(p, IDC_ADV_REDAMMO_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.red_ammo_count) != 0) set_ctrl_text(p, IDC_ADV_REDAMMO_CNT, g_state.attrs.red_ammo_count);
    get_ctrl_text(p, IDC_ADV_REDAMMO_PRICE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.red_ammo_price) != 0) set_ctrl_text(p, IDC_ADV_REDAMMO_PRICE, g_state.attrs.red_ammo_price);

    ExactDecimal s1, s2, s3, extra;
    char sbuf[64], sstr[64];
    havoc_calc_special_subtotal(g_state.attrs.has_abig_ammo, g_state.attrs.abig_count, g_state.attrs.abig_price, &s1);
    if (ed_is_positive(&s1)) { ed_clean_string(&s1, sstr, sizeof(sstr)); crt_snprintf(sbuf, sizeof(sbuf), "+¥%s", sstr); } else sbuf[0] = '\0';
    set_ctrl_text(p, IDC_ADV_ABIG_SUB, sbuf);

    havoc_calc_special_subtotal(g_state.attrs.has_tier6_armor, g_state.attrs.tier6_count, g_state.attrs.tier6_price, &s2);
    if (ed_is_positive(&s2)) { ed_clean_string(&s2, sstr, sizeof(sstr)); crt_snprintf(sbuf, sizeof(sbuf), "+¥%s", sstr); } else sbuf[0] = '\0';
    set_ctrl_text(p, IDC_ADV_TIER6_SUB, sbuf);

    havoc_calc_special_subtotal(g_state.attrs.has_red_ammo, g_state.attrs.red_ammo_count, g_state.attrs.red_ammo_price, &s3);
    if (ed_is_positive(&s3)) { ed_clean_string(&s3, sstr, sizeof(sstr)); crt_snprintf(sbuf, sizeof(sbuf), "+¥%s", sstr); } else sbuf[0] = '\0';
    set_ctrl_text(p, IDC_ADV_REDAMMO_SUB, sbuf);

    g_state.attrs.show_special_gold = g_state.show_special_gold;
    g_state.attrs.show_gold = g_state.show_gold;
    g_state.attrs.include_special_price = g_state.include_special_price;

    char attrs_sum[512];
    havoc_format_attributes_summary(&g_state.attrs, attrs_sum, sizeof(attrs_sum));
    havoc_calc_total_special_rmb(&g_state.attrs, &extra);

    CalcResult res;
    havoc_calculate(g_state.adv_coin, g_state.adv_unit, g_state.adv_rate, attrs_sum, &extra,
                    g_state.precision, g_state.rounding, g_state.separator, &res);

    if (res.status == CALC_VALID) {
        char money[160];
        crt_snprintf(money, sizeof(money), "¥ %s", res.rmb_formatted);
        crt_snprintf(g_advRmbCache, sizeof(g_advRmbCache), "%s", res.rmb_formatted);
        set_ctrl_text(p, IDC_ADV_RMB, money);
        set_ctrl_text(p, IDC_ADV_BREAKDOWN, res.breakdown[0] ? res.breakdown : "已同步全部账号属性");
        set_ctrl_multiline(p, IDC_ADV_REMARK, res.remark);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_RMK), TRUE);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_AMT), TRUE);
    } else if (res.status == CALC_ERROR) {
        g_advRmbCache[0] = '\0';
        set_ctrl_text(p, IDC_ADV_RMB, "¥ --");
        set_ctrl_text(p, IDC_ADV_BREAKDOWN, res.error_msg);
        set_ctrl_text(p, IDC_ADV_REMARK, "");
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_RMK), FALSE);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_AMT), FALSE);
    } else {
        g_advRmbCache[0] = '\0';
        set_ctrl_text(p, IDC_ADV_RMB, "¥ --");
        set_ctrl_text(p, IDC_ADV_BREAKDOWN, "请输入哈夫币数量与比例");
        set_ctrl_text(p, IDC_ADV_REMARK, "");
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_RMK), FALSE);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_AMT), FALSE);
    }
    InvalidateRect(GetDlgItem(p, IDC_ADV_COPY_RMK), NULL, TRUE);
    InvalidateRect(GetDlgItem(p, IDC_ADV_COPY_AMT), NULL, TRUE);
    update_toolbar_readout();
    g_syncing = 0;
}

static void sync_history_ui(void) {
    HWND p = g_pages[2];
    if (!p) return;
    char query[128];
    get_ctrl_text(p, IDC_HIST_SEARCH, query, sizeof(query));
    HWND lb = GetDlgItem(p, IDC_HIST_LIST);
    SendMessageW(lb, LB_RESETCONTENT, 0, 0);
    g_histMapCount = 0;

    for (int i = 0; i < g_state.history_count; i++) {
        HistoryItem *it = &g_state.history[i];
        if (crt_stristr_ascii(it->remark, query) || crt_stristr_ascii(it->rmb, query) || crt_stristr_ascii(it->timestamp, query)) {
            char flat[512];
            size_t j = 0;
            for (size_t k = 0; it->remark[k] && j + 4 < sizeof(flat); k++) {
                if (it->remark[k] == '\n') { flat[j++] = ' '; flat[j++] = '|'; flat[j++] = ' '; }
                else flat[j++] = it->remark[k];
            }
            flat[j] = '\0';
            char line[640];
            crt_snprintf(line, sizeof(line), "[%s]  ¥%s  —  %s", it->timestamp, it->rmb, flat);
            WCHAR wline[640];
            u8_to_w(line, wline, 640);
            SendMessageW(lb, LB_ADDSTRING, 0, (LPARAM)wline);
            g_histMap[g_histMapCount++] = i;
        }
    }

    char cnt[128];
    crt_snprintf(cnt, sizeof(cnt), "共 %d 条记录（上限 %d 条 · 双击复制备注）", g_state.history_count, g_state.history_limit);
    set_ctrl_text(p, IDC_HIST_COUNT, cnt);
    EnableWindow(GetDlgItem(p, IDC_HIST_CLEAR), g_state.history_count > 0 ? TRUE : FALSE);
    update_toolbar_readout();
}

static void sync_lab_ui(void) {
    HWND p = g_pages[3];
    if (!p) return;
    g_syncing = 1;
    CheckDlgButton(p, IDC_LAB_AUTO_UNIT, g_state.auto_detect_unit ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_LAB_SPEC_GOLD, g_state.show_special_gold ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_LAB_GOLD, g_state.show_gold ? BST_CHECKED : BST_UNCHECKED);
    g_syncing = 0;
    update_toolbar_readout();
}

static void sync_settings_ui(void) {
    HWND p = g_pages[4];
    if (!p) return;
    g_syncing = 1;

    SendMessageW(GetDlgItem(p, IDC_SET_START_PAGE), CB_SETCURSEL, (WPARAM)g_state.start_page, 0);
    SendMessageW(GetDlgItem(p, IDC_SET_DEF_UNIT), CB_SETCURSEL, (WPARAM)g_state.default_unit, 0);

    char cur[64];
    get_ctrl_text(p, IDC_SET_DEF_RATE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_rate) != 0) set_ctrl_text(p, IDC_SET_DEF_RATE, g_state.default_rate);
    get_ctrl_text(p, IDC_SET_DEF_ABIG, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_abig_price) != 0) set_ctrl_text(p, IDC_SET_DEF_ABIG, g_state.default_abig_price);
    get_ctrl_text(p, IDC_SET_DEF_TIER6, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_tier6_price) != 0) set_ctrl_text(p, IDC_SET_DEF_TIER6, g_state.default_tier6_price);
    get_ctrl_text(p, IDC_SET_DEF_REDAMMO, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_redammo_price) != 0) set_ctrl_text(p, IDC_SET_DEF_REDAMMO, g_state.default_redammo_price);

    SendMessageW(GetDlgItem(p, IDC_SET_PREC), CB_SETCURSEL, (WPARAM)g_state.precision, 0);
    SendMessageW(GetDlgItem(p, IDC_SET_ROUND), CB_SETCURSEL, (WPARAM)g_state.rounding, 0);
    SendMessageW(GetDlgItem(p, IDC_SET_SEP), CB_SETCURSEL, (WPARAM)g_state.separator, 0);

    CalcResult sample;
    havoc_calculate("53.05", UNIT_M, "53", NULL, NULL,
                    g_state.precision, g_state.rounding, g_state.separator, &sample);
    if (sample.status == CALC_VALID) {
        char flat[256];
        size_t j = 0;
        for (size_t k = 0; sample.remark[k] && j + 4 < sizeof(flat); k++) {
            if (sample.remark[k] == '\n') { flat[j++] = ' '; flat[j++] = '/'; flat[j++] = ' '; }
            else flat[j++] = sample.remark[k];
        }
        flat[j] = '\0';
        char line[384];
        crt_snprintf(line, sizeof(line), "示例（53.05M 按 1:53）：¥%s   |   预览：%s", sample.rmb_formatted, flat);
        set_ctrl_text(p, IDC_SET_SAMPLE, line);
    }

    CheckDlgButton(p, IDC_SET_INC_PRICE, g_state.include_special_price ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_SET_AUTO_HIST, g_state.auto_save_history ? BST_CHECKED : BST_UNCHECKED);
    int lIdx = (g_state.history_limit == 20) ? 0 : (g_state.history_limit == 100) ? 2 : 1;
    SendMessageW(GetDlgItem(p, IDC_SET_HIST_LIMIT), CB_SETCURSEL, (WPARAM)lIdx, 0);
    EnableWindow(GetDlgItem(p, IDC_SET_CLEAR_HIST), g_state.history_count > 0 ? TRUE : FALSE);

    g_syncing = 0;
}

/* ==================== Page Window Proc ==================== */

static LRESULT CALLBACK PageProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam) {
    switch (msg) {
        case WM_ERASEBKGND: {
            HDC hdc = (HDC)wParam;
            RECT rc;
            GetClientRect(hwnd, &rc);
            FillRect(hdc, &rc, g_brCanvas);

            /* Crisp white Luna result highlight card painted in background erase
               so child controls (including hollow ComCtl32 v6 BS_GROUPBOX) never ghost or clip */
            if (hwnd == g_pages[0]) {
                RECT card = {14, 198, 620, 488};
                HBRUSH oldB = (HBRUSH)SelectObject(hdc, g_brWhite);
                HPEN pen = CreatePen(PS_SOLID, 1, CLR_LUNA_BORDER);
                HPEN oldP = (HPEN)SelectObject(hdc, pen);
                RoundRect(hdc, card.left, card.top, card.right, card.bottom, 6, 6);
                SelectObject(hdc, oldP);
                SelectObject(hdc, oldB);
                DeleteObject(pen);
            } else if (hwnd == g_pages[1]) {
                RECT card = {14, 386, 620, 496};
                HBRUSH oldB = (HBRUSH)SelectObject(hdc, g_brWhite);
                HPEN pen = CreatePen(PS_SOLID, 1, CLR_LUNA_BORDER);
                HPEN oldP = (HPEN)SelectObject(hdc, pen);
                RoundRect(hdc, card.left, card.top, card.right, card.bottom, 6, 6);
                SelectObject(hdc, oldP);
                SelectObject(hdc, oldB);
                DeleteObject(pen);
            }
            return 1;
        }

        case WM_PAINT: {
            PAINTSTRUCT ps;
            BeginPaint(hwnd, &ps);
            EndPaint(hwnd, &ps);
            return 0;
        }

        case WM_DRAWITEM: {
            const DRAWITEMSTRUCT *dis = (const DRAWITEMSTRUCT *)lParam;
            if (!dis) break;
            if (dis->CtlID == IDC_PURE_COPY_AMT || dis->CtlID == IDC_ADV_COPY_RMK) {
                draw_luna_owner_button(dis, 0, 1);
                return TRUE;
            }
            if (dis->CtlID == IDC_PURE_COPY_RMK || dis->CtlID == IDC_ADV_COPY_AMT) {
                draw_luna_owner_button(dis, 0, 0);
                return TRUE;
            }
            break;
        }

        case WM_CTLCOLORSTATIC: {
            HDC hdc = (HDC)wParam;
            int id = GetDlgCtrlID((HWND)lParam);
            int on_white = (id == IDC_PURE_RMB || id == IDC_PURE_STATUS || id == IDC_ADV_RMB || id == IDC_ADV_BREAKDOWN);
            SetBkColor(hdc, on_white ? CLR_LUNA_WHITE : CLR_LUNA_CANVAS);
            if (id == IDC_PURE_RATE_ERR || id == IDC_ADV_RATE_ERR) {
                SetTextColor(hdc, CLR_LUNA_DANGER);
            } else if (id == IDC_PURE_RMB || id == IDC_ADV_RMB) {
                SetTextColor(hdc, CLR_LUNA_NAVY);
            } else if (id == IDC_ADV_ABIG_SUB || id == IDC_ADV_TIER6_SUB || id == IDC_ADV_REDAMMO_SUB) {
                SetTextColor(hdc, CLR_LUNA_GREEN);
            } else if (id == IDC_SET_SAMPLE || id == IDC_PURE_AUTO_HINT) {
                SetTextColor(hdc, CLR_LUNA_LINK);
            } else if (id == IDC_PURE_STATUS || id == IDC_ADV_BREAKDOWN || id == IDC_HIST_COUNT) {
                SetTextColor(hdc, CLR_LUNA_MUTED);
            } else {
                SetTextColor(hdc, CLR_LUNA_TEXT);
            }
            return (LRESULT)(on_white ? g_brWhite : g_brCanvas);
        }

        case WM_CTLCOLORBTN:
            SetBkColor((HDC)wParam, CLR_LUNA_CANVAS);
            return (LRESULT)g_brCanvas;

        case WM_COMMAND: {
            if (g_syncing) return 0;
            int id = LOWORD(wParam);
            int code = HIWORD(wParam);

            /* --- Pure Page --- */
            if (id == IDC_PURE_COIN && code == EN_CHANGE) {
                char raw[64];
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                if (g_state.auto_detect_unit) {
                    CoinUnit det = g_state.pure_unit;
                    if (havoc_parse_coin_input(raw, g_state.pure_coin, sizeof(g_state.pure_coin), &det)) {
                        g_state.pure_unit = det;
                    }
                } else {
                    havoc_sanitize_decimal(raw, g_state.pure_coin, sizeof(g_state.pure_coin));
                }
                sync_pure_ui();
            } else if (id == IDC_PURE_RATE && code == EN_CHANGE) {
                char raw[32];
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.pure_rate, sizeof(g_state.pure_rate));
                sync_pure_ui();
            } else if (id >= IDC_PURE_UNIT_NONE && id <= IDC_PURE_UNIT_B && code == BN_CLICKED) {
                g_state.pure_unit = (CoinUnit)(id - IDC_PURE_UNIT_NONE);
                sync_pure_ui();
            } else if (id == IDC_PURE_COPY_AMT) {
                do_pure_copy_amount();
            } else if (id == IDC_PURE_COPY_RMK) {
                do_pure_copy_remark();
            } else if (id == IDC_PURE_RESET) {
                reset_pure_state();
                sync_pure_ui();
                show_status("已重置纯币折算", 1);
            }

            /* --- Advanced Page --- */
            else if (id == IDC_ADV_COIN && code == EN_CHANGE) {
                char raw[64];
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                if (g_state.auto_detect_unit) {
                    CoinUnit det = g_state.adv_unit;
                    if (havoc_parse_coin_input(raw, g_state.adv_coin, sizeof(g_state.adv_coin), &det)) {
                        g_state.adv_unit = det;
                    }
                } else {
                    havoc_sanitize_decimal(raw, g_state.adv_coin, sizeof(g_state.adv_coin));
                }
                sync_adv_ui();
            } else if (id == IDC_ADV_UNIT && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) { g_state.adv_unit = (CoinUnit)sel; sync_adv_ui(); }
            } else if (id == IDC_ADV_RATE && code == EN_CHANGE) {
                char raw[32];
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.adv_rate, sizeof(g_state.adv_rate));
                sync_adv_ui();
            } else if (id == IDC_ADV_RESET) {
                reset_adv_state();
                sync_adv_ui();
                show_status("已重置进阶折算", 1);
            } else if (id == IDC_ADV_CB_RED) {
                g_state.attrs.has_red_skin = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                if (!g_state.attrs.has_red_skin) g_state.attrs.red_mask = 0;
                sync_adv_ui();
            } else if (id == IDC_ADV_BTN_RED) { open_skin_modal(SKIN_RED); }
            else if (id == IDC_ADV_CB_SGOLD) {
                g_state.attrs.has_special_gold = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                if (!g_state.attrs.has_special_gold) g_state.attrs.special_gold_mask = 0;
                sync_adv_ui();
            } else if (id == IDC_ADV_BTN_SGOLD) { open_skin_modal(SKIN_SPECIAL_GOLD); }
            else if (id == IDC_ADV_CB_GOLD) {
                g_state.attrs.has_gold = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                if (!g_state.attrs.has_gold) g_state.attrs.gold_mask = 0;
                sync_adv_ui();
            } else if (id == IDC_ADV_BTN_GOLD) { open_skin_modal(SKIN_GOLD); }
            else if (id == IDC_ADV_CB_KNIFE) {
                g_state.attrs.has_knife_skin = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                if (!g_state.attrs.has_knife_skin) g_state.attrs.knife_mask = 0;
                sync_adv_ui();
            } else if (id == IDC_ADV_BTN_KNIFE) { open_skin_modal(SKIN_KNIFE); }
            else if (id == IDC_ADV_SAFE && code == CBN_SELCHANGE) {
                static const int opts[4] = {2, 4, 6, 9};
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 4) { g_state.attrs.safe_slots = opts[sel]; sync_adv_ui(); }
            } else if (id == IDC_ADV_CB_TRIAL) {
                g_state.attrs.has_trial_card = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                sync_adv_ui();
            } else if (id == IDC_ADV_TRIAL_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 4, g_state.attrs.trial_card_count, sizeof(g_state.attrs.trial_card_count));
                sync_adv_ui();
            } else if (id == IDC_ADV_STAMINA && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 7) { g_state.attrs.stamina_level = sel + 1; sync_adv_ui(); }
            } else if (id == IDC_ADV_WEIGHT && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 7) { g_state.attrs.weight_level = sel + 1; sync_adv_ui(); }
            } else if (id == IDC_ADV_DIVING && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) { g_state.attrs.diving_level = sel; sync_adv_ui(); }
            } else if (id == IDC_ADV_DECONTAM && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) { g_state.attrs.decontam_level = sel; sync_adv_ui(); }
            } else if (id == IDC_ADV_CB_ABIG) {
                g_state.attrs.has_abig_ammo = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui();
            } else if (id == IDC_ADV_ABIG_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 6, g_state.attrs.abig_count, sizeof(g_state.attrs.abig_count)); sync_adv_ui();
            } else if (id == IDC_ADV_ABIG_PRICE && code == EN_CHANGE) {
                char raw[32]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.attrs.abig_price, sizeof(g_state.attrs.abig_price)); sync_adv_ui();
            } else if (id == IDC_ADV_CB_TIER6) {
                g_state.attrs.has_tier6_armor = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui();
            } else if (id == IDC_ADV_TIER6_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 6, g_state.attrs.tier6_count, sizeof(g_state.attrs.tier6_count)); sync_adv_ui();
            } else if (id == IDC_ADV_TIER6_PRICE && code == EN_CHANGE) {
                char raw[32]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.attrs.tier6_price, sizeof(g_state.attrs.tier6_price)); sync_adv_ui();
            } else if (id == IDC_ADV_CB_REDAMMO) {
                g_state.attrs.has_red_ammo = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui();
            } else if (id == IDC_ADV_REDAMMO_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 6, g_state.attrs.red_ammo_count, sizeof(g_state.attrs.red_ammo_count)); sync_adv_ui();
            } else if (id == IDC_ADV_REDAMMO_PRICE && code == EN_CHANGE) {
                char raw[32]; get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.attrs.red_ammo_price, sizeof(g_state.attrs.red_ammo_price)); sync_adv_ui();
            } else if (id == IDC_ADV_COPY_RMK) { do_adv_copy_remark(); }
            else if (id == IDC_ADV_COPY_AMT) { do_adv_copy_amount(); }

            /* --- History Page --- */
            else if (id == IDC_HIST_SEARCH && code == EN_CHANGE) {
                sync_history_ui();
            } else if (id == IDC_HIST_COPY_RMK || (id == IDC_HIST_LIST && code == LBN_DBLCLK)) {
                int sel = (int)SendMessageW(GetDlgItem(hwnd, IDC_HIST_LIST), LB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < g_histMapCount) {
                    if (copy_to_clipboard(g_state.history[g_histMap[sel]].remark)) show_status("已复制历史备注", 1);
                }
            } else if (id == IDC_HIST_COPY_AMT) {
                int sel = (int)SendMessageW(GetDlgItem(hwnd, IDC_HIST_LIST), LB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < g_histMapCount) {
                    const char *rmb = g_state.history[g_histMap[sel]].rmb;
                    if (copy_to_clipboard(rmb)) {
                        char m[96]; crt_snprintf(m, sizeof(m), "已复制历史金额：¥ %s", rmb); show_status(m, 1);
                    }
                }
            } else if (id == IDC_HIST_DELETE) {
                int sel = (int)SendMessageW(GetDlgItem(hwnd, IDC_HIST_LIST), LB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < g_histMapCount) {
                    int realIdx = g_histMap[sel];
                    for (int i = realIdx; i + 1 < g_state.history_count; i++) {
                        g_state.history[i] = g_state.history[i + 1];
                    }
                    g_state.history_count--;
                    save_history(); sync_history_ui(); sync_settings_ui();
                }
            } else if (id == IDC_HIST_CLEAR || id == IDC_SET_CLEAR_HIST) {
                if (g_state.history_count > 0) {
                    WCHAR q[128], t[64];
                    u8_to_w("确定要清空全部折算历史记录吗？", q, 128);
                    u8_to_w("清空历史记录", t, 64);
                    if (MessageBoxW(g_hwndMain, q, t, MB_YESNO | MB_ICONQUESTION) == IDYES) {
                        g_state.history_count = 0;
                        save_history(); sync_history_ui(); sync_settings_ui();
                        show_status("已清空全部历史记录", 1);
                    }
                }
            }

            /* --- Lab Page --- */
            else if (id == IDC_LAB_AUTO_UNIT) {
                g_state.auto_detect_unit = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings(); sync_all_ui();
            } else if (id == IDC_LAB_SPEC_GOLD) {
                g_state.show_special_gold = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings(); sync_all_ui();
            } else if (id == IDC_LAB_GOLD) {
                g_state.show_gold = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings(); sync_all_ui();
            }

            /* --- Settings Page --- */
            else if (id == IDC_SET_START_PAGE && code == CBN_SELCHANGE) {
                g_state.start_page = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0) == 1 ? 1 : 0;
                save_settings();
            } else if (id == IDC_SET_DEF_UNIT && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) {
                    g_state.default_unit = (CoinUnit)sel;
                    if (g_state.pure_coin[0] == '\0') g_state.pure_unit = g_state.default_unit;
                    if (g_state.adv_coin[0] == '\0') g_state.adv_unit = g_state.default_unit;
                    save_settings(); sync_all_ui();
                }
            } else if (id == IDC_SET_DEF_RATE && code == EN_CHANGE) {
                char raw[32], oldDef[32]; crt_strcpy(oldDef, g_state.default_rate);
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_rate, sizeof(g_state.default_rate));
                if (g_state.pure_rate[0] == '\0' || crt_strcmp(g_state.pure_rate, oldDef) == 0) crt_strcpy(g_state.pure_rate, g_state.default_rate);
                if (g_state.adv_rate[0] == '\0' || crt_strcmp(g_state.adv_rate, oldDef) == 0) crt_strcpy(g_state.adv_rate, g_state.default_rate);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_DEF_ABIG && code == EN_CHANGE) {
                char raw[32], old[32]; crt_strcpy(old, g_state.default_abig_price);
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_abig_price, sizeof(g_state.default_abig_price));
                if (g_state.attrs.abig_price[0] == '\0' || crt_strcmp(g_state.attrs.abig_price, old) == 0) crt_strcpy(g_state.attrs.abig_price, g_state.default_abig_price);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_DEF_TIER6 && code == EN_CHANGE) {
                char raw[32], old[32]; crt_strcpy(old, g_state.default_tier6_price);
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_tier6_price, sizeof(g_state.default_tier6_price));
                if (g_state.attrs.tier6_price[0] == '\0' || crt_strcmp(g_state.attrs.tier6_price, old) == 0) crt_strcpy(g_state.attrs.tier6_price, g_state.default_tier6_price);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_DEF_REDAMMO && code == EN_CHANGE) {
                char raw[32], old[32]; crt_strcpy(old, g_state.default_redammo_price);
                get_ctrl_text(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_redammo_price, sizeof(g_state.default_redammo_price));
                if (g_state.attrs.red_ammo_price[0] == '\0' || crt_strcmp(g_state.attrs.red_ammo_price, old) == 0) crt_strcpy(g_state.attrs.red_ammo_price, g_state.default_redammo_price);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_PREC && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 2) { g_state.precision = (AmountPrecision)sel; save_settings(); sync_all_ui(); }
            } else if (id == IDC_SET_ROUND && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 2) { g_state.rounding = (AmountRounding)sel; save_settings(); sync_all_ui(); }
            } else if (id == IDC_SET_SEP && code == CBN_SELCHANGE) {
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) { g_state.separator = (RemarkSeparator)sel; save_settings(); sync_all_ui(); }
            } else if (id == IDC_SET_INC_PRICE) {
                g_state.include_special_price = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_AUTO_HIST) {
                g_state.auto_save_history = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings();
            } else if (id == IDC_SET_HIST_LIMIT && code == CBN_SELCHANGE) {
                static const int opts[3] = {20, 50, 100};
                int sel = (int)SendMessageW((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 3) {
                    g_state.history_limit = opts[sel];
                    if (g_state.history_count > g_state.history_limit) {
                        g_state.history_count = g_state.history_limit;
                        save_history();
                    }
                    save_settings(); sync_history_ui();
                }
            } else if (id == IDC_SET_RESET_DEF) {
                WCHAR q[160], t[64];
                u8_to_w("将「设置」中的所有偏好恢复为默认值（不影响历史记录与实验室开关）？", q, 160);
                u8_to_w("恢复默认设置", t, 64);
                if (MessageBoxW(g_hwndMain, q, t, MB_YESNO | MB_ICONQUESTION) == IDYES) {
                    init_default_settings(1);
                    reset_pure_state();
                    reset_adv_state();
                    save_settings(); sync_all_ui();
                    show_status("已恢复默认设置", 1);
                }
            }
            return 0;
        }
    }
    return DefWindowProcW(hwnd, msg, wParam, lParam);
}

/* ==================== Page Builders (648 x 510 workspace) ==================== */

static HWND create_page(void) {
    /* IMPORTANT: Do NOT set WS_CLIPCHILDREN on page containers!
       ComCtl32 v6 BS_GROUPBOX is hollow on Windows XP; WS_CLIPCHILDREN prevents
       WM_ERASEBKGND from erasing the groupbox interior when switching pages. */
    return CreateWindowExW(0, PAGE_CLASS_NAME, L"", WS_CHILD | WS_CLIPSIBLINGS,
                           SIDEBAR_W, TOOLBAR_H, WIN_CLIENT_W - SIDEBAR_W, WIN_CLIENT_H - TOOLBAR_H - STATUS_H,
                           g_hwndMain, NULL, g_hInst, NULL);
}

static void build_pure_page(HWND p) {
    HWND hTitle = make_ctrl(p, "STATIC", "纯币折算", 0, 0, 16, 12, 140, 22, 0);
    set_font(hTitle, g_fontTitle);
    make_ctrl(p, "STATIC", "现金不够使？在这算算吧！", 0, 0, 142, 16, 260, 18, 0);
    make_ctrl(p, "BUTTON", "重置输入", WS_TABSTOP, 0, 532, 10, 88, 25, IDC_PURE_RESET);

    make_ctrl(p, "BUTTON", "折算参数", BS_GROUPBOX, 0, 14, 42, 606, 144, 0);
    make_ctrl(p, "STATIC", "哈夫币数量：", 0, 0, 30, 68, 84, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 116, 64, 226, 23, IDC_PURE_COIN);

    make_ctrl(p, "STATIC", "数量单位：", 0, 0, 30, 98, 84, 18, 0);
    make_ctrl(p, "BUTTON", "无", WS_GROUP | WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 116, 96, 48, 20, IDC_PURE_UNIT_NONE);
    make_ctrl(p, "BUTTON", "K(千)", WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 170, 96, 68, 20, IDC_PURE_UNIT_K);
    make_ctrl(p, "BUTTON", "M(百万)", WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 244, 96, 78, 20, IDC_PURE_UNIT_M);
    make_ctrl(p, "BUTTON", "B(十亿)", WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 328, 96, 80, 20, IDC_PURE_UNIT_B);

    make_ctrl(p, "STATIC", "已开启单位自动识别：可直接输入 53M、530K、1.2B", 0, 0, 116, 120, 390, 18, IDC_PURE_AUTO_HINT);

    make_ctrl(p, "STATIC", "折算比例：", 0, 0, 30, 148, 84, 18, 0);
    make_ctrl(p, "STATIC", "1 :", 0, 0, 116, 148, 22, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 140, 144, 120, 23, IDC_PURE_RATE);
    make_ctrl(p, "STATIC", "万", 0, 0, 266, 148, 24, 18, 0);
    make_ctrl(p, "STATIC", "比例必须大于 0", 0, 0, 298, 148, 150, 18, IDC_PURE_RATE_ERR);

    /* Crisp White Luna Result Card (background drawn in WM_PAINT) */
    HWND hRmb = make_ctrl(p, "STATIC", "¥ --", SS_LEFT, 0, 32, 214, 560, 44, IDC_PURE_RMB);
    set_font(hRmb, g_fontBigRmb);
    make_ctrl(p, "STATIC", "请输入哈夫币数量与折算比例", 0, 0, 32, 262, 560, 18, IDC_PURE_STATUS);

    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_MULTILINE | ES_READONLY | ES_AUTOVSCROLL | WS_VSCROLL,
              WS_EX_CLIENTEDGE, 32, 288, 570, 134, IDC_PURE_REMARK);

    make_ctrl(p, "BUTTON", "复制金额 (Ctrl+Shift+C)", WS_TABSTOP | BS_OWNERDRAW, 0, 32, 438, 178, 32, IDC_PURE_COPY_AMT);
    make_ctrl(p, "BUTTON", "复制备注 (Ctrl+Alt+C)", WS_TABSTOP | BS_OWNERDRAW, 0, 222, 438, 178, 32, IDC_PURE_COPY_RMK);
}

static void build_adv_page(HWND p) {
    HWND hTitle = make_ctrl(p, "STATIC", "进阶折算", 0, 0, 16, 8, 92, 20, 0);
    set_font(hTitle, g_fontTitle);
    make_ctrl(p, "STATIC", "配置皮肤、保险、特勤处与特殊物品", 0, 0, 108, 11, 280, 18, 0);
    make_ctrl(p, "BUTTON", "重置全部", WS_TABSTOP, 0, 536, 6, 84, 23, IDC_ADV_RESET);

    /* Core inputs */
    make_ctrl(p, "BUTTON", "核心折算", BS_GROUPBOX, 0, 14, 32, 606, 52, 0);
    make_ctrl(p, "STATIC", "哈夫币:", 0, 0, 26, 54, 48, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 76, 50, 118, 22, IDC_ADV_COIN);
    HWND cbUnit = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 200, 50, 86, 120, IDC_ADV_UNIT);
    combo_add(cbUnit, "无"); combo_add(cbUnit, "K(千)"); combo_add(cbUnit, "M(百万)"); combo_add(cbUnit, "B(十亿)");

    make_ctrl(p, "STATIC", "比例 1:", 0, 0, 304, 54, 48, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 354, 50, 88, 22, IDC_ADV_RATE);
    make_ctrl(p, "STATIC", "万", 0, 0, 446, 54, 20, 18, 0);
    make_ctrl(p, "STATIC", "比例须 > 0", 0, 0, 472, 54, 100, 18, IDC_ADV_RATE_ERR);

    /* Layer 1: Skins */
    make_ctrl(p, "BUTTON", "1. 皮肤（支持 40 款全图鉴多选）", BS_GROUPBOX, 0, 14, 88, 606, 112, 0);
    make_ctrl(p, "BUTTON", "红皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 26, 108, 64, 20, IDC_ADV_CB_RED);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 94, 106, 54, 22, IDC_ADV_BTN_RED);
    make_ctrl(p, "STATIC", "未开启", SS_NOPREFIX, 0, 154, 110, 148, 18, IDC_ADV_LBL_RED);

    make_ctrl(p, "BUTTON", "刀皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 316, 108, 64, 20, IDC_ADV_CB_KNIFE);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 384, 106, 54, 22, IDC_ADV_BTN_KNIFE);
    make_ctrl(p, "STATIC", "未开启", SS_NOPREFIX, 0, 444, 110, 166, 18, IDC_ADV_LBL_KNIFE);

    make_ctrl(p, "BUTTON", "特殊金皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 26, 138, 76, 20, IDC_ADV_CB_SGOLD);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 104, 136, 54, 22, IDC_ADV_BTN_SGOLD);
    make_ctrl(p, "STATIC", "未开启", SS_NOPREFIX, 0, 164, 140, 138, 18, IDC_ADV_LBL_SGOLD);

    make_ctrl(p, "BUTTON", "金皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 316, 138, 64, 20, IDC_ADV_CB_GOLD);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 384, 136, 54, 22, IDC_ADV_BTN_GOLD);
    make_ctrl(p, "STATIC", "未开启", SS_NOPREFIX, 0, 444, 140, 166, 18, IDC_ADV_LBL_GOLD);

    make_ctrl(p, "STATIC", "提示：勾选「实验室」可开启特殊金皮与常规金皮目录。", 0, 0, 26, 170, 560, 18, 0);

    /* Layer 2: SafeBox & Base */
    make_ctrl(p, "BUTTON", "2. 保险 & 特勤处", BS_GROUPBOX, 0, 14, 204, 606, 76, 0);
    make_ctrl(p, "STATIC", "保险:", 0, 0, 26, 225, 38, 18, 0);
    HWND cbSafe = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 66, 222, 62, 100, IDC_ADV_SAFE);
    combo_add(cbSafe, "2格"); combo_add(cbSafe, "4格"); combo_add(cbSafe, "6格"); combo_add(cbSafe, "9格");

    make_ctrl(p, "BUTTON", "9格体验卡", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 142, 224, 88, 20, IDC_ADV_CB_TRIAL);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 234, 222, 46, 21, IDC_ADV_TRIAL_CNT);
    make_ctrl(p, "STATIC", "张", 0, 0, 284, 225, 20, 18, 0);

    make_ctrl(p, "STATIC", "体力:", 0, 0, 326, 225, 36, 18, 0);
    HWND cbStam = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 364, 222, 62, 140, IDC_ADV_STAMINA);
    for (int i = 1; i <= 7; i++) { char lv[16]; crt_snprintf(lv, sizeof(lv), "%d级", i); combo_add(cbStam, lv); }

    make_ctrl(p, "STATIC", "负重:", 0, 0, 444, 225, 36, 18, 0);
    HWND cbWgt = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 482, 222, 62, 140, IDC_ADV_WEIGHT);
    for (int i = 1; i <= 7; i++) { char lv[16]; crt_snprintf(lv, sizeof(lv), "%d级", i); combo_add(cbWgt, lv); }

    make_ctrl(p, "STATIC", "潜水中心:", 0, 0, 26, 253, 62, 18, 0);
    HWND cbDiv = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 92, 250, 74, 110, IDC_ADV_DIVING);
    combo_add(cbDiv, "未记录"); combo_add(cbDiv, "1级"); combo_add(cbDiv, "2级"); combo_add(cbDiv, "3级");

    make_ctrl(p, "STATIC", "洗消舱:", 0, 0, 186, 253, 52, 18, 0);
    HWND cbDec = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 240, 250, 74, 110, IDC_ADV_DECONTAM);
    combo_add(cbDec, "未记录"); combo_add(cbDec, "1级"); combo_add(cbDec, "2级"); combo_add(cbDec, "3级");

    /* Layer 3: Special Items */
    make_ctrl(p, "BUTTON", "3. 特殊物品（填数量与单价自动累加总金额）", BS_GROUPBOX, 0, 14, 284, 606, 96, 0);

    make_ctrl(p, "BUTTON", "A大子弹", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 26, 304, 78, 20, IDC_ADV_CB_ABIG);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 110, 302, 62, 21, IDC_ADV_ABIG_CNT);
    make_ctrl(p, "STATIC", "发   单价", 0, 0, 176, 305, 58, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 238, 302, 62, 21, IDC_ADV_ABIG_PRICE);
    make_ctrl(p, "STATIC", "元/发", 0, 0, 304, 305, 42, 18, 0);
    make_ctrl(p, "STATIC", "", 0, 0, 354, 305, 130, 18, IDC_ADV_ABIG_SUB);

    make_ctrl(p, "BUTTON", "六套", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 26, 329, 78, 20, IDC_ADV_CB_TIER6);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 110, 327, 62, 21, IDC_ADV_TIER6_CNT);
    make_ctrl(p, "STATIC", "套   单价", 0, 0, 176, 330, 58, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 238, 327, 62, 21, IDC_ADV_TIER6_PRICE);
    make_ctrl(p, "STATIC", "元/套", 0, 0, 304, 330, 42, 18, 0);
    make_ctrl(p, "STATIC", "", 0, 0, 354, 330, 130, 18, IDC_ADV_TIER6_SUB);

    make_ctrl(p, "BUTTON", "红弹", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 26, 354, 78, 20, IDC_ADV_CB_REDAMMO);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 110, 352, 62, 21, IDC_ADV_REDAMMO_CNT);
    make_ctrl(p, "STATIC", "组   单价", 0, 0, 176, 355, 58, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 238, 352, 62, 21, IDC_ADV_REDAMMO_PRICE);
    make_ctrl(p, "STATIC", "元/组", 0, 0, 304, 355, 42, 18, 0);
    make_ctrl(p, "STATIC", "", 0, 0, 354, 355, 130, 18, IDC_ADV_REDAMMO_SUB);

    /* Result Summary White Luna Card */
    HWND hAdvRmb = make_ctrl(p, "STATIC", "¥ --", 0, 0, 26, 392, 240, 36, IDC_ADV_RMB);
    set_font(hAdvRmb, g_fontBigRmb);
    make_ctrl(p, "STATIC", "", 0, 0, 26, 434, 240, 18, IDC_ADV_BREAKDOWN);
    make_ctrl(p, "BUTTON", "复制完整备注", WS_TABSTOP | BS_OWNERDRAW, 0, 26, 458, 114, 28, IDC_ADV_COPY_RMK);
    make_ctrl(p, "BUTTON", "复制金额", WS_TABSTOP | BS_OWNERDRAW, 0, 148, 458, 96, 28, IDC_ADV_COPY_AMT);

    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_MULTILINE | ES_READONLY | ES_AUTOVSCROLL | WS_VSCROLL,
              WS_EX_CLIENTEDGE, 274, 394, 334, 92, IDC_ADV_REMARK);
}

static void build_history_page(HWND p) {
    HWND hTitle = make_ctrl(p, "STATIC", "折算历史", 0, 0, 16, 12, 120, 22, 0);
    set_font(hTitle, g_fontTitle);
    make_ctrl(p, "STATIC", "搜索历史：", 0, 0, 16, 44, 66, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 84, 40, 268, 22, IDC_HIST_SEARCH);
    make_ctrl(p, "STATIC", "", 0, 0, 362, 44, 258, 18, IDC_HIST_COUNT);

    make_ctrl(p, "LISTBOX", "", WS_TABSTOP | WS_VSCROLL | WS_HSCROLL | LBS_NOTIFY | LBS_NOINTEGRALHEIGHT,
              WS_EX_CLIENTEDGE, 16, 72, 604, 378, IDC_HIST_LIST);

    make_ctrl(p, "BUTTON", "复制选中备注", WS_TABSTOP, 0, 16, 460, 110, 27, IDC_HIST_COPY_RMK);
    make_ctrl(p, "BUTTON", "复制选中金额", WS_TABSTOP, 0, 134, 460, 110, 27, IDC_HIST_COPY_AMT);
    make_ctrl(p, "BUTTON", "删除选中", WS_TABSTOP, 0, 252, 460, 88, 27, IDC_HIST_DELETE);
    make_ctrl(p, "BUTTON", "清空全部", WS_TABSTOP, 0, 532, 460, 88, 27, IDC_HIST_CLEAR);
}

static void build_lab_page(HWND p) {
    HWND hTitle = make_ctrl(p, "STATIC", "实验室", 0, 0, 16, 12, 120, 22, 0);
    set_font(hTitle, g_fontTitle);

    make_ctrl(p, "BUTTON", "实验性功能开关（独立保存，恢复默认设置时不重置）", BS_GROUPBOX, 0, 14, 42, 606, 232, 0);

    HWND c1 = make_ctrl(p, "BUTTON", "哈夫币单位自动识别", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 30, 74, 260, 22, IDC_LAB_AUTO_UNIT);
    set_font(c1, g_fontBold);
    make_ctrl(p, "STATIC", "输入 53M、530K、1.2B 等带后缀数字时，自动切换对应单位并提取数值。", 0, 0, 48, 98, 556, 18, 0);

    HWND c2 = make_ctrl(p, "BUTTON", "显示特殊金皮选项", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 30, 136, 260, 22, IDC_LAB_SPEC_GOLD);
    set_font(c2, g_fontBold);
    make_ctrl(p, "STATIC", "在进阶折算的皮肤层中启用「特殊金皮」独立多选（飞虎、铁面判官、蛟龙突击队等）。", 0, 0, 48, 160, 556, 18, 0);

    HWND c3 = make_ctrl(p, "BUTTON", "显示常规金皮选项", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 30, 198, 260, 22, IDC_LAB_GOLD);
    set_font(c3, g_fontBold);
    make_ctrl(p, "STATIC", "在进阶折算的皮肤层中启用「金皮」多选（含各赛季通行证与联动金皮目录）。", 0, 0, 48, 222, 556, 18, 0);
}

static void build_settings_page(HWND p) {
    make_ctrl(p, "BUTTON", "启动与默认值", BS_GROUPBOX, 0, 14, 10, 606, 114, 0);
    make_ctrl(p, "STATIC", "默认启动页:", 0, 0, 28, 34, 74, 18, 0);
    HWND cbStart = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 104, 30, 106, 100, IDC_SET_START_PAGE);
    combo_add(cbStart, "纯币折算"); combo_add(cbStart, "进阶折算");

    make_ctrl(p, "STATIC", "默认单位:", 0, 0, 228, 34, 62, 18, 0);
    HWND cbDefU = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 292, 30, 92, 120, IDC_SET_DEF_UNIT);
    combo_add(cbDefU, "无"); combo_add(cbDefU, "K(千)"); combo_add(cbDefU, "M(百万)"); combo_add(cbDefU, "B(十亿)");

    make_ctrl(p, "STATIC", "默认比例 1:", 0, 0, 402, 34, 72, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 476, 30, 92, 22, IDC_SET_DEF_RATE);
    make_ctrl(p, "STATIC", "万", 0, 0, 574, 34, 20, 18, 0);

    make_ctrl(p, "STATIC", "默认单价 — A大子弹:", 0, 0, 28, 68, 122, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 152, 64, 54, 22, IDC_SET_DEF_ABIG);
    make_ctrl(p, "STATIC", "元/发   六套:", 0, 0, 210, 68, 80, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 292, 64, 54, 22, IDC_SET_DEF_TIER6);
    make_ctrl(p, "STATIC", "元/套   红弹:", 0, 0, 350, 68, 80, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 432, 64, 54, 22, IDC_SET_DEF_REDAMMO);
    make_ctrl(p, "STATIC", "元/组", 0, 0, 490, 68, 40, 18, 0);
    make_ctrl(p, "STATIC", "配置自动保存至本机配置文件，启动与重置时自动应用。", 0, 0, 28, 96, 560, 18, 0);

    make_ctrl(p, "BUTTON", "折算与备注格式", BS_GROUPBOX, 0, 14, 130, 606, 114, 0);
    make_ctrl(p, "STATIC", "小数位数:", 0, 0, 28, 154, 62, 18, 0);
    HWND cbPrec = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 92, 150, 90, 100, IDC_SET_PREC);
    combo_add(cbPrec, "2位小数"); combo_add(cbPrec, "1位小数"); combo_add(cbPrec, "取整");

    make_ctrl(p, "STATIC", "取整方式:", 0, 0, 198, 154, 62, 18, 0);
    HWND cbRnd = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 262, 150, 96, 100, IDC_SET_ROUND);
    combo_add(cbRnd, "四舍五入"); combo_add(cbRnd, "向下取整"); combo_add(cbRnd, "向上取整");

    make_ctrl(p, "STATIC", "分隔符:", 0, 0, 378, 154, 50, 18, 0);
    HWND cbSep = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 430, 150, 96, 120, IDC_SET_SEP);
    combo_add(cbSep, "竖线 |"); combo_add(cbSep, "斜杠 /"); combo_add(cbSep, "空格"); combo_add(cbSep, "换行");

    make_ctrl(p, "STATIC", "", 0, 0, 28, 186, 578, 18, IDC_SET_SAMPLE);
    make_ctrl(p, "BUTTON", "备注附带特殊物品单价（如 A大子弹:10发(0.5元/发)）", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 28, 212, 420, 20, IDC_SET_INC_PRICE);

    make_ctrl(p, "BUTTON", "历史记录与维护", BS_GROUPBOX, 0, 14, 250, 606, 90, 0);
    make_ctrl(p, "BUTTON", "复制时自动保存历史", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 28, 274, 170, 20, IDC_SET_AUTO_HIST);
    make_ctrl(p, "STATIC", "历史保留上限:", 0, 0, 218, 276, 86, 18, 0);
    HWND cbLim = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 308, 272, 86, 100, IDC_SET_HIST_LIMIT);
    combo_add(cbLim, "20条"); combo_add(cbLim, "50条"); combo_add(cbLim, "100条");

    make_ctrl(p, "BUTTON", "清空历史", WS_TABSTOP, 0, 28, 304, 96, 26, IDC_SET_CLEAR_HIST);
    make_ctrl(p, "BUTTON", "恢复默认设置", WS_TABSTOP, 0, 134, 304, 114, 26, IDC_SET_RESET_DEF);

    make_ctrl(p, "BUTTON", "关于", BS_GROUPBOX, 0, 14, 346, 606, 146, 0);
    HWND hAboutTitle = make_ctrl(p, "STATIC", "哈夫币折算器  V1.0", 0, 0, 28, 368, 300, 20, 0);
    set_font(hAboutTitle, g_fontBold);
    make_ctrl(p, "STATIC", "运行架构：x86", 0, 0, 28, 394, 578, 18, 0);
    make_ctrl(p, "STATIC", "所有折算均在本机离线完成，不联网、不收集任何个人数据。", 0, 0, 28, 418, 578, 18, 0);
    make_ctrl(p, "STATIC", "历史记录与偏好设置仅保存在本机。", 0, 0, 28, 440, 578, 18, 0);
    make_ctrl(p, "STATIC", "天空属于哈夫克！", 0, 0, 28, 464, 578, 18, 0);
}

/* ==================== XP Luna Toolbar & Explorer Task Pane ==================== */

static void init_task_links(void) {
    g_taskLinkCount = 0;

    /* Card 1: 导航任务 (y = 46..218) */
    static const char *navLabels[5] = {"纯币折算", "进阶折算", "折算历史", "实验室", "设置"};
    static const int navCmds[5] = {IDM_VIEW_PURE, IDM_VIEW_ADV, IDM_VIEW_HIST, IDM_VIEW_LAB, IDM_VIEW_SETTINGS};
    for (int i = 0; i < 5; i++) {
        TaskLink *tl = &g_taskLinks[g_taskLinkCount++];
        tl->rc.left = 18;
        tl->rc.top = 78 + i * 27;
        tl->rc.right = SIDEBAR_W - 18;
        tl->rc.bottom = tl->rc.top + 23;
        tl->cmd_id = navCmds[i];
        tl->page_idx = i;
        tl->label = navLabels[i];
    }

    /* Card 2: 快捷操作 (y = 230..392) */
    static const char *actLabels[5] = {"复制折算金额", "复制交易备注", "重置当前页面", "切换窗口置顶", "关于本软件..."};
    static const int actCmds[5] = {IDM_EDIT_COPY_AMOUNT, IDM_EDIT_COPY_REMARK, IDM_FILE_RESET, IDM_FILE_TOPMOST, IDM_HELP_ABOUT};
    for (int i = 0; i < 5; i++) {
        TaskLink *tl = &g_taskLinks[g_taskLinkCount++];
        tl->rc.left = 18;
        tl->rc.top = 262 + i * 25;
        tl->rc.right = SIDEBAR_W - 18;
        tl->rc.bottom = tl->rc.top + 21;
        tl->cmd_id = actCmds[i];
        tl->page_idx = -1;
        tl->label = actLabels[i];
    }
}

static void draw_xp_task_card(HDC hdc, int x, int y, int w, int h, const char *title_u8) {
    /* Outer white rounded card frame */
    RECT body = {x, y + 24, x + w, y + h};
    HBRUSH brBody = CreateSolidBrush(CLR_LUNA_CARD_BG);
    FillRect(hdc, &body, brBody);
    DeleteObject(brBody);

    /* Card header horizontal gradient #FFFFFF -> #C6D3F7 */
    RECT hdr = {x, y, x + w, y + 24};
    fill_grad_h(hdc, &hdr, RGB(255, 255, 255), RGB(198, 211, 247));

    /* Crisp white border */
    HPEN penW = CreatePen(PS_SOLID, 1, RGB(255, 255, 255));
    HPEN oldP = (HPEN)SelectObject(hdc, penW);
    MoveToEx(hdc, x, y, NULL); LineTo(hdc, x + w - 1, y); LineTo(hdc, x + w - 1, y + h - 1);
    LineTo(hdc, x, y + h - 1); LineTo(hdc, x, y);
    SelectObject(hdc, oldP);
    DeleteObject(penW);

    /* Header title in Luna Explorer Blue */
    WCHAR wTitle[64];
    u8_to_w(title_u8, wTitle, 64);
    SetBkMode(hdc, TRANSPARENT);
    SetTextColor(hdc, CLR_LUNA_LINK);
    HFONT oldF = (HFONT)SelectObject(hdc, g_fontBold);
    RECT tr = {x + 10, y + 4, x + w - 8, y + 22};
    DrawTextW(hdc, wTitle, -1, &tr, DT_LEFT | DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX);
    SelectObject(hdc, oldF);
}

static void draw_xp_chrome(HDC hdc, int width, int height) {
    /* 1. Classic Windows XP Luna Rebar / Toolbar Strip directly under the Menu Bar */
    RECT tbRc = {0, 0, width, TOOLBAR_H - 1};
    fill_grad_v(hdc, &tbRc, RGB(250, 249, 244), RGB(230, 227, 212));

    HPEN penHi = CreatePen(PS_SOLID, 1, RGB(255, 255, 255));
    HPEN penSh = CreatePen(PS_SOLID, 1, RGB(172, 168, 153));
    HPEN oldP = (HPEN)SelectObject(hdc, penHi);
    MoveToEx(hdc, 0, 0, NULL); LineTo(hdc, width, 0);
    SelectObject(hdc, penSh);
    MoveToEx(hdc, 0, TOOLBAR_H - 1, NULL); LineTo(hdc, width, TOOLBAR_H - 1);

    /* Subtle rebar drag gripper dots on left edge + etched vertical separator between groups */
    for (int gy = 7; gy <= 25; gy += 4) {
        RECT dotS = {5, gy, 7, gy + 2};
        RECT dotH = {6, gy + 1, 8, gy + 3};
        HBRUSH bS = CreateSolidBrush(RGB(160, 158, 145));
        FillRect(hdc, &dotH, g_brWhite);
        FillRect(hdc, &dotS, bS);
        DeleteObject(bS);
    }
    MoveToEx(hdc, 267, 6, NULL); LineTo(hdc, 267, TOOLBAR_H - 6);
    SelectObject(hdc, penHi);
    MoveToEx(hdc, 268, 6, NULL); LineTo(hdc, 268, TOOLBAR_H - 6);

    SelectObject(hdc, oldP);
    DeleteObject(penHi);
    DeleteObject(penSh);

    /* 2. Iconic Windows XP Explorer Left Blue Gradient Task Pane (#7BA2E7 -> #6375D6) */
    RECT sideRc = {0, TOOLBAR_H, SIDEBAR_W, height - STATUS_H};
    fill_grad_v(hdc, &sideRc, RGB(123, 162, 231), RGB(99, 117, 214));

    /* Subtle divider line between Task Pane and Luna Beige workspace */
    HPEN penDiv = CreatePen(PS_SOLID, 1, RGB(78, 102, 180));
    oldP = (HPEN)SelectObject(hdc, penDiv);
    MoveToEx(hdc, SIDEBAR_W - 1, TOOLBAR_H, NULL);
    LineTo(hdc, SIDEBAR_W - 1, height - STATUS_H);
    SelectObject(hdc, oldP);
    DeleteObject(penDiv);

    /* Task Cards */
    draw_xp_task_card(hdc, 11, 46, SIDEBAR_W - 22, 174, "折算与导航");
    draw_xp_task_card(hdc, 11, 232, SIDEBAR_W - 22, 162, "快捷操作");
    draw_xp_task_card(hdc, 11, 406, SIDEBAR_W - 22, 118, "应用信息");

    /* Draw clickable task links inside Card 1 & Card 2 */
    HFONT oldF;
    for (int i = 0; i < g_taskLinkCount; i++) {
        const TaskLink *tl = &g_taskLinks[i];
        int active = (tl->page_idx >= 0 && tl->page_idx == g_currentPage);
        int hovered = (i == g_hoverLink);

        if (active) {
            HBRUSH brAct = CreateSolidBrush(RGB(255, 255, 255));
            FillRect(hdc, &tl->rc, brAct);
            DeleteObject(brAct);
            HBRUSH brPill = CreateSolidBrush(CLR_LUNA_ORANGE);
            RECT pill = {tl->rc.left, tl->rc.top, tl->rc.left + 4, tl->rc.bottom};
            FillRect(hdc, &pill, brPill);
            DeleteObject(brPill);
        }

        WCHAR wLbl[64];
        u8_to_w(tl->label, wLbl, 64);
        SetBkMode(hdc, TRANSPARENT);
        SetTextColor(hdc, active ? CLR_LUNA_NAVY : (hovered ? CLR_LUNA_LINK_HOV : CLR_LUNA_LINK));
        HFONT useF = active ? g_fontBold : (hovered ? g_fontUnderline : g_fontUi);
        oldF = (HFONT)SelectObject(hdc, useF);
        RECT tr = tl->rc;
        tr.left += 10;
        DrawTextW(hdc, wLbl, -1, &tr, DT_LEFT | DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX);
        SelectObject(hdc, oldF);
    }

    /* Card 3: App info text */
    static const char *plaque[4] = {
        "哈夫币折算器 V1.0",
        "运行架构：x86",
        "本机离线运行",
        "天空属于哈夫克！"
    };
    SetBkMode(hdc, TRANSPARENT);
    for (int i = 0; i < 4; i++) {
        WCHAR wp[64];
        u8_to_w(plaque[i], wp, 64);
        SetTextColor(hdc, (i == 0) ? CLR_LUNA_NAVY : ((i == 3) ? CLR_LUNA_LINK : CLR_LUNA_TEXT));
        oldF = (HFONT)SelectObject(hdc, (i == 0) ? g_fontBold : g_fontUi);
        RECT pr = {21, 438 + i * 20, SIDEBAR_W - 18, 458 + i * 20};
        DrawTextW(hdc, wp, -1, &pr, DT_LEFT | DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX);
        SelectObject(hdc, oldF);
    }
}

static HMENU create_main_menu(void) {
    HMENU hBar = CreateMenu();
    HMENU hFile = CreatePopupMenu();
    HMENU hView = CreatePopupMenu();
    HMENU hEdit = CreatePopupMenu();
    HMENU hHelp = CreatePopupMenu();

    WCHAR w[64];
    u8_to_w("重置当前页(&R)\tCtrl+Shift+R", w, 64); AppendMenuW(hFile, MF_STRING, IDM_FILE_RESET, w);
    u8_to_w("窗口置顶(&T)\tCtrl+Shift+T", w, 64); AppendMenuW(hFile, MF_STRING, IDM_FILE_TOPMOST, w);
    AppendMenuW(hFile, MF_SEPARATOR, 0, NULL);
    u8_to_w("退出(&X)", w, 64); AppendMenuW(hFile, MF_STRING, IDM_FILE_EXIT, w);

    u8_to_w("纯币折算\tCtrl+1", w, 64); AppendMenuW(hView, MF_STRING, IDM_VIEW_PURE, w);
    u8_to_w("进阶折算\tCtrl+2", w, 64); AppendMenuW(hView, MF_STRING, IDM_VIEW_ADV, w);
    u8_to_w("折算历史\tCtrl+3", w, 64); AppendMenuW(hView, MF_STRING, IDM_VIEW_HIST, w);
    u8_to_w("实验室\tCtrl+4", w, 64); AppendMenuW(hView, MF_STRING, IDM_VIEW_LAB, w);
    u8_to_w("设置\tCtrl+5", w, 64); AppendMenuW(hView, MF_STRING, IDM_VIEW_SETTINGS, w);

    u8_to_w("复制金额\tCtrl+Shift+C", w, 64); AppendMenuW(hEdit, MF_STRING, IDM_EDIT_COPY_AMOUNT, w);
    u8_to_w("复制备注\tCtrl+Alt+C", w, 64); AppendMenuW(hEdit, MF_STRING, IDM_EDIT_COPY_REMARK, w);

    u8_to_w("关于哈夫币折算器(&A)...", w, 64); AppendMenuW(hHelp, MF_STRING, IDM_HELP_ABOUT, w);

    u8_to_w("文件(&F)", w, 64); AppendMenuW(hBar, MF_POPUP, (UINT_PTR)hFile, w);
    u8_to_w("查看(&V)", w, 64); AppendMenuW(hBar, MF_POPUP, (UINT_PTR)hView, w);
    u8_to_w("编辑(&E)", w, 64); AppendMenuW(hBar, MF_POPUP, (UINT_PTR)hEdit, w);
    u8_to_w("帮助(&H)", w, 64); AppendMenuW(hBar, MF_POPUP, (UINT_PTR)hHelp, w);
    return hBar;
}

static int hit_test_task_link(int x, int y) {
    POINT pt = {x, y};
    for (int i = 0; i < g_taskLinkCount; i++) {
        if (PtInRect(&g_taskLinks[i].rc, pt)) return i;
    }
    return -1;
}

/* ==================== Main Window Proc ==================== */

static LRESULT CALLBACK MainWndProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam) {
    switch (msg) {
        case WM_CREATE: {
            g_hwndMain = hwnd;
            g_brCanvas = CreateSolidBrush(CLR_LUNA_CANVAS);
            g_brWhite = CreateSolidBrush(CLR_LUNA_WHITE);
            g_fontUi = (HFONT)GetStockObject(DEFAULT_GUI_FONT);

            LOGFONTW lf;
            GetObjectW(g_fontUi, sizeof(lf), &lf);
            lf.lfWeight = FW_BOLD;
            g_fontBold = CreateFontIndirectW(&lf);

            lf.lfWeight = FW_NORMAL;
            lf.lfUnderline = TRUE;
            g_fontUnderline = CreateFontIndirectW(&lf);

            lf.lfUnderline = FALSE;
            lf.lfWeight = FW_BOLD;
            lf.lfHeight = -15;
            g_fontTitle = CreateFontIndirectW(&lf);

            lf.lfHeight = -32;
            g_fontBigRmb = CreateFontIndirectW(&lf);

            init_task_links();

            /* Compact Windows XP Luna Rebar Toolbar Buttons (no duplicate app title!) */
            make_ctrl(hwnd, "BUTTON", "复制金额", WS_TABSTOP | BS_OWNERDRAW, 0, 14, 4, 76, 25, IDC_TB_COPY_AMT);
            make_ctrl(hwnd, "BUTTON", "复制备注", WS_TABSTOP | BS_OWNERDRAW, 0, 95, 4, 76, 25, IDC_TB_COPY_RMK);
            make_ctrl(hwnd, "BUTTON", "重置当前页", WS_TABSTOP | BS_OWNERDRAW, 0, 176, 4, 84, 25, IDC_HDR_RESET);
            make_ctrl(hwnd, "BUTTON", "窗口置顶", WS_TABSTOP | BS_OWNERDRAW, 0, 275, 4, 76, 25, IDC_HDR_TOPMOST);
            make_ctrl(hwnd, "BUTTON", "关于", WS_TABSTOP | BS_OWNERDRAW, 0, 356, 4, 54, 25, IDC_TB_ABOUT);

            /* UltraISO-style Sunken Live Readout Field on Right of Toolbar */
            HWND hRead = make_ctrl(hwnd, "STATIC", " 纯币折算：等待输入", SS_LEFT | SS_CENTERIMAGE | SS_NOPREFIX,
                                   WS_EX_STATICEDGE, WIN_CLIENT_W - 232, 5, 222, 23, IDC_TB_READOUT);
            set_font(hRead, g_fontBold);

            for (int i = 0; i < 5; i++) {
                g_pages[i] = create_page();
            }
            build_pure_page(g_pages[0]);
            build_adv_page(g_pages[1]);
            build_history_page(g_pages[2]);
            build_lab_page(g_pages[3]);
            build_settings_page(g_pages[4]);

            /* Native ComCtl32 v6 Status Bar */
            g_hwndStatus = CreateWindowExW(0, STATUSCLASSNAMEW, L"", WS_CHILD | WS_VISIBLE,
                                           0, 0, 0, 0, hwnd, (HMENU)(INT_PTR)IDC_STATUS_BAR, g_hInst, NULL);
            int parts[2] = {630, -1};
            SendMessageW(g_hwndStatus, SB_SETPARTS, 2, (LPARAM)parts);
            WCHAR wRight[64];
            u8_to_w("本地离线 · x86", wRight, 64);
            SendMessageW(g_hwndStatus, SB_SETTEXTW, 1, (LPARAM)wRight);
            show_status("纯本地离线运行 · Ctrl+1~5 切页 · Ctrl+Shift+C 复制金额 · Ctrl+Alt+C 复制备注", 0);

            sync_all_ui();
            select_page(g_state.start_page);
            return 0;
        }

        case WM_ERASEBKGND:
            return 1;

        case WM_PAINT: {
            PAINTSTRUCT ps;
            HDC hdc = BeginPaint(hwnd, &ps);
            RECT rc;
            GetClientRect(hwnd, &rc);
            draw_xp_chrome(hdc, rc.right - rc.left, rc.bottom - rc.top);
            EndPaint(hwnd, &ps);
            return 0;
        }

        case WM_CTLCOLORSTATIC: {
            int id = GetDlgCtrlID((HWND)lParam);
            if (id == IDC_TB_READOUT) {
                SetBkColor((HDC)wParam, CLR_LUNA_WHITE);
                SetTextColor((HDC)wParam, CLR_LUNA_NAVY);
                return (LRESULT)g_brWhite;
            }
            break;
        }

        case WM_DRAWITEM: {
            const DRAWITEMSTRUCT *dis = (const DRAWITEMSTRUCT *)lParam;
            if (!dis) break;
            if (dis->CtlID == IDC_HDR_TOPMOST) {
                draw_luna_owner_button(dis, 1, g_topmost);
                return TRUE;
            }
            if (dis->CtlID == IDC_HDR_RESET || dis->CtlID == IDC_TB_COPY_AMT ||
                dis->CtlID == IDC_TB_COPY_RMK || dis->CtlID == IDC_TB_ABOUT) {
                draw_luna_owner_button(dis, 1, 0);
                return TRUE;
            }
            break;
        }

        case WM_MOUSEMOVE: {
            int x = (int)(short)LOWORD(lParam);
            int y = (int)(short)HIWORD(lParam);
            int hit = hit_test_task_link(x, y);
            if (hit != g_hoverLink) {
                g_hoverLink = hit;
                RECT sideRc = {0, TOOLBAR_H, SIDEBAR_W, WIN_CLIENT_H - STATUS_H};
                InvalidateRect(hwnd, &sideRc, FALSE);
            }
            return 0;
        }

        case WM_SETCURSOR: {
            if (LOWORD(lParam) == 1 /* HTCLIENT */ && g_hoverLink >= 0) {
                SetCursor(LoadCursorW(NULL, (LPCWSTR)IDC_HAND));
                return TRUE;
            }
            break;
        }

        case WM_LBUTTONDOWN: {
            int x = (int)(short)LOWORD(lParam);
            int y = (int)(short)HIWORD(lParam);
            int hit = hit_test_task_link(x, y);
            if (hit >= 0) {
                PostMessageW(hwnd, WM_COMMAND, (WPARAM)g_taskLinks[hit].cmd_id, 0);
            }
            return 0;
        }

        case WM_SIZE:
            if (g_hwndStatus) SendMessageW(g_hwndStatus, WM_SIZE, 0, 0);
            return 0;

        case WM_TIMER:
            if (wParam == TIMER_STATUS_ID) {
                KillTimer(hwnd, TIMER_STATUS_ID);
                show_status("纯本地离线运行 · Ctrl+1~5 切页 · Ctrl+Shift+C 复制金额 · Ctrl+Alt+C 复制备注", 0);
            }
            return 0;

        case WM_COMMAND:
            switch (LOWORD(wParam)) {
                case IDC_HDR_TOPMOST:
                case IDM_FILE_TOPMOST: do_toggle_topmost(); break;
                case IDC_HDR_RESET:
                case IDM_FILE_RESET: do_reset_current(); break;
                case IDM_FILE_EXIT: PostMessageW(hwnd, WM_CLOSE, 0, 0); break;
                case IDM_VIEW_PURE: select_page(0); break;
                case IDM_VIEW_ADV: select_page(1); break;
                case IDM_VIEW_HIST: select_page(2); break;
                case IDM_VIEW_LAB: select_page(3); break;
                case IDM_VIEW_SETTINGS: select_page(4); break;
                case IDC_TB_COPY_AMT:
                case IDM_EDIT_COPY_AMOUNT:
                    if (g_currentPage == 0) do_pure_copy_amount();
                    else if (g_currentPage == 1) do_adv_copy_amount();
                    break;
                case IDC_TB_COPY_RMK:
                case IDM_EDIT_COPY_REMARK:
                    if (g_currentPage == 0) do_pure_copy_remark();
                    else if (g_currentPage == 1) do_adv_copy_remark();
                    break;
                case IDC_TB_ABOUT:
                case IDM_HELP_ABOUT: show_about_dialog(); break;
            }
            return 0;

        case WM_DESTROY:
            if (g_brCanvas) DeleteObject(g_brCanvas);
            if (g_brWhite) DeleteObject(g_brWhite);
            if (g_fontBold) DeleteObject(g_fontBold);
            if (g_fontUnderline) DeleteObject(g_fontUnderline);
            if (g_fontTitle) DeleteObject(g_fontTitle);
            if (g_fontBigRmb) DeleteObject(g_fontBigRmb);
            PostQuitMessage(0);
            return 0;
    }
    return DefWindowProcW(hwnd, msg, wParam, lParam);
}

int WINAPI WinMain(HINSTANCE hInstance, HINSTANCE hPrevInstance, LPSTR lpCmdLine, int nCmdShow) {
    (void)hPrevInstance;
    (void)lpCmdLine;
    g_hInst = hInstance;

    INITCOMMONCONTROLSEX icc;
    icc.dwSize = sizeof(icc);
    icc.dwICC = ICC_WIN95_CLASSES | ICC_STANDARD_CLASSES;
    InitCommonControlsEx(&icc);

    init_ini_path();
    load_all_state();

    WNDCLASSW wc;
    crt_memset(&wc, 0, sizeof(wc));
    wc.lpfnWndProc = MainWndProc;
    wc.hInstance = hInstance;
    wc.hIcon = LoadIconW(hInstance, MAKEINTRESOURCEW(IDI_APP_ICON));
    wc.hCursor = LoadCursorW(NULL, (LPCWSTR)IDC_ARROW);
    wc.hbrBackground = NULL;
    wc.lpszClassName = APP_CLASS_NAME;
    RegisterClassW(&wc);

    WNDCLASSW wcPage;
    crt_memset(&wcPage, 0, sizeof(wcPage));
    wcPage.lpfnWndProc = PageProc;
    wcPage.hInstance = hInstance;
    wcPage.hCursor = LoadCursorW(NULL, (LPCWSTR)IDC_ARROW);
    wcPage.hbrBackground = NULL;
    wcPage.lpszClassName = PAGE_CLASS_NAME;
    RegisterClassW(&wcPage);

    WNDCLASSW wcSkin;
    crt_memset(&wcSkin, 0, sizeof(wcSkin));
    wcSkin.lpfnWndProc = SkinDlgProc;
    wcSkin.hInstance = hInstance;
    wcSkin.hCursor = LoadCursorW(NULL, (LPCWSTR)IDC_ARROW);
    wcSkin.hbrBackground = (HBRUSH)(COLOR_3DFACE + 1);
    wcSkin.lpszClassName = SKIN_CLASS_NAME;
    RegisterClassW(&wcSkin);

    DWORD style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX | WS_CLIPCHILDREN;
    RECT rc = {0, 0, WIN_CLIENT_W, WIN_CLIENT_H};
    AdjustWindowRect(&rc, style, TRUE);
    int winW = rc.right - rc.left;
    int winH = rc.bottom - rc.top;
    int scrW = GetSystemMetrics(SM_CXSCREEN);
    int scrH = GetSystemMetrics(SM_CYSCREEN);

    WCHAR wTitle[64];
    u8_to_w("哈夫币折算器", wTitle, 64);

    HWND hwnd = CreateWindowExW(0, APP_CLASS_NAME, wTitle, style,
                                (scrW - winW) / 2, (scrH - winH) / 2, winW, winH,
                                NULL, create_main_menu(), hInstance, NULL);
    if (!hwnd) return 1;

    ShowWindow(hwnd, nCmdShow);
    UpdateWindow(hwnd);

    ACCEL accels[] = {
        {FCONTROL | FVIRTKEY, '1', IDM_VIEW_PURE},
        {FCONTROL | FVIRTKEY, '2', IDM_VIEW_ADV},
        {FCONTROL | FVIRTKEY, '3', IDM_VIEW_HIST},
        {FCONTROL | FVIRTKEY, '4', IDM_VIEW_LAB},
        {FCONTROL | FVIRTKEY, '5', IDM_VIEW_SETTINGS},
        {FCONTROL | FSHIFT | FVIRTKEY, 'C', IDM_EDIT_COPY_AMOUNT},
        {FCONTROL | FALT | FVIRTKEY, 'C', IDM_EDIT_COPY_REMARK},
        {FCONTROL | FSHIFT | FVIRTKEY, 'R', IDM_FILE_RESET},
        {FCONTROL | FSHIFT | FVIRTKEY, 'T', IDM_FILE_TOPMOST}
    };
    HACCEL hAccel = CreateAcceleratorTableW(accels, (int)(sizeof(accels) / sizeof(accels[0])));

    MSG msg;
    while (GetMessageW(&msg, NULL, 0, 0) > 0) {
        if (hAccel && TranslateAcceleratorW(hwnd, hAccel, &msg)) continue;
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }

    if (hAccel) DestroyAcceleratorTable(hAccel);
    return (int)msg.wParam;
}
