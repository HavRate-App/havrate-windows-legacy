#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <commctrl.h>

#include "havoc_core.h"
#include "win_crt.h"
#include "resource.h"

/*
 * Dual-target native Win32 Classic shell (zero CRT / zero msvcrt.dll / zero libgcc):
 *   - HAVRATE_ANSI_GBK defined:  100% ANSI 'A' Win32 APIs + GBK (CP936) strings
 *     -> Boots natively on bare August 1995 Windows 95 RTM, Windows 98 / 98 SE / ME!
 *   - Default (Unicode):         100% Unicode 'W' Win32 APIs + pure-C UTF-8<->UTF-16
 *     -> Boots natively on bare Windows NT 4.0 / 2000 / XP / Vista / 7 / 10 / 11 (any locale)!
 */
#ifdef HAVRATE_ANSI_GBK
  typedef char   TSTR;
  #define T(s)   s
  #define APP_CLASS_NAME           "HavRateWin9xClassicWnd"
  #define PAGE_CLASS_NAME          "HavRateClassicPage"
  #define SKIN_CLASS_NAME          "HavRateWin9xSkinDlg"
  #define W_SendMessage            SendMessageA
  #define W_PostMessage            PostMessageA
  #define W_DefWindowProc          DefWindowProcA
  #define W_GetMessage             GetMessageA
  #define W_DispatchMessage        DispatchMessageA
  #define W_TranslateAccelerator   TranslateAcceleratorA
  #define W_CreateAcceleratorTable CreateAcceleratorTableA
  #define W_CreateWindowEx         CreateWindowExA
  #define W_RegisterClass          RegisterClassA
  #define W_WNDCLASS               WNDCLASSA
  #define W_LoadIcon               LoadIconA
  #define W_LoadCursor             LoadCursorA
  #define W_MAKEINTRESOURCE        MAKEINTRESOURCEA
  #define W_IDC_ARROW              ((LPCSTR)IDC_ARROW)
  #define W_LOGFONT                LOGFONTA
  #define W_GetObject              GetObjectA
  #define W_CreateFontIndirect     CreateFontIndirectA
  #define W_TCITEM                 TCITEMA
  #define W_TCM_INSERTITEM         TCM_INSERTITEMA
  #define W_WC_TABCONTROL          WC_TABCONTROLA
  #define W_STATUSCLASSNAME        STATUSCLASSNAMEA
  #define W_SB_SETTEXT             SB_SETTEXTA
  #define W_MessageBox             MessageBoxA
  #define W_AppendMenu             AppendMenuA
  #define W_TextOut                TextOutA
  #define W_SetDlgItemText         SetDlgItemTextA
  #define W_GetDlgItemText         GetDlgItemTextA
  #define W_GetModuleFileName      GetModuleFileNameA
  #define W_CreateFile             CreateFileA
  #define W_GetEnvironmentVariable GetEnvironmentVariableA
  #define W_CreateDirectory        CreateDirectoryA
  #define W_WritePrivateProfileString WritePrivateProfileStringA
  #define W_GetPrivateProfileString   GetPrivateProfileStringA
  #define W_GetPrivateProfileInt      GetPrivateProfileIntA
#else
  typedef WCHAR  TSTR;
  #define T(s)   L##s
  #define APP_CLASS_NAME           L"HavRateWin9xClassicWnd"
  #define PAGE_CLASS_NAME          L"HavRateClassicPage"
  #define SKIN_CLASS_NAME          L"HavRateWin9xSkinDlg"
  #define W_SendMessage            SendMessageW
  #define W_PostMessage            PostMessageW
  #define W_DefWindowProc          DefWindowProcW
  #define W_GetMessage             GetMessageW
  #define W_DispatchMessage        DispatchMessageW
  #define W_TranslateAccelerator   TranslateAcceleratorW
  #define W_CreateAcceleratorTable CreateAcceleratorTableW
  #define W_CreateWindowEx         CreateWindowExW
  #define W_RegisterClass          RegisterClassW
  #define W_WNDCLASS               WNDCLASSW
  #define W_LoadIcon               LoadIconW
  #define W_LoadCursor             LoadCursorW
  #define W_MAKEINTRESOURCE        MAKEINTRESOURCEW
  #define W_IDC_ARROW              ((LPCWSTR)IDC_ARROW)
  #define W_LOGFONT                LOGFONTW
  #define W_GetObject              GetObjectW
  #define W_CreateFontIndirect     CreateFontIndirectW
  #define W_TCITEM                 TCITEMW
  #define W_TCM_INSERTITEM         TCM_INSERTITEMW
  #define W_WC_TABCONTROL          WC_TABCONTROLW
  #define W_STATUSCLASSNAME        STATUSCLASSNAMEW
  #define W_SB_SETTEXT             SB_SETTEXTW
  #define W_MessageBox             MessageBoxW
  #define W_AppendMenu             AppendMenuW
  #define W_TextOut                TextOutW
  #define W_SetDlgItemText         SetDlgItemTextW
  #define W_GetDlgItemText         GetDlgItemTextW
  #define W_GetModuleFileName      GetModuleFileNameW
  #define W_CreateFile             CreateFileW
  #define W_GetEnvironmentVariable GetEnvironmentVariableW
  #define W_CreateDirectory        CreateDirectoryW
  #define W_WritePrivateProfileString WritePrivateProfileStringW
  #define W_GetPrivateProfileString   GetPrivateProfileStringW
  #define W_GetPrivateProfileInt      GetPrivateProfileIntW
#endif

#define TIMER_STATUS_ID 9001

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

static AppState g_state;
static HistoryItem g_histScratch[HAVOC_MAX_HISTORY];
static HINSTANCE g_hInst = NULL;
static HWND g_hwndMain = NULL;
static HWND g_hwndTab = NULL;
static HWND g_hwndStatus = NULL;
static HWND g_pages[5] = {NULL, NULL, NULL, NULL, NULL};
static HFONT g_fontUi = NULL;
static HFONT g_fontBold = NULL;
static HFONT g_fontBigRmb = NULL;
static HBRUSH g_brFace = NULL;
static HBRUSH g_brWindow = NULL;
static int g_currentTab = 0;
static int g_syncing = 0;
static int g_topmost = 0;
static TSTR g_iniPath[MAX_PATH] = {0};
static char g_pureRmbCache[64] = {0};
static char g_advRmbCache[64] = {0};

/* Filtered history indices currently displayed in IDC_HIST_LIST */
static int g_histMap[HAVOC_MAX_HISTORY];
static int g_histMapCount = 0;

/* Modal skin picker state */
static SkinCategory g_skinCat = SKIN_RED;
static int g_skinVisibleIdx[HAVOC_MAX_SKINS];
static int g_skinVisibleCount = 0;
static int g_skinModalDone = 0;

/* ==================== Dual ANSI (GBK) / Unicode Helpers ==================== */

static void str_to_tstr(const char *s, TSTR *out, int out_cap) {
    if (!out || out_cap <= 0) return;
    if (!s || !s[0]) {
        out[0] = 0;
        return;
    }
#ifdef HAVRATE_ANSI_GBK
    crt_strncpy(out, s, (size_t)(out_cap - 1));
    out[out_cap - 1] = '\0';
#else
    crt_utf8_to_utf16(s, (uint16_t *)out, out_cap);
#endif
}

static void tstr_to_str(const TSTR *t, char *out, int out_cap) {
    if (!out || out_cap <= 0) return;
    if (!t || !t[0]) {
        out[0] = '\0';
        return;
    }
#ifdef HAVRATE_ANSI_GBK
    crt_strncpy(out, t, (size_t)(out_cap - 1));
    out[out_cap - 1] = '\0';
#else
    crt_utf16_to_utf8((const uint16_t *)t, out, out_cap);
#endif
}

static void set_ctrl_utf8(HWND parent, int id, const char *text) {
    TSTR buf[2048];
    str_to_tstr(text, buf, (int)(sizeof(buf) / sizeof(buf[0])));
    W_SetDlgItemText(parent, id, buf);
}

static void set_ctrl_multiline_utf8(HWND parent, int id, const char *text) {
    char crlf[2048];
    size_t j = 0;
    if (text) {
        for (size_t i = 0; text[i] && j + 2 < sizeof(crlf); i++) {
            if (text[i] == '\n' && (i == 0 || text[i - 1] != '\r')) {
                crlf[j++] = '\r';
            }
            crlf[j++] = text[i];
        }
    }
    crlf[j] = '\0';
    set_ctrl_utf8(parent, id, crlf);
}

static void get_ctrl_utf8(HWND parent, int id, char *out, int out_cap) {
    TSTR buf[1024];
    W_GetDlgItemText(parent, id, buf, (int)(sizeof(buf) / sizeof(buf[0])));
    tstr_to_str(buf, out, out_cap);
}

static void set_font_recursive(HWND hwnd, HFONT font) {
    W_SendMessage(hwnd, WM_SETFONT, (WPARAM)font, TRUE);
}

static HWND make_ctrl(HWND parent, const char *cls_ascii, const char *text_str,
                      DWORD style, DWORD exStyle, int x, int y, int w, int h, int id) {
    TSTR wcls[64], wtext[512];
    str_to_tstr(cls_ascii, wcls, 64);
    str_to_tstr(text_str ? text_str : "", wtext, 512);
    HWND hw = W_CreateWindowEx(exStyle, wcls, wtext, style | WS_CHILD | WS_VISIBLE,
                               x, y, w, h, parent, (HMENU)(INT_PTR)id, g_hInst, NULL);
    if (hw && g_fontUi) set_font_recursive(hw, g_fontUi);
    return hw;
}

static void combo_add_utf8(HWND cb, const char *text) {
    TSTR w[256];
    str_to_tstr(text, w, 256);
    W_SendMessage(cb, CB_ADDSTRING, 0, (LPARAM)w);
}

static void show_status(const char *msg, int temporary) {
    if (!g_hwndStatus) return;
    TSTR w[512];
    str_to_tstr(msg, w, 512);
    W_SendMessage(g_hwndStatus, W_SB_SETTEXT, 0, (LPARAM)w);
    if (temporary) {
        KillTimer(g_hwndMain, TIMER_STATUS_ID);
        SetTimer(g_hwndMain, TIMER_STATUS_ID, 2600, NULL);
    }
}

static int copy_utf8_to_clipboard(const char *text) {
    if (!text) return 0;
    if (!OpenClipboard(g_hwndMain)) return 0;
    EmptyClipboard();
#ifdef HAVRATE_ANSI_GBK
    size_t n = crt_strlen(text) + 1;
    HGLOBAL hMem = GlobalAlloc(GMEM_MOVEABLE, n);
    if (hMem) {
        char *ptr = (char *)GlobalLock(hMem);
        if (ptr) {
            crt_memcpy(ptr, text, n);
            GlobalUnlock(hMem);
            SetClipboardData(CF_TEXT, hMem);
        } else {
            GlobalFree(hMem);
        }
    }
#else
    WCHAR tmp[2048];
    int wlen = crt_utf8_to_utf16(text, (uint16_t *)tmp, 2048);
    if (wlen > 0) {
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
    }
#endif
    CloseClipboard();
    return 1;
}

/* ==================== INI Persistence ==================== */

static void init_ini_path(void) {
    TSTR exePath[MAX_PATH];
    DWORD len = W_GetModuleFileName(NULL, exePath, MAX_PATH);
    if (len > 0 && len < MAX_PATH) {
#ifdef HAVRATE_ANSI_GBK
        TSTR *slash = crt_strrchr(exePath, '\\');
#else
        TSTR *slash = crt_wcsrchr(exePath, L'\\');
#endif
        if (slash) {
            slash[1] = 0;
            TSTR candidate[MAX_PATH];
#ifdef HAVRATE_ANSI_GBK
            crt_strncpy(candidate, exePath, MAX_PATH - 1);
            candidate[MAX_PATH - 1] = '\0';
            crt_strncat(candidate, "havrate-win9x.ini", MAX_PATH - crt_strlen(candidate) - 1);
#else
            crt_wcsncpy(candidate, exePath, MAX_PATH - 1);
            candidate[MAX_PATH - 1] = 0;
            crt_wcsncat(candidate, L"havrate-win9x.ini", MAX_PATH - crt_wcslen(candidate) - 1);
#endif
            HANDLE hf = W_CreateFile(candidate, GENERIC_WRITE, FILE_SHARE_READ, NULL,
                                     OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
            if (hf != INVALID_HANDLE_VALUE) {
                CloseHandle(hf);
#ifdef HAVRATE_ANSI_GBK
                crt_strncpy(g_iniPath, candidate, MAX_PATH - 1);
#else
                crt_wcsncpy(g_iniPath, candidate, MAX_PATH - 1);
#endif
                return;
            }
        }
    }
    TSTR appData[MAX_PATH];
    if (W_GetEnvironmentVariable(T("APPDATA"), appData, MAX_PATH) > 0) {
        TSTR dir[MAX_PATH];
#ifdef HAVRATE_ANSI_GBK
        crt_strncpy(dir, appData, MAX_PATH - 1);
        dir[MAX_PATH - 1] = '\0';
        crt_strncat(dir, "\\HavRate", MAX_PATH - crt_strlen(dir) - 1);
        W_CreateDirectory(dir, NULL);
        crt_strncpy(g_iniPath, dir, MAX_PATH - 1);
        crt_strncat(g_iniPath, "\\havrate-win9x.ini", MAX_PATH - crt_strlen(g_iniPath) - 1);
#else
        crt_wcsncpy(dir, appData, MAX_PATH - 1);
        dir[MAX_PATH - 1] = 0;
        crt_wcsncat(dir, L"\\HavRate", MAX_PATH - crt_wcslen(dir) - 1);
        W_CreateDirectory(dir, NULL);
        crt_wcsncpy(g_iniPath, dir, MAX_PATH - 1);
        crt_wcsncat(g_iniPath, L"\\havrate-win9x.ini", MAX_PATH - crt_wcslen(g_iniPath) - 1);
#endif
    } else {
#ifdef HAVRATE_ANSI_GBK
        crt_strcpy(g_iniPath, "havrate-win9x.ini");
#else
        crt_wcscpy(g_iniPath, L"havrate-win9x.ini");
#endif
    }
}

static void ini_write_str(const char *sec, const char *key, const char *val) {
    TSTR wsec[64], wkey[64], wval[1024];
    str_to_tstr(sec, wsec, 64);
    str_to_tstr(key, wkey, 64);
    str_to_tstr(val ? val : "", wval, 1024);
    W_WritePrivateProfileString(wsec, wkey, wval, g_iniPath);
}

static void ini_write_int(const char *sec, const char *key, int v) {
    char buf[32];
    crt_snprintf(buf, sizeof(buf), "%d", v);
    ini_write_str(sec, key, buf);
}

static void ini_read_str(const char *sec, const char *key, const char *def_val, char *out, int cap) {
    TSTR wsec[64], wkey[64], wdef[256], wbuf[1024];
    str_to_tstr(sec, wsec, 64);
    str_to_tstr(key, wkey, 64);
    str_to_tstr(def_val ? def_val : "", wdef, 256);
    W_GetPrivateProfileString(wsec, wkey, wdef, wbuf, 1024, g_iniPath);
    tstr_to_str(wbuf, out, cap);
}

static int ini_read_int(const char *sec, const char *key, int def_val) {
    TSTR wsec[64], wkey[64];
    str_to_tstr(sec, wsec, 64);
    str_to_tstr(key, wkey, 64);
    return (int)W_GetPrivateProfileInt(wsec, wkey, def_val, g_iniPath);
}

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
    g_state.pure_unit = g_state.auto_detect_unit ? UNIT_NONE : g_state.default_unit;
    crt_snprintf(g_state.pure_rate, sizeof(g_state.pure_rate), "%s", g_state.default_rate);
}

static void reset_adv_state(void) {
    g_state.adv_coin[0] = '\0';
    g_state.adv_unit = g_state.auto_detect_unit ? UNIT_NONE : g_state.default_unit;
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
        /* Escape newlines for single-line INI value */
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

    /* Deduplicate matching remark */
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
    if (g_currentTab == 0) {
        if (g_pureRmbCache[0]) crt_snprintf(buf, sizeof(buf), " 折算金额: ¥ %s", g_pureRmbCache);
        else crt_snprintf(buf, sizeof(buf), " 折算金额: 等待输入");
    } else if (g_currentTab == 1) {
        if (g_advRmbCache[0]) crt_snprintf(buf, sizeof(buf), " 折算金额: ¥ %s", g_advRmbCache);
        else crt_snprintf(buf, sizeof(buf), " 折算金额: 等待输入");
    } else if (g_currentTab == 2) {
        crt_snprintf(buf, sizeof(buf), " 历史记录: %d / %d 条", g_state.history_count, g_state.history_limit);
    } else if (g_currentTab == 3) {
        int active = (g_state.auto_detect_unit ? 1 : 0) + (g_state.show_special_gold ? 1 : 0) + (g_state.show_gold ? 1 : 0);
        crt_snprintf(buf, sizeof(buf), " 实验室: 已启用 %d 项", active);
    } else {
        crt_snprintf(buf, sizeof(buf), " 偏好设置 · 本机离线");
    }
    set_ctrl_utf8(g_hwndMain, IDC_TB_READOUT, buf);
}

/* ==================== Tab Switching ==================== */

static void select_tab(int idx) {
    if (idx < 0 || idx > 4) return;
    g_currentTab = idx;
    W_SendMessage(g_hwndTab, TCM_SETCURSEL, (WPARAM)idx, 0);
    for (int i = 0; i < 5; i++) {
        if (g_pages[i] && i != idx) ShowWindow(g_pages[i], SW_HIDE);
    }
    if (g_pages[idx]) {
        ShowWindow(g_pages[idx], SW_SHOW);
        RedrawWindow(g_pages[idx], NULL, NULL,
                     RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN | RDW_UPDATENOW);
    }
    update_toolbar_readout();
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

static int str_contains_ci(const char *hay, const char *needle) {
    if (!needle || !needle[0]) return 1;
    if (!hay) return 0;
    size_t nlen = crt_strlen(needle);
    for (const char *p = hay; *p; p++) {
        size_t i = 0;
        while (i < nlen && p[i]) {
            char a = p[i], b = needle[i];
            if (a >= 'A' && a <= 'Z') a = (char)(a - 'A' + 'a');
            if (b >= 'A' && b <= 'Z') b = (char)(b - 'A' + 'a');
            if (a != b) break;
            i++;
        }
        if (i == nlen) return 1;
    }
    return 0;
}

static void rebuild_skin_dialog_list(HWND dlg) {
    char query[128];
    get_ctrl_utf8(dlg, IDC_SKIN_SEARCH, query, sizeof(query));
    HWND lb = GetDlgItem(dlg, IDC_SKIN_LIST);
    int topIdx = (int)W_SendMessage(lb, LB_GETTOPINDEX, 0, 0);
    W_SendMessage(lb, WM_SETREDRAW, FALSE, 0);
    W_SendMessage(lb, LB_RESETCONTENT, 0, 0);

    int total = 0;
    const SkinCatalogItem *items = havoc_skin_catalog(g_skinCat, &total);
    uint32_t mask = *get_skin_mask_ptr(g_skinCat);
    g_skinVisibleCount = 0;
    int selected_total = 0;

    for (int i = 0; i < total; i++) {
        if (mask & (1U << i)) selected_total++;
        if (str_contains_ci(items[i].name, query) || str_contains_ci(items[i].subtitle, query)) {
            char line[256];
            crt_snprintf(line, sizeof(line), "[%s] %s (%s)", (mask & (1U << i)) ? "√" : "  ", items[i].name, items[i].subtitle);
            TSTR wline[256];
            str_to_tstr(line, wline, 256);
            int row = (int)W_SendMessage(lb, LB_ADDSTRING, 0, (LPARAM)wline);
            if (mask & (1U << i)) W_SendMessage(lb, LB_SETSEL, TRUE, row);
            g_skinVisibleIdx[g_skinVisibleCount++] = i;
        }
    }
    if (topIdx > 0 && topIdx < g_skinVisibleCount) {
        W_SendMessage(lb, LB_SETTOPINDEX, (WPARAM)topIdx, 0);
    }
    W_SendMessage(lb, WM_SETREDRAW, TRUE, 0);
    InvalidateRect(lb, NULL, TRUE);

    char sum[128];
    crt_snprintf(sum, sizeof(sum), "已选 %d / %d 款（单击切换多选）", selected_total, total);
    set_ctrl_utf8(dlg, IDC_SKIN_SUMMARY, sum);
}

static LRESULT CALLBACK SkinDlgProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam) {
    switch (msg) {
        case WM_CREATE:
            make_ctrl(hwnd, "STATIC", "筛选：", 0, 0, 12, 15, 42, 18, 0);
            make_ctrl(hwnd, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 54, 12, 314, 22, IDC_SKIN_SEARCH);
            make_ctrl(hwnd, "STATIC", "", 0, 0, 12, 42, 260, 18, IDC_SKIN_SUMMARY);
            make_ctrl(hwnd, "BUTTON", "清空已选", WS_TABSTOP, 0, 288, 38, 80, 24, IDC_SKIN_CLEAR);
            make_ctrl(hwnd, "LISTBOX", "", WS_TABSTOP | WS_VSCROLL | LBS_NOTIFY | LBS_MULTIPLESEL | LBS_NOINTEGRALHEIGHT,
                      WS_EX_CLIENTEDGE, 12, 68, 356, 278, IDC_SKIN_LIST);
            make_ctrl(hwnd, "BUTTON", "确定", WS_TABSTOP | BS_DEFPUSHBUTTON, 0, 288, 356, 80, 26, IDC_SKIN_OK);
            rebuild_skin_dialog_list(hwnd);
            return 0;

        case WM_CTLCOLORSTATIC:
            SetBkColor((HDC)wParam, GetSysColor(COLOR_3DFACE));
            return (LRESULT)g_brFace;

        case WM_COMMAND: {
            int id = LOWORD(wParam);
            int code = HIWORD(wParam);
            if (id == IDC_SKIN_SEARCH && code == EN_CHANGE) {
                rebuild_skin_dialog_list(hwnd);
            } else if (id == IDC_SKIN_LIST && code == LBN_SELCHANGE) {
                HWND lb = GetDlgItem(hwnd, IDC_SKIN_LIST);
                uint32_t *mask = get_skin_mask_ptr(g_skinCat);
                for (int i = 0; i < g_skinVisibleCount; i++) {
                    int sel = (int)W_SendMessage(lb, LB_GETSEL, (WPARAM)i, 0);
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
    return W_DefWindowProc(hwnd, msg, wParam, lParam);
}

static void open_skin_modal(SkinCategory cat) {
    g_skinCat = cat;
    g_skinModalDone = 0;

    RECT rc;
    GetWindowRect(g_hwndMain, &rc);
    int w = 388, h = 420;
    int x = rc.left + ((rc.right - rc.left) - w) / 2;
    int y = rc.top + ((rc.bottom - rc.top) - h) / 2;

    TSTR title[64];
    str_to_tstr(havoc_skin_cat_title(cat), title, 64);

    EnableWindow(g_hwndMain, FALSE);
    HWND dlg = W_CreateWindowEx(WS_EX_DLGMODALFRAME, SKIN_CLASS_NAME, title,
                               WS_POPUP | WS_CAPTION | WS_SYSMENU | WS_VISIBLE,
                               x, y, w, h, g_hwndMain, NULL, g_hInst, NULL);
    MSG msg;
    while (!g_skinModalDone && IsWindow(dlg) && W_GetMessage(&msg, NULL, 0, 0) > 0) {
        if (msg.message == WM_KEYDOWN && msg.wParam == VK_ESCAPE) {
            DestroyWindow(dlg);
            g_skinModalDone = 1;
            break;
        }
        TranslateMessage(&msg);
        W_DispatchMessage(&msg);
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
    if (copy_utf8_to_clipboard(res.rmb_formatted)) {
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
    if (copy_utf8_to_clipboard(res.remark)) {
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
    if (copy_utf8_to_clipboard(res.rmb_formatted)) {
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
    if (copy_utf8_to_clipboard(res.remark)) {
        record_history(res.rmb_formatted, res.remark);
        sync_history_ui();
        show_status("已复制完整备注", 1);
    }
}

static void do_reset_current(void) {
    if (g_currentTab == 0) {
        reset_pure_state();
        sync_pure_ui();
        show_status("已重置纯币折算", 1);
    } else if (g_currentTab == 1) {
        reset_adv_state();
        sync_adv_ui();
        show_status("已重置进阶折算", 1);
    }
}

static void do_toggle_topmost(void) {
    g_topmost = !g_topmost;
    SetWindowPos(g_hwndMain, g_topmost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
    CheckMenuItem(GetMenu(g_hwndMain), IDM_FILE_TOPMOST, MF_BYCOMMAND | (g_topmost ? MF_CHECKED : MF_UNCHECKED));
    set_ctrl_utf8(g_hwndMain, IDC_TB_TOPMOST, g_topmost ? "已置顶" : "窗口置顶");
    show_status(g_topmost ? "窗口已置顶" : "已取消窗口置顶", 1);
}

static void show_about_dialog(void) {
    TSTR msg[1024], title[64];
    str_to_tstr("关于哈夫币折算器", title, 64);
    str_to_tstr(
        "哈夫币折算器 V1.0\n\n"
        "运行架构：x86\n\n"
        "所有折算均在本机离线完成，不联网、不收集任何个人数据。"
        "历史记录与偏好设置仅保存在本机。\n\n"
        "天空属于哈夫克！",
        msg, 1024);
    W_MessageBox(g_hwndMain, msg, title, MB_OK | MB_ICONINFORMATION);
}

/* ==================== Tab Page Builders & Sync ==================== */

static void sync_pure_ui(void) {
    HWND p = g_pages[0];
    if (!p) return;
    g_syncing = 1;

    char cur[64];
    get_ctrl_utf8(p, IDC_PURE_COIN, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.pure_coin) != 0) set_ctrl_utf8(p, IDC_PURE_COIN, g_state.pure_coin);

    get_ctrl_utf8(p, IDC_PURE_RATE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.pure_rate) != 0) set_ctrl_utf8(p, IDC_PURE_RATE, g_state.pure_rate);

    CheckRadioButton(p, IDC_PURE_UNIT_NONE, IDC_PURE_UNIT_B, IDC_PURE_UNIT_NONE + (int)g_state.pure_unit);
    ShowWindow(GetDlgItem(p, IDC_PURE_AUTO_HINT), g_state.auto_detect_unit ? SW_SHOW : SW_HIDE);

    CalcResult res;
    havoc_calculate(g_state.pure_coin, g_state.pure_unit, g_state.pure_rate, NULL, NULL,
                    g_state.precision, g_state.rounding, g_state.separator, &res);

    int rate_invalid = 0;
    if (g_state.pure_rate[0] != '\0') {
        ExactDecimal rv;
        if (!ed_parse(g_state.pure_rate, &rv) || !ed_is_positive(&rv)) rate_invalid = 1;
    }
    ShowWindow(GetDlgItem(p, IDC_PURE_RATE_ERR), rate_invalid ? SW_SHOW : SW_HIDE);

    if (res.status == CALC_VALID) {
        char money[140];
        crt_snprintf(money, sizeof(money), "¥ %s", res.rmb_formatted);
        crt_snprintf(g_pureRmbCache, sizeof(g_pureRmbCache), "%s", res.rmb_formatted);
        set_ctrl_utf8(p, IDC_PURE_RMB, money);
        set_ctrl_utf8(p, IDC_PURE_STATUS, "折算完成，可一键复制金额或交易备注");
        set_ctrl_multiline_utf8(p, IDC_PURE_REMARK, res.remark);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_AMT), TRUE);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_RMK), TRUE);
    } else if (res.status == CALC_ERROR) {
        g_pureRmbCache[0] = '\0';
        set_ctrl_utf8(p, IDC_PURE_RMB, "¥ --");
        set_ctrl_utf8(p, IDC_PURE_STATUS, res.error_msg);
        set_ctrl_utf8(p, IDC_PURE_REMARK, "");
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_AMT), FALSE);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_RMK), FALSE);
    } else {
        g_pureRmbCache[0] = '\0';
        set_ctrl_utf8(p, IDC_PURE_RMB, "¥ --");
        set_ctrl_utf8(p, IDC_PURE_STATUS, "请输入哈夫币数量与比例");
        set_ctrl_utf8(p, IDC_PURE_REMARK, "");
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_AMT), FALSE);
        EnableWindow(GetDlgItem(p, IDC_PURE_COPY_RMK), FALSE);
    }

    update_toolbar_readout();
    g_syncing = 0;
}

static void format_skin_label(int enabled, SkinCategory cat, uint32_t mask, char *out, size_t sz) {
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
    get_ctrl_utf8(p, IDC_ADV_COIN, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.adv_coin) != 0) set_ctrl_utf8(p, IDC_ADV_COIN, g_state.adv_coin);
    W_SendMessage(GetDlgItem(p, IDC_ADV_UNIT), CB_SETCURSEL, (WPARAM)g_state.adv_unit, 0);

    get_ctrl_utf8(p, IDC_ADV_RATE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.adv_rate) != 0) set_ctrl_utf8(p, IDC_ADV_RATE, g_state.adv_rate);

    int rate_invalid = 0;
    if (g_state.adv_rate[0] != '\0') {
        ExactDecimal rv;
        if (!ed_parse(g_state.adv_rate, &rv) || !ed_is_positive(&rv)) rate_invalid = 1;
    }
    ShowWindow(GetDlgItem(p, IDC_ADV_RATE_ERR), rate_invalid ? SW_SHOW : SW_HIDE);

    /* Skins */
    CheckDlgButton(p, IDC_ADV_CB_RED, g_state.attrs.has_red_skin ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_ADV_CB_SGOLD, g_state.attrs.has_special_gold ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_ADV_CB_GOLD, g_state.attrs.has_gold ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_ADV_CB_KNIFE, g_state.attrs.has_knife_skin ? BST_CHECKED : BST_UNCHECKED);

    char lbl[256];
    format_skin_label(g_state.attrs.has_red_skin, SKIN_RED, g_state.attrs.red_mask, lbl, sizeof(lbl));
    set_ctrl_utf8(p, IDC_ADV_LBL_RED, lbl);
    format_skin_label(g_state.attrs.has_special_gold, SKIN_SPECIAL_GOLD, g_state.attrs.special_gold_mask, lbl, sizeof(lbl));
    set_ctrl_utf8(p, IDC_ADV_LBL_SGOLD, lbl);
    format_skin_label(g_state.attrs.has_gold, SKIN_GOLD, g_state.attrs.gold_mask, lbl, sizeof(lbl));
    set_ctrl_utf8(p, IDC_ADV_LBL_GOLD, lbl);
    format_skin_label(g_state.attrs.has_knife_skin, SKIN_KNIFE, g_state.attrs.knife_mask, lbl, sizeof(lbl));
    set_ctrl_utf8(p, IDC_ADV_LBL_KNIFE, lbl);

    EnableWindow(GetDlgItem(p, IDC_ADV_CB_SGOLD), g_state.show_special_gold ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_BTN_SGOLD), g_state.show_special_gold ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_CB_GOLD), g_state.show_gold ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_BTN_GOLD), g_state.show_gold ? TRUE : FALSE);

    /* SafeBox & Base */
    int safeIdx = (g_state.attrs.safe_slots == 2) ? 0 : (g_state.attrs.safe_slots == 4 ? 1 : (g_state.attrs.safe_slots == 9 ? 3 : 2));
    W_SendMessage(GetDlgItem(p, IDC_ADV_SAFE), CB_SETCURSEL, (WPARAM)safeIdx, 0);
    CheckDlgButton(p, IDC_ADV_CB_TRIAL, g_state.attrs.has_trial_card ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_TRIAL_CNT), g_state.attrs.has_trial_card ? TRUE : FALSE);
    get_ctrl_utf8(p, IDC_ADV_TRIAL_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.trial_card_count) != 0) set_ctrl_utf8(p, IDC_ADV_TRIAL_CNT, g_state.attrs.trial_card_count);

    W_SendMessage(GetDlgItem(p, IDC_ADV_STAMINA), CB_SETCURSEL, (WPARAM)(g_state.attrs.stamina_level - 1), 0);
    W_SendMessage(GetDlgItem(p, IDC_ADV_WEIGHT), CB_SETCURSEL, (WPARAM)(g_state.attrs.weight_level - 1), 0);
    W_SendMessage(GetDlgItem(p, IDC_ADV_DIVING), CB_SETCURSEL, (WPARAM)g_state.attrs.diving_level, 0);
    W_SendMessage(GetDlgItem(p, IDC_ADV_DECONTAM), CB_SETCURSEL, (WPARAM)g_state.attrs.decontam_level, 0);

    /* Special Items */
    CheckDlgButton(p, IDC_ADV_CB_ABIG, g_state.attrs.has_abig_ammo ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_ABIG_CNT), g_state.attrs.has_abig_ammo ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_ABIG_PRICE), g_state.attrs.has_abig_ammo ? TRUE : FALSE);
    get_ctrl_utf8(p, IDC_ADV_ABIG_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.abig_count) != 0) set_ctrl_utf8(p, IDC_ADV_ABIG_CNT, g_state.attrs.abig_count);
    get_ctrl_utf8(p, IDC_ADV_ABIG_PRICE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.abig_price) != 0) set_ctrl_utf8(p, IDC_ADV_ABIG_PRICE, g_state.attrs.abig_price);

    CheckDlgButton(p, IDC_ADV_CB_TIER6, g_state.attrs.has_tier6_armor ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_TIER6_CNT), g_state.attrs.has_tier6_armor ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_TIER6_PRICE), g_state.attrs.has_tier6_armor ? TRUE : FALSE);
    get_ctrl_utf8(p, IDC_ADV_TIER6_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.tier6_count) != 0) set_ctrl_utf8(p, IDC_ADV_TIER6_CNT, g_state.attrs.tier6_count);
    get_ctrl_utf8(p, IDC_ADV_TIER6_PRICE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.tier6_price) != 0) set_ctrl_utf8(p, IDC_ADV_TIER6_PRICE, g_state.attrs.tier6_price);

    CheckDlgButton(p, IDC_ADV_CB_REDAMMO, g_state.attrs.has_red_ammo ? BST_CHECKED : BST_UNCHECKED);
    EnableWindow(GetDlgItem(p, IDC_ADV_REDAMMO_CNT), g_state.attrs.has_red_ammo ? TRUE : FALSE);
    EnableWindow(GetDlgItem(p, IDC_ADV_REDAMMO_PRICE), g_state.attrs.has_red_ammo ? TRUE : FALSE);
    get_ctrl_utf8(p, IDC_ADV_REDAMMO_CNT, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.red_ammo_count) != 0) set_ctrl_utf8(p, IDC_ADV_REDAMMO_CNT, g_state.attrs.red_ammo_count);
    get_ctrl_utf8(p, IDC_ADV_REDAMMO_PRICE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.attrs.red_ammo_price) != 0) set_ctrl_utf8(p, IDC_ADV_REDAMMO_PRICE, g_state.attrs.red_ammo_price);

    ExactDecimal s1, s2, s3;
    char sbuf[64], sstr[48];
    havoc_calc_special_subtotal(g_state.attrs.has_abig_ammo, g_state.attrs.abig_count, g_state.attrs.abig_price, &s1);
    if (ed_is_positive(&s1)) { ed_clean_string(&s1, sstr, sizeof(sstr)); crt_snprintf(sbuf, sizeof(sbuf), "+¥%s", sstr); } else sbuf[0] = '\0';
    set_ctrl_utf8(p, IDC_ADV_ABIG_SUB, sbuf);

    havoc_calc_special_subtotal(g_state.attrs.has_tier6_armor, g_state.attrs.tier6_count, g_state.attrs.tier6_price, &s2);
    if (ed_is_positive(&s2)) { ed_clean_string(&s2, sstr, sizeof(sstr)); crt_snprintf(sbuf, sizeof(sbuf), "+¥%s", sstr); } else sbuf[0] = '\0';
    set_ctrl_utf8(p, IDC_ADV_TIER6_SUB, sbuf);

    havoc_calc_special_subtotal(g_state.attrs.has_red_ammo, g_state.attrs.red_ammo_count, g_state.attrs.red_ammo_price, &s3);
    if (ed_is_positive(&s3)) { ed_clean_string(&s3, sstr, sizeof(sstr)); crt_snprintf(sbuf, sizeof(sbuf), "+¥%s", sstr); } else sbuf[0] = '\0';
    set_ctrl_utf8(p, IDC_ADV_REDAMMO_SUB, sbuf);

    /* Result */
    char attrs[512];
    ExactDecimal extra;
    havoc_format_attributes_summary(&g_state.attrs, attrs, sizeof(attrs));
    havoc_calc_total_special_rmb(&g_state.attrs, &extra);
    CalcResult res;
    havoc_calculate(g_state.adv_coin, g_state.adv_unit, g_state.adv_rate, attrs, &extra,
                    g_state.precision, g_state.rounding, g_state.separator, &res);

    if (res.status == CALC_VALID) {
        char money[140];
        crt_snprintf(money, sizeof(money), "¥ %s", res.rmb_formatted);
        crt_snprintf(g_advRmbCache, sizeof(g_advRmbCache), "%s", res.rmb_formatted);
        set_ctrl_utf8(p, IDC_ADV_RMB, money);
        set_ctrl_utf8(p, IDC_ADV_BREAKDOWN, res.breakdown);
        set_ctrl_multiline_utf8(p, IDC_ADV_REMARK, res.remark);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_RMK), TRUE);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_AMT), TRUE);
    } else if (res.status == CALC_ERROR) {
        g_advRmbCache[0] = '\0';
        set_ctrl_utf8(p, IDC_ADV_RMB, "¥ --");
        set_ctrl_utf8(p, IDC_ADV_BREAKDOWN, res.error_msg);
        set_ctrl_utf8(p, IDC_ADV_REMARK, res.error_msg);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_RMK), FALSE);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_AMT), FALSE);
    } else {
        g_advRmbCache[0] = '\0';
        set_ctrl_utf8(p, IDC_ADV_RMB, "¥ --");
        set_ctrl_utf8(p, IDC_ADV_BREAKDOWN, "");
        set_ctrl_utf8(p, IDC_ADV_REMARK, "填写哈夫币数量与比例后自动生成交易备注");
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_RMK), FALSE);
        EnableWindow(GetDlgItem(p, IDC_ADV_COPY_AMT), FALSE);
    }

    update_toolbar_readout();
    g_syncing = 0;
}

static void sync_history_ui(void) {
    HWND p = g_pages[2];
    if (!p) return;

    char query[128];
    get_ctrl_utf8(p, IDC_HIST_SEARCH, query, sizeof(query));
    HWND lb = GetDlgItem(p, IDC_HIST_LIST);
    W_SendMessage(lb, LB_RESETCONTENT, 0, 0);
    g_histMapCount = 0;

    for (int i = 0; i < g_state.history_count; i++) {
        HistoryItem *it = &g_state.history[i];
        if (str_contains_ci(it->remark, query) || str_contains_ci(it->rmb, query) || str_contains_ci(it->timestamp, query)) {
            char flat[512];
            size_t j = 0;
            for (size_t k = 0; it->remark[k] && j + 4 < sizeof(flat); k++) {
                if (it->remark[k] == '\n') { flat[j++] = ' '; flat[j++] = '|'; flat[j++] = ' '; }
                else flat[j++] = it->remark[k];
            }
            flat[j] = '\0';
            char line[640];
            crt_snprintf(line, sizeof(line), "[%s]  ¥%s  —  %s", it->timestamp, it->rmb, flat);
            TSTR wline[640];
            str_to_tstr(line, wline, 640);
            W_SendMessage(lb, LB_ADDSTRING, 0, (LPARAM)wline);
            g_histMap[g_histMapCount++] = i;
        }
    }

    char cnt[128];
    crt_snprintf(cnt, sizeof(cnt), "共 %d 条记录（上限 %d 条 · 双击复制备注）", g_state.history_count, g_state.history_limit);
    set_ctrl_utf8(p, IDC_HIST_COUNT, cnt);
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

    W_SendMessage(GetDlgItem(p, IDC_SET_START_PAGE), CB_SETCURSEL, (WPARAM)g_state.start_page, 0);
    W_SendMessage(GetDlgItem(p, IDC_SET_DEF_UNIT), CB_SETCURSEL, (WPARAM)g_state.default_unit, 0);

    char cur[64];
    get_ctrl_utf8(p, IDC_SET_DEF_RATE, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_rate) != 0) set_ctrl_utf8(p, IDC_SET_DEF_RATE, g_state.default_rate);
    get_ctrl_utf8(p, IDC_SET_DEF_ABIG, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_abig_price) != 0) set_ctrl_utf8(p, IDC_SET_DEF_ABIG, g_state.default_abig_price);
    get_ctrl_utf8(p, IDC_SET_DEF_TIER6, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_tier6_price) != 0) set_ctrl_utf8(p, IDC_SET_DEF_TIER6, g_state.default_tier6_price);
    get_ctrl_utf8(p, IDC_SET_DEF_REDAMMO, cur, sizeof(cur));
    if (crt_strcmp(cur, g_state.default_redammo_price) != 0) set_ctrl_utf8(p, IDC_SET_DEF_REDAMMO, g_state.default_redammo_price);

    W_SendMessage(GetDlgItem(p, IDC_SET_PREC), CB_SETCURSEL, (WPARAM)g_state.precision, 0);
    W_SendMessage(GetDlgItem(p, IDC_SET_ROUND), CB_SETCURSEL, (WPARAM)g_state.rounding, 0);
    W_SendMessage(GetDlgItem(p, IDC_SET_SEP), CB_SETCURSEL, (WPARAM)g_state.separator, 0);

    CalcResult sample;
    havoc_calculate("53.05", UNIT_M, "53", NULL, NULL, g_state.precision, g_state.rounding, g_state.separator, &sample);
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
        set_ctrl_utf8(p, IDC_SET_SAMPLE, line);
    }

    CheckDlgButton(p, IDC_SET_INC_PRICE, g_state.include_special_price ? BST_CHECKED : BST_UNCHECKED);
    CheckDlgButton(p, IDC_SET_AUTO_HIST, g_state.auto_save_history ? BST_CHECKED : BST_UNCHECKED);
    int lIdx = (g_state.history_limit == 20) ? 0 : (g_state.history_limit == 100 ? 2 : 1);
    W_SendMessage(GetDlgItem(p, IDC_SET_HIST_LIMIT), CB_SETCURSEL, (WPARAM)lIdx, 0);
    EnableWindow(GetDlgItem(p, IDC_SET_CLEAR_HIST), g_state.history_count > 0 ? TRUE : FALSE);

    g_syncing = 0;
}

/* ==================== Child Page Window Proc ==================== */

static LRESULT CALLBACK PageProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam) {
    switch (msg) {
        case WM_ERASEBKGND: {
            RECT rc;
            GetClientRect(hwnd, &rc);
            FillRect((HDC)wParam, &rc, g_brFace);
            return 1;
        }

        case WM_CTLCOLORSTATIC: {
            HDC hdc = (HDC)wParam;
            int id = GetDlgCtrlID((HWND)lParam);
            SetBkColor(hdc, GetSysColor(COLOR_3DFACE));
            if (id == IDC_PURE_RMB || id == IDC_ADV_RMB) {
                SetTextColor(hdc, RGB(0, 0, 128));
            } else if (id == IDC_PURE_RATE_ERR || id == IDC_ADV_RATE_ERR) {
                SetTextColor(hdc, RGB(192, 0, 0));
            } else if (id == IDC_PURE_AUTO_HINT || id == IDC_SET_SAMPLE) {
                SetTextColor(hdc, RGB(0, 64, 144));
            } else {
                SetTextColor(hdc, GetSysColor(COLOR_WINDOWTEXT));
            }
            return (LRESULT)g_brFace;
        }

        case WM_COMMAND: {
            if (g_syncing) return 0;
            int id = LOWORD(wParam);
            int code = HIWORD(wParam);

            /* --- Pure Tab --- */
            if (id == IDC_PURE_COIN && code == EN_CHANGE) {
                char raw[64];
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                if (g_state.auto_detect_unit) {
                    CoinUnit det = g_state.pure_unit;
                    if (havoc_parse_coin_input(raw, g_state.pure_coin, sizeof(g_state.pure_coin), &det)) {
                        g_state.pure_unit = det;
                    }
                } else {
                    havoc_sanitize_decimal(raw, g_state.pure_coin, sizeof(g_state.pure_coin));
                }
                sync_pure_ui();
            } else if (id >= IDC_PURE_UNIT_NONE && id <= IDC_PURE_UNIT_B && code == BN_CLICKED) {
                g_state.pure_unit = (CoinUnit)(id - IDC_PURE_UNIT_NONE);
                sync_pure_ui();
            } else if (id == IDC_PURE_RATE && code == EN_CHANGE) {
                char raw[32];
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.pure_rate, sizeof(g_state.pure_rate));
                sync_pure_ui();
            } else if (id == IDC_PURE_COPY_AMT) {
                do_pure_copy_amount();
            } else if (id == IDC_PURE_COPY_RMK) {
                do_pure_copy_remark();
            } else if (id == IDC_PURE_RESET) {
                do_reset_current();
            }
            /* --- Advanced Tab --- */
            else if (id == IDC_ADV_COIN && code == EN_CHANGE) {
                char raw[64];
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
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
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) g_state.adv_unit = (CoinUnit)sel;
                sync_adv_ui();
            } else if (id == IDC_ADV_RATE && code == EN_CHANGE) {
                char raw[32];
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.adv_rate, sizeof(g_state.adv_rate));
                sync_adv_ui();
            } else if (id == IDC_ADV_RESET) {
                do_reset_current();
            } else if (id == IDC_ADV_CB_RED) { g_state.attrs.has_red_skin = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_CB_SGOLD) { g_state.attrs.has_special_gold = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_CB_GOLD) { g_state.attrs.has_gold = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_CB_KNIFE) { g_state.attrs.has_knife_skin = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_BTN_RED) { open_skin_modal(SKIN_RED); }
            else if (id == IDC_ADV_BTN_SGOLD) { open_skin_modal(SKIN_SPECIAL_GOLD); }
            else if (id == IDC_ADV_BTN_GOLD) { open_skin_modal(SKIN_GOLD); }
            else if (id == IDC_ADV_BTN_KNIFE) { open_skin_modal(SKIN_KNIFE); }
            else if (id == IDC_ADV_SAFE && code == CBN_SELCHANGE) {
                static const int map[4] = {2, 4, 6, 9};
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 4) g_state.attrs.safe_slots = map[sel];
                sync_adv_ui();
            } else if (id == IDC_ADV_CB_TRIAL) {
                g_state.attrs.has_trial_card = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                sync_adv_ui();
            } else if (id == IDC_ADV_TRIAL_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 4, g_state.attrs.trial_card_count, sizeof(g_state.attrs.trial_card_count));
                sync_adv_ui();
            } else if (id == IDC_ADV_STAMINA && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 7) g_state.attrs.stamina_level = sel + 1;
                sync_adv_ui();
            } else if (id == IDC_ADV_WEIGHT && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 7) g_state.attrs.weight_level = sel + 1;
                sync_adv_ui();
            } else if (id == IDC_ADV_DIVING && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) g_state.attrs.diving_level = sel;
                sync_adv_ui();
            } else if (id == IDC_ADV_DECONTAM && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) g_state.attrs.decontam_level = sel;
                sync_adv_ui();
            } else if (id == IDC_ADV_CB_ABIG) { g_state.attrs.has_abig_ammo = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_ABIG_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 6, g_state.attrs.abig_count, sizeof(g_state.attrs.abig_count)); sync_adv_ui();
            } else if (id == IDC_ADV_ABIG_PRICE && code == EN_CHANGE) {
                char raw[32]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.attrs.abig_price, sizeof(g_state.attrs.abig_price)); sync_adv_ui();
            } else if (id == IDC_ADV_CB_TIER6) { g_state.attrs.has_tier6_armor = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_TIER6_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 6, g_state.attrs.tier6_count, sizeof(g_state.attrs.tier6_count)); sync_adv_ui();
            } else if (id == IDC_ADV_TIER6_PRICE && code == EN_CHANGE) {
                char raw[32]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.attrs.tier6_price, sizeof(g_state.attrs.tier6_price)); sync_adv_ui();
            } else if (id == IDC_ADV_CB_REDAMMO) { g_state.attrs.has_red_ammo = IsDlgButtonChecked(hwnd, id) == BST_CHECKED; sync_adv_ui(); }
            else if (id == IDC_ADV_REDAMMO_CNT && code == EN_CHANGE) {
                char raw[16]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_int(raw, 6, g_state.attrs.red_ammo_count, sizeof(g_state.attrs.red_ammo_count)); sync_adv_ui();
            } else if (id == IDC_ADV_REDAMMO_PRICE && code == EN_CHANGE) {
                char raw[32]; get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.attrs.red_ammo_price, sizeof(g_state.attrs.red_ammo_price)); sync_adv_ui();
            } else if (id == IDC_ADV_COPY_RMK) { do_adv_copy_remark(); }
            else if (id == IDC_ADV_COPY_AMT) { do_adv_copy_amount(); }

            /* --- History Tab --- */
            else if (id == IDC_HIST_SEARCH && code == EN_CHANGE) {
                sync_history_ui();
            } else if ((id == IDC_HIST_COPY_RMK) || (id == IDC_HIST_LIST && code == LBN_DBLCLK)) {
                int sel = (int)W_SendMessage(GetDlgItem(hwnd, IDC_HIST_LIST), LB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < g_histMapCount) {
                    if (copy_utf8_to_clipboard(g_state.history[g_histMap[sel]].remark)) show_status("已复制历史备注", 1);
                }
            } else if (id == IDC_HIST_COPY_AMT) {
                int sel = (int)W_SendMessage(GetDlgItem(hwnd, IDC_HIST_LIST), LB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < g_histMapCount) {
                    const char *rmb = g_state.history[g_histMap[sel]].rmb;
                    if (copy_utf8_to_clipboard(rmb)) {
                        char m[96]; crt_snprintf(m, sizeof(m), "已复制历史金额：¥ %s", rmb);
                        show_status(m, 1);
                    }
                }
            } else if (id == IDC_HIST_DELETE) {
                int sel = (int)W_SendMessage(GetDlgItem(hwnd, IDC_HIST_LIST), LB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < g_histMapCount) {
                    int idx = g_histMap[sel];
                    for (int i = idx; i + 1 < g_state.history_count; i++) g_state.history[i] = g_state.history[i + 1];
                    g_state.history_count--;
                    save_history();
                    sync_history_ui();
                    sync_settings_ui();
                }
            } else if (id == IDC_HIST_CLEAR || id == IDC_SET_CLEAR_HIST) {
                if (g_state.history_count > 0) {
                    TSTR q[128], t[64];
                    str_to_tstr("确定要清空全部折算历史记录吗？", q, 128);
                    str_to_tstr("清空历史记录", t, 64);
                    if (W_MessageBox(g_hwndMain, q, t, MB_YESNO | MB_ICONQUESTION) == IDYES) {
                        g_state.history_count = 0;
                        save_history();
                        sync_history_ui();
                        sync_settings_ui();
                        show_status("已清空全部历史记录", 1);
                    }
                }
            }

            /* --- Lab Tab --- */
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

            /* --- Settings Tab --- */
            else if (id == IDC_SET_START_PAGE && code == CBN_SELCHANGE) {
                g_state.start_page = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0) == 1 ? 1 : 0;
                save_settings();
            } else if (id == IDC_SET_DEF_UNIT && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) {
                    g_state.default_unit = (CoinUnit)sel;
                    if (g_state.pure_coin[0] == '\0') g_state.pure_unit = g_state.default_unit;
                    if (g_state.adv_coin[0] == '\0') g_state.adv_unit = g_state.default_unit;
                    save_settings(); sync_all_ui();
                }
            } else if (id == IDC_SET_DEF_RATE && code == EN_CHANGE) {
                char raw[32], oldDef[32];
                crt_strcpy(oldDef, g_state.default_rate);
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_rate, sizeof(g_state.default_rate));
                if (g_state.pure_rate[0] == '\0' || crt_strcmp(g_state.pure_rate, oldDef) == 0) crt_strcpy(g_state.pure_rate, g_state.default_rate);
                if (g_state.adv_rate[0] == '\0' || crt_strcmp(g_state.adv_rate, oldDef) == 0) crt_strcpy(g_state.adv_rate, g_state.default_rate);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_DEF_ABIG && code == EN_CHANGE) {
                char raw[32], old[32]; crt_strcpy(old, g_state.default_abig_price);
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_abig_price, sizeof(g_state.default_abig_price));
                if (g_state.attrs.abig_price[0] == '\0' || crt_strcmp(g_state.attrs.abig_price, old) == 0) crt_strcpy(g_state.attrs.abig_price, g_state.default_abig_price);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_DEF_TIER6 && code == EN_CHANGE) {
                char raw[32], old[32]; crt_strcpy(old, g_state.default_tier6_price);
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_tier6_price, sizeof(g_state.default_tier6_price));
                if (g_state.attrs.tier6_price[0] == '\0' || crt_strcmp(g_state.attrs.tier6_price, old) == 0) crt_strcpy(g_state.attrs.tier6_price, g_state.default_tier6_price);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_DEF_REDAMMO && code == EN_CHANGE) {
                char raw[32], old[32]; crt_strcpy(old, g_state.default_redammo_price);
                get_ctrl_utf8(hwnd, id, raw, sizeof(raw));
                havoc_sanitize_decimal(raw, g_state.default_redammo_price, sizeof(g_state.default_redammo_price));
                if (g_state.attrs.red_ammo_price[0] == '\0' || crt_strcmp(g_state.attrs.red_ammo_price, old) == 0) crt_strcpy(g_state.attrs.red_ammo_price, g_state.default_redammo_price);
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_PREC && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 2) { g_state.precision = (AmountPrecision)sel; save_settings(); sync_all_ui(); }
            } else if (id == IDC_SET_ROUND && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 2) { g_state.rounding = (AmountRounding)sel; save_settings(); sync_all_ui(); }
            } else if (id == IDC_SET_SEP && code == CBN_SELCHANGE) {
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel <= 3) { g_state.separator = (RemarkSeparator)sel; save_settings(); sync_all_ui(); }
            } else if (id == IDC_SET_INC_PRICE) {
                g_state.include_special_price = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings(); sync_all_ui();
            } else if (id == IDC_SET_AUTO_HIST) {
                g_state.auto_save_history = IsDlgButtonChecked(hwnd, id) == BST_CHECKED;
                save_settings();
            } else if (id == IDC_SET_HIST_LIMIT && code == CBN_SELCHANGE) {
                static const int opts[3] = {20, 50, 100};
                int sel = (int)W_SendMessage((HWND)lParam, CB_GETCURSEL, 0, 0);
                if (sel >= 0 && sel < 3) {
                    g_state.history_limit = opts[sel];
                    if (g_state.history_count > g_state.history_limit) {
                        g_state.history_count = g_state.history_limit;
                        save_history();
                    }
                    save_settings(); sync_history_ui();
                }
            } else if (id == IDC_SET_RESET_DEF) {
                TSTR q[160], t[64];
                str_to_tstr("将「设置」中的所有偏好恢复为默认值（不影响历史记录与实验室开关）？", q, 160);
                str_to_tstr("恢复默认设置", t, 64);
                if (W_MessageBox(g_hwndMain, q, t, MB_YESNO | MB_ICONQUESTION) == IDYES) {
                    init_default_settings(1);
                    reset_pure_state();
                    reset_adv_state();
                    save_settings();
                    sync_all_ui();
                    show_status("已恢复默认设置", 1);
                }
            }
            return 0;
        }
    }
    return W_DefWindowProc(hwnd, msg, wParam, lParam);
}

static HWND create_page_container(int x, int y, int w, int h) {
    /* IMPORTANT: Do NOT set WS_CLIPCHILDREN on page containers so hollow BS_GROUPBOX
       interiors always repaint cleanly on non-composited Win95/98/2000/XP desktops. */
    return W_CreateWindowEx(0, PAGE_CLASS_NAME, T(""), WS_CHILD | WS_CLIPSIBLINGS,
                           x, y, w, h, g_hwndMain, NULL, g_hInst, NULL);
}

static void build_pure_page(HWND p) {
    make_ctrl(p, "STATIC", "现金不够使？在这算算吧！", 0, 0, 12, 8, 360, 18, 0);
    make_ctrl(p, "BUTTON", "重置输入", WS_TABSTOP, 0, 536, 4, 88, 24, IDC_PURE_RESET);

    make_ctrl(p, "BUTTON", "折算参数", BS_GROUPBOX, 0, 12, 32, 612, 146, 0);
    make_ctrl(p, "STATIC", "哈夫币数量：", 0, 0, 28, 56, 84, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 114, 52, 220, 22, IDC_PURE_COIN);

    make_ctrl(p, "STATIC", "数量单位：", 0, 0, 28, 86, 84, 18, 0);
    make_ctrl(p, "BUTTON", "无", WS_GROUP | WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 114, 84, 48, 20, IDC_PURE_UNIT_NONE);
    make_ctrl(p, "BUTTON", "K(千)", WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 168, 84, 68, 20, IDC_PURE_UNIT_K);
    make_ctrl(p, "BUTTON", "M(百万)", WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 242, 84, 78, 20, IDC_PURE_UNIT_M);
    make_ctrl(p, "BUTTON", "B(十亿)", WS_TABSTOP | BS_AUTORADIOBUTTON, 0, 326, 84, 80, 20, IDC_PURE_UNIT_B);

    make_ctrl(p, "STATIC", "已开启单位自动识别：可直接输入 53M、530K、1.2B", 0, 0, 114, 108, 380, 18, IDC_PURE_AUTO_HINT);

    make_ctrl(p, "STATIC", "折算比例：", 0, 0, 28, 136, 84, 18, 0);
    make_ctrl(p, "STATIC", "1 :", 0, 0, 114, 136, 22, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 138, 132, 120, 22, IDC_PURE_RATE);
    make_ctrl(p, "STATIC", "万", 0, 0, 264, 136, 24, 18, 0);
    make_ctrl(p, "STATIC", "比例必须大于 0", 0, 0, 296, 136, 150, 18, IDC_PURE_RATE_ERR);

    make_ctrl(p, "BUTTON", "折算结果", BS_GROUPBOX, 0, 12, 188, 612, 234, 0);
    HWND hRmb = make_ctrl(p, "STATIC", "¥ --", 0, 0, 28, 212, 560, 42, IDC_PURE_RMB);
    set_font_recursive(hRmb, g_fontBigRmb);
    make_ctrl(p, "STATIC", "请输入哈夫币数量与比例", 0, 0, 28, 260, 560, 18, IDC_PURE_STATUS);
    make_ctrl(p, "STATIC", "结构化交易备注：", 0, 0, 28, 286, 140, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_MULTILINE | ES_READONLY | WS_VSCROLL, WS_EX_CLIENTEDGE, 28, 306, 580, 62, IDC_PURE_REMARK);
    make_ctrl(p, "BUTTON", "复制金额 (Ctrl+Shift+C)", WS_TABSTOP | BS_DEFPUSHBUTTON, 0, 28, 380, 174, 28, IDC_PURE_COPY_AMT);
    make_ctrl(p, "BUTTON", "复制备注 (Ctrl+Alt+C)", WS_TABSTOP, 0, 212, 380, 174, 28, IDC_PURE_COPY_RMK);
}

static void build_adv_page(HWND p) {
    /* Top parameters */
    make_ctrl(p, "BUTTON", "哈夫币与折算比例（配置皮肤、保险、特勤处与特殊物品）", BS_GROUPBOX, 0, 10, 4, 614, 58, 0);
    make_ctrl(p, "STATIC", "数量:", 0, 0, 22, 28, 36, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 60, 25, 96, 22, IDC_ADV_COIN);
    HWND cbUnit = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 162, 25, 78, 120, IDC_ADV_UNIT);
    combo_add_utf8(cbUnit, "无"); combo_add_utf8(cbUnit, "K(千)"); combo_add_utf8(cbUnit, "M(百万)"); combo_add_utf8(cbUnit, "B(十亿)");

    make_ctrl(p, "STATIC", "比例 1:", 0, 0, 250, 28, 46, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 298, 25, 76, 22, IDC_ADV_RATE);
    make_ctrl(p, "STATIC", "万", 0, 0, 378, 28, 20, 18, 0);
    make_ctrl(p, "STATIC", "比例须>0", 0, 0, 404, 28, 72, 18, IDC_ADV_RATE_ERR);
    make_ctrl(p, "BUTTON", "重置全部", WS_TABSTOP, 0, 534, 24, 78, 24, IDC_ADV_RESET);

    /* Skins Group */
    make_ctrl(p, "BUTTON", "皮肤配置（40 款图鉴多选）", BS_GROUPBOX, 0, 10, 66, 614, 114, 0);
    make_ctrl(p, "BUTTON", "红皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 86, 74, 20, IDC_ADV_CB_RED);
    make_ctrl(p, "STATIC", "未开启", 0, 0, 100, 88, 434, 18, IDC_ADV_LBL_RED);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 542, 84, 70, 22, IDC_ADV_BTN_RED);

    make_ctrl(p, "BUTTON", "特殊金皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 108, 74, 20, IDC_ADV_CB_SGOLD);
    make_ctrl(p, "STATIC", "未开启", 0, 0, 100, 110, 434, 18, IDC_ADV_LBL_SGOLD);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 542, 106, 70, 22, IDC_ADV_BTN_SGOLD);

    make_ctrl(p, "BUTTON", "金皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 130, 74, 20, IDC_ADV_CB_GOLD);
    make_ctrl(p, "STATIC", "未开启", 0, 0, 100, 132, 434, 18, IDC_ADV_LBL_GOLD);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 542, 128, 70, 22, IDC_ADV_BTN_GOLD);

    make_ctrl(p, "BUTTON", "刀皮", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 152, 74, 20, IDC_ADV_CB_KNIFE);
    make_ctrl(p, "STATIC", "未开启", 0, 0, 100, 154, 434, 18, IDC_ADV_LBL_KNIFE);
    make_ctrl(p, "BUTTON", "选择...", WS_TABSTOP, 0, 542, 150, 70, 22, IDC_ADV_BTN_KNIFE);

    /* SafeBox & Base Group */
    make_ctrl(p, "BUTTON", "保险与特勤处", BS_GROUPBOX, 0, 10, 184, 614, 78, 0);
    make_ctrl(p, "STATIC", "保险:", 0, 0, 22, 206, 36, 18, 0);
    HWND cbSafe = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 60, 203, 66, 120, IDC_ADV_SAFE);
    combo_add_utf8(cbSafe, "2格"); combo_add_utf8(cbSafe, "4格"); combo_add_utf8(cbSafe, "6格"); combo_add_utf8(cbSafe, "9格");

    make_ctrl(p, "BUTTON", "9格体验卡", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 140, 205, 84, 20, IDC_ADV_CB_TRIAL);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 228, 203, 48, 22, IDC_ADV_TRIAL_CNT);
    make_ctrl(p, "STATIC", "张", 0, 0, 280, 206, 20, 18, 0);

    make_ctrl(p, "STATIC", "体力:", 0, 0, 314, 206, 36, 18, 0);
    HWND cbStam = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 352, 203, 68, 160, IDC_ADV_STAMINA);
    make_ctrl(p, "STATIC", "负重:", 0, 0, 434, 206, 36, 18, 0);
    HWND cbWgt = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 472, 203, 68, 160, IDC_ADV_WEIGHT);
    for (int i = 1; i <= 7; i++) {
        char lv[16]; crt_snprintf(lv, sizeof(lv), "%d级", i);
        combo_add_utf8(cbStam, lv); combo_add_utf8(cbWgt, lv);
    }

    make_ctrl(p, "STATIC", "潜水中心:", 0, 0, 22, 234, 64, 18, 0);
    HWND cbDiv = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 88, 231, 78, 120, IDC_ADV_DIVING);
    make_ctrl(p, "STATIC", "洗消舱:", 0, 0, 186, 234, 52, 18, 0);
    HWND cbDec = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 240, 231, 78, 120, IDC_ADV_DECONTAM);
    combo_add_utf8(cbDiv, "未记录"); combo_add_utf8(cbDec, "未记录");
    for (int i = 1; i <= 3; i++) {
        char lv[16]; crt_snprintf(lv, sizeof(lv), "%d级", i);
        combo_add_utf8(cbDiv, lv); combo_add_utf8(cbDec, lv);
    }

    /* Special Items */
    make_ctrl(p, "BUTTON", "特殊物品", BS_GROUPBOX, 0, 10, 266, 614, 92, 0);
    make_ctrl(p, "BUTTON", "A大子弹", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 286, 74, 20, IDC_ADV_CB_ABIG);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 102, 284, 62, 20, IDC_ADV_ABIG_CNT);
    make_ctrl(p, "STATIC", "发   单价:", 0, 0, 168, 287, 62, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 232, 284, 62, 20, IDC_ADV_ABIG_PRICE);
    make_ctrl(p, "STATIC", "元/发", 0, 0, 298, 287, 42, 18, 0);
    make_ctrl(p, "STATIC", "", 0, 0, 348, 287, 100, 18, IDC_ADV_ABIG_SUB);

    make_ctrl(p, "BUTTON", "六套", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 310, 74, 20, IDC_ADV_CB_TIER6);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 102, 308, 62, 20, IDC_ADV_TIER6_CNT);
    make_ctrl(p, "STATIC", "套   单价:", 0, 0, 168, 311, 62, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 232, 308, 62, 20, IDC_ADV_TIER6_PRICE);
    make_ctrl(p, "STATIC", "元/套", 0, 0, 298, 311, 42, 18, 0);
    make_ctrl(p, "STATIC", "", 0, 0, 348, 311, 100, 18, IDC_ADV_TIER6_SUB);

    make_ctrl(p, "BUTTON", "红弹", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 22, 334, 74, 20, IDC_ADV_CB_REDAMMO);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 102, 332, 62, 20, IDC_ADV_REDAMMO_CNT);
    make_ctrl(p, "STATIC", "组   单价:", 0, 0, 168, 335, 62, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 232, 332, 62, 20, IDC_ADV_REDAMMO_PRICE);
    make_ctrl(p, "STATIC", "元/组", 0, 0, 298, 335, 42, 18, 0);
    make_ctrl(p, "STATIC", "", 0, 0, 348, 335, 100, 18, IDC_ADV_REDAMMO_SUB);

    /* Result Strip */
    make_ctrl(p, "BUTTON", "折算结果与交易备注", BS_GROUPBOX, 0, 10, 362, 614, 114, 0);
    HWND hAdvRmb = make_ctrl(p, "STATIC", "¥ --", 0, 0, 22, 380, 170, 28, IDC_ADV_RMB);
    set_font_recursive(hAdvRmb, g_fontBold);
    make_ctrl(p, "STATIC", "", 0, 0, 198, 385, 412, 18, IDC_ADV_BREAKDOWN);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_MULTILINE | ES_READONLY | WS_VSCROLL, WS_EX_CLIENTEDGE, 22, 410, 466, 56, IDC_ADV_REMARK);
    make_ctrl(p, "BUTTON", "复制完整备注", WS_TABSTOP | BS_DEFPUSHBUTTON, 0, 496, 410, 116, 26, IDC_ADV_COPY_RMK);
    make_ctrl(p, "BUTTON", "仅复制金额", WS_TABSTOP, 0, 496, 440, 116, 26, IDC_ADV_COPY_AMT);
}

static void build_history_page(HWND p) {
    make_ctrl(p, "STATIC", "搜索：", 0, 0, 12, 14, 44, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 58, 10, 320, 22, IDC_HIST_SEARCH);
    make_ctrl(p, "STATIC", "", 0, 0, 388, 14, 236, 18, IDC_HIST_COUNT);
    make_ctrl(p, "LISTBOX", "", WS_TABSTOP | WS_VSCROLL | WS_HSCROLL | LBS_NOTIFY | LBS_NOINTEGRALHEIGHT,
              WS_EX_CLIENTEDGE, 12, 40, 612, 392, IDC_HIST_LIST);
    make_ctrl(p, "BUTTON", "复制选中备注", WS_TABSTOP | BS_DEFPUSHBUTTON, 0, 12, 442, 110, 26, IDC_HIST_COPY_RMK);
    make_ctrl(p, "BUTTON", "复制选中金额", WS_TABSTOP, 0, 130, 442, 110, 26, IDC_HIST_COPY_AMT);
    make_ctrl(p, "BUTTON", "删除选中", WS_TABSTOP, 0, 248, 442, 86, 26, IDC_HIST_DELETE);
    make_ctrl(p, "BUTTON", "清空全部", WS_TABSTOP, 0, 538, 442, 86, 26, IDC_HIST_CLEAR);
}

static void build_lab_page(HWND p) {
    make_ctrl(p, "BUTTON", "实验室功能开关（独立保存，恢复默认设置时不重置）", BS_GROUPBOX, 0, 12, 12, 612, 224, 0);

    HWND c1 = make_ctrl(p, "BUTTON", "哈夫币单位自动识别", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 28, 42, 260, 22, IDC_LAB_AUTO_UNIT);
    set_font_recursive(c1, g_fontBold);
    make_ctrl(p, "STATIC", "输入 53M、530K、1.2B 等带后缀数字时，自动切换对应单位并提取数值。", 0, 0, 46, 66, 560, 18, 0);

    HWND c2 = make_ctrl(p, "BUTTON", "显示特殊金皮选项", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 28, 102, 260, 22, IDC_LAB_SPEC_GOLD);
    set_font_recursive(c2, g_fontBold);
    make_ctrl(p, "STATIC", "在进阶折算的皮肤层中启用「特殊金皮」独立多选（飞虎、铁面判官、蛟龙突击队等）。", 0, 0, 46, 126, 560, 18, 0);

    HWND c3 = make_ctrl(p, "BUTTON", "显示常规金皮选项", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 28, 162, 260, 22, IDC_LAB_GOLD);
    set_font_recursive(c3, g_fontBold);
    make_ctrl(p, "STATIC", "在进阶折算的皮肤层中启用「金皮」多选（含各赛季通行证与联动金皮目录）。", 0, 0, 46, 186, 560, 18, 0);
}

static void build_settings_page(HWND p) {
    make_ctrl(p, "BUTTON", "启动与默认值", BS_GROUPBOX, 0, 10, 6, 614, 114, 0);
    make_ctrl(p, "STATIC", "默认启动页:", 0, 0, 24, 30, 74, 18, 0);
    HWND cbStart = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 100, 26, 110, 100, IDC_SET_START_PAGE);
    combo_add_utf8(cbStart, "纯币折算"); combo_add_utf8(cbStart, "进阶折算");

    make_ctrl(p, "STATIC", "默认单位:", 0, 0, 232, 30, 62, 18, 0);
    HWND cbDefU = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 296, 26, 92, 120, IDC_SET_DEF_UNIT);
    combo_add_utf8(cbDefU, "无"); combo_add_utf8(cbDefU, "K(千)"); combo_add_utf8(cbDefU, "M(百万)"); combo_add_utf8(cbDefU, "B(十亿)");

    make_ctrl(p, "STATIC", "默认比例 1:", 0, 0, 408, 30, 72, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_AUTOHSCROLL, WS_EX_CLIENTEDGE, 482, 26, 96, 22, IDC_SET_DEF_RATE);
    make_ctrl(p, "STATIC", "万", 0, 0, 582, 30, 20, 18, 0);

    make_ctrl(p, "STATIC", "默认单价 — A大子弹:", 0, 0, 24, 66, 122, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 148, 62, 56, 22, IDC_SET_DEF_ABIG);
    make_ctrl(p, "STATIC", "元/发   六套:", 0, 0, 208, 66, 80, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 290, 62, 56, 22, IDC_SET_DEF_TIER6);
    make_ctrl(p, "STATIC", "元/套   红弹:", 0, 0, 350, 66, 80, 18, 0);
    make_ctrl(p, "EDIT", "", WS_TABSTOP | ES_RIGHT, WS_EX_CLIENTEDGE, 432, 62, 56, 22, IDC_SET_DEF_REDAMMO);
    make_ctrl(p, "STATIC", "元/组", 0, 0, 492, 66, 40, 18, 0);
    make_ctrl(p, "STATIC", "配置自动保存至本机配置文件，启动与重置时自动应用。", 0, 0, 24, 94, 560, 18, 0);

    /* Calc & Remark */
    make_ctrl(p, "BUTTON", "折算与备注格式", BS_GROUPBOX, 0, 10, 126, 614, 114, 0);
    make_ctrl(p, "STATIC", "小数位数:", 0, 0, 24, 150, 62, 18, 0);
    HWND cbPrec = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 88, 146, 92, 100, IDC_SET_PREC);
    combo_add_utf8(cbPrec, "2位小数"); combo_add_utf8(cbPrec, "1位小数"); combo_add_utf8(cbPrec, "取整");

    make_ctrl(p, "STATIC", "取整方式:", 0, 0, 200, 150, 62, 18, 0);
    HWND cbRnd = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 264, 146, 96, 100, IDC_SET_ROUND);
    combo_add_utf8(cbRnd, "四舍五入"); combo_add_utf8(cbRnd, "向下取整"); combo_add_utf8(cbRnd, "向上取整");

    make_ctrl(p, "STATIC", "分隔符:", 0, 0, 382, 150, 50, 18, 0);
    HWND cbSep = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 434, 146, 96, 120, IDC_SET_SEP);
    combo_add_utf8(cbSep, "竖线 |"); combo_add_utf8(cbSep, "斜杠 /"); combo_add_utf8(cbSep, "空格"); combo_add_utf8(cbSep, "换行");

    make_ctrl(p, "STATIC", "", 0, 0, 24, 182, 586, 18, IDC_SET_SAMPLE);
    make_ctrl(p, "BUTTON", "备注附带特殊物品单价（如 A大子弹:10发(0.5元/发)）", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 24, 208, 420, 20, IDC_SET_INC_PRICE);

    /* History & Maintenance */
    make_ctrl(p, "BUTTON", "历史记录与维护", BS_GROUPBOX, 0, 10, 246, 614, 90, 0);
    make_ctrl(p, "BUTTON", "复制时自动保存历史", WS_TABSTOP | BS_AUTOCHECKBOX, 0, 24, 270, 170, 20, IDC_SET_AUTO_HIST);
    make_ctrl(p, "STATIC", "历史保留上限:", 0, 0, 214, 272, 86, 18, 0);
    HWND cbLim = make_ctrl(p, "COMBOBOX", "", WS_TABSTOP | CBS_DROPDOWNLIST, 0, 304, 268, 86, 100, IDC_SET_HIST_LIMIT);
    combo_add_utf8(cbLim, "20条"); combo_add_utf8(cbLim, "50条"); combo_add_utf8(cbLim, "100条");

    make_ctrl(p, "BUTTON", "清空历史", WS_TABSTOP, 0, 24, 300, 96, 26, IDC_SET_CLEAR_HIST);
    make_ctrl(p, "BUTTON", "恢复默认设置", WS_TABSTOP, 0, 130, 300, 114, 26, IDC_SET_RESET_DEF);

    /* About */
    make_ctrl(p, "BUTTON", "关于", BS_GROUPBOX, 0, 10, 342, 614, 130, 0);
    HWND hAboutTitle = make_ctrl(p, "STATIC", "哈夫币折算器  V1.0", 0, 0, 24, 364, 300, 20, 0);
    set_font_recursive(hAboutTitle, g_fontBold);
    make_ctrl(p, "STATIC", "运行架构：x86", 0, 0, 24, 390, 586, 18, 0);
    make_ctrl(p, "STATIC", "所有折算均在本机离线完成，不联网、不收集任何个人数据。历史记录与偏好设置仅保存在本机。", 0, 0, 24, 414, 586, 18, 0);
    make_ctrl(p, "STATIC", "天空属于哈夫克！", 0, 0, 24, 440, 586, 18, 0);
}

/* ==================== Main Window & Classic UltraISO-Style Toolbar Chrome ==================== */

static void draw_classic_toolbar(HDC hdc, int width) {
    /* Classic Windows 95 / 98 / 2000 3D Etched Toolbar Strip directly under the Menu Bar */
    const int barH = 34;
    HPEN penDark = CreatePen(PS_SOLID, 1, GetSysColor(COLOR_3DSHADOW));
    HPEN penLite = CreatePen(PS_SOLID, 1, GetSysColor(COLOR_3DHILIGHT));
    HPEN oldPen = (HPEN)SelectObject(hdc, penDark);

    /* Top etched groove separating Menu Bar from Toolbar */
    MoveToEx(hdc, 0, 0, NULL); LineTo(hdc, width, 0);
    SelectObject(hdc, penLite);
    MoveToEx(hdc, 0, 1, NULL); LineTo(hdc, width, 1);

    /* Left classic vertical rebar handle bar */
    MoveToEx(hdc, 5, 6, NULL); LineTo(hdc, 5, barH - 6);
    SelectObject(hdc, penDark);
    MoveToEx(hdc, 6, 6, NULL); LineTo(hdc, 6, barH - 6);

    /* Etched vertical separator between Copy/Reset group and Topmost/About group */
    MoveToEx(hdc, 244, 6, NULL); LineTo(hdc, 244, barH - 6);
    SelectObject(hdc, penLite);
    MoveToEx(hdc, 245, 6, NULL); LineTo(hdc, 245, barH - 6);

    /* Bottom etched groove separating Toolbar from Tab Control */
    SelectObject(hdc, penDark);
    MoveToEx(hdc, 0, barH - 2, NULL); LineTo(hdc, width, barH - 2);
    SelectObject(hdc, penLite);
    MoveToEx(hdc, 0, barH - 1, NULL); LineTo(hdc, width, barH - 1);

    SelectObject(hdc, oldPen);
    DeleteObject(penDark);
    DeleteObject(penLite);
}

static HMENU create_main_menu(void) {
    HMENU hBar = CreateMenu();
    HMENU hFile = CreatePopupMenu();
    HMENU hView = CreatePopupMenu();
    HMENU hEdit = CreatePopupMenu();
    HMENU hHelp = CreatePopupMenu();

    TSTR w[64];
    str_to_tstr("重置当前页(&R)\tCtrl+Shift+R", w, 64); W_AppendMenu(hFile, MF_STRING, IDM_FILE_RESET, w);
    str_to_tstr("窗口置顶(&T)\tCtrl+Shift+T", w, 64); W_AppendMenu(hFile, MF_STRING, IDM_FILE_TOPMOST, w);
    W_AppendMenu(hFile, MF_SEPARATOR, 0, NULL);
    str_to_tstr("退出(&X)", w, 64); W_AppendMenu(hFile, MF_STRING, IDM_FILE_EXIT, w);

    str_to_tstr("纯币折算\tCtrl+1", w, 64); W_AppendMenu(hView, MF_STRING, IDM_VIEW_PURE, w);
    str_to_tstr("进阶折算\tCtrl+2", w, 64); W_AppendMenu(hView, MF_STRING, IDM_VIEW_ADV, w);
    str_to_tstr("折算历史\tCtrl+3", w, 64); W_AppendMenu(hView, MF_STRING, IDM_VIEW_HIST, w);
    str_to_tstr("实验室\tCtrl+4", w, 64); W_AppendMenu(hView, MF_STRING, IDM_VIEW_LAB, w);
    str_to_tstr("设置\tCtrl+5", w, 64); W_AppendMenu(hView, MF_STRING, IDM_VIEW_SETTINGS, w);

    str_to_tstr("复制金额\tCtrl+Shift+C", w, 64); W_AppendMenu(hEdit, MF_STRING, IDM_EDIT_COPY_AMOUNT, w);
    str_to_tstr("复制备注\tCtrl+Alt+C", w, 64); W_AppendMenu(hEdit, MF_STRING, IDM_EDIT_COPY_REMARK, w);

    str_to_tstr("关于哈夫币折算器(&A)...", w, 64); W_AppendMenu(hHelp, MF_STRING, IDM_HELP_ABOUT, w);

    str_to_tstr("文件(&F)", w, 64); W_AppendMenu(hBar, MF_POPUP, (UINT_PTR)hFile, w);
    str_to_tstr("查看(&V)", w, 64); W_AppendMenu(hBar, MF_POPUP, (UINT_PTR)hView, w);
    str_to_tstr("编辑(&E)", w, 64); W_AppendMenu(hBar, MF_POPUP, (UINT_PTR)hEdit, w);
    str_to_tstr("帮助(&H)", w, 64); W_AppendMenu(hBar, MF_POPUP, (UINT_PTR)hHelp, w);
    return hBar;
}

static LRESULT CALLBACK MainWndProc(HWND hwnd, UINT msg, WPARAM wParam, LPARAM lParam) {
    switch (msg) {
        case WM_CREATE: {
            g_hwndMain = hwnd;
            g_brFace = GetSysColorBrush(COLOR_3DFACE);
            g_brWindow = GetSysColorBrush(COLOR_WINDOW);
            g_fontUi = (HFONT)GetStockObject(DEFAULT_GUI_FONT);

            W_LOGFONT lf;
            W_GetObject(g_fontUi, sizeof(lf), &lf);
            lf.lfWeight = FW_BOLD;
            g_fontBold = W_CreateFontIndirect(&lf);
            lf.lfHeight = -32;
            g_fontBigRmb = W_CreateFontIndirect(&lf);

            /* Compact UltraISO-Style Classic 3D Toolbar Strip directly below Menu Bar */
            make_ctrl(hwnd, "BUTTON", "复制金额", WS_TABSTOP, 0, 12, 5, 72, 23, IDC_TB_COPY_AMT);
            make_ctrl(hwnd, "BUTTON", "复制备注", WS_TABSTOP, 0, 88, 5, 72, 23, IDC_TB_COPY_RMK);
            make_ctrl(hwnd, "BUTTON", "重置当前页", WS_TABSTOP, 0, 164, 5, 74, 23, IDC_TB_RESET);
            make_ctrl(hwnd, "BUTTON", "窗口置顶", WS_TABSTOP, 0, 252, 5, 72, 23, IDC_TB_TOPMOST);
            make_ctrl(hwnd, "BUTTON", "关于", WS_TABSTOP, 0, 328, 5, 48, 23, IDC_TB_ABOUT);

            /* Classic Sunken 3D Live Readout Field on Right of Toolbar */
            HWND hRead = make_ctrl(hwnd, "STATIC", " 折算金额: 等待输入", SS_LEFT | SS_CENTERIMAGE | SS_NOPREFIX,
                                   WS_EX_STATICEDGE, 434, 6, 220, 21, IDC_TB_READOUT);
            set_font_recursive(hRead, g_fontBold);

            /* Main Tab Control */
            g_hwndTab = W_CreateWindowEx(0, W_WC_TABCONTROL, T(""), WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS,
                                        8, 40, 646, 514, hwnd, (HMENU)(INT_PTR)IDC_MAIN_TAB, g_hInst, NULL);
            set_font_recursive(g_hwndTab, g_fontUi);

            static const char *tabTitles[5] = {"纯币折算", "进阶折算", "折算历史", "实验室", "设置"};
            for (int i = 0; i < 5; i++) {
                TSTR wt[32];
                str_to_tstr(tabTitles[i], wt, 32);
                W_TCITEM ti;
                crt_memset(&ti, 0, sizeof(ti));
                ti.mask = TCIF_TEXT;
                ti.pszText = wt;
                W_SendMessage(g_hwndTab, W_TCM_INSERTITEM, (WPARAM)i, (LPARAM)&ti);
            }

            for (int i = 0; i < 5; i++) {
                g_pages[i] = create_page_container(14, 68, 634, 480);
            }
            build_pure_page(g_pages[0]);
            build_adv_page(g_pages[1]);
            build_history_page(g_pages[2]);
            build_lab_page(g_pages[3]);
            build_settings_page(g_pages[4]);

            /* Classic Recessed Status Bar */
            g_hwndStatus = W_CreateWindowEx(0, W_STATUSCLASSNAME, T(""), WS_CHILD | WS_VISIBLE,
                                           0, 0, 0, 0, hwnd, (HMENU)(INT_PTR)IDC_STATUS_BAR, g_hInst, NULL);
            int parts[2] = {470, -1};
            W_SendMessage(g_hwndStatus, SB_SETPARTS, 2, (LPARAM)parts);
            TSTR wRight[64];
            str_to_tstr("本地离线 · x86", wRight, 64);
            W_SendMessage(g_hwndStatus, W_SB_SETTEXT, 1, (LPARAM)wRight);
            show_status("纯本地离线运行 · Ctrl+1~5 切页 · Ctrl+Shift+C 复制金额 · Ctrl+Alt+C 复制备注", 0);

            sync_all_ui();
            select_tab(g_state.start_page);
            return 0;
        }

        case WM_PAINT: {
            PAINTSTRUCT ps;
            HDC hdc = BeginPaint(hwnd, &ps);
            RECT rc;
            GetClientRect(hwnd, &rc);
            draw_classic_toolbar(hdc, rc.right - rc.left);
            EndPaint(hwnd, &ps);
            return 0;
        }

        case WM_CTLCOLORSTATIC: {
            int id = GetDlgCtrlID((HWND)lParam);
            if (id == IDC_TB_READOUT) {
                SetBkColor((HDC)wParam, GetSysColor(COLOR_WINDOW));
                SetTextColor((HDC)wParam, RGB(0, 0, 128));
                return (LRESULT)g_brWindow;
            }
            break;
        }

        case WM_SIZE:
            if (g_hwndStatus) W_SendMessage(g_hwndStatus, WM_SIZE, 0, 0);
            return 0;

        case WM_TIMER:
            if (wParam == TIMER_STATUS_ID) {
                KillTimer(hwnd, TIMER_STATUS_ID);
                show_status("纯本地离线运行 · Ctrl+1~5 切页 · Ctrl+Shift+C 复制金额 · Ctrl+Alt+C 复制备注", 0);
            }
            return 0;

        case WM_NOTIFY: {
            NMHDR *nm = (NMHDR *)lParam;
            if (nm && nm->idFrom == IDC_MAIN_TAB && nm->code == TCN_SELCHANGE) {
                select_tab((int)W_SendMessage(g_hwndTab, TCM_GETCURSEL, 0, 0));
            }
            return 0;
        }

        case WM_COMMAND:
            switch (LOWORD(wParam)) {
                case IDC_TB_RESET:
                case IDM_FILE_RESET: do_reset_current(); break;
                case IDC_TB_TOPMOST:
                case IDM_FILE_TOPMOST: do_toggle_topmost(); break;
                case IDM_FILE_EXIT: W_PostMessage(hwnd, WM_CLOSE, 0, 0); break;
                case IDM_VIEW_PURE: select_tab(0); break;
                case IDM_VIEW_ADV: select_tab(1); break;
                case IDM_VIEW_HIST: select_tab(2); break;
                case IDM_VIEW_LAB: select_tab(3); break;
                case IDM_VIEW_SETTINGS: select_tab(4); break;
                case IDC_TB_COPY_AMT:
                case IDM_EDIT_COPY_AMOUNT:
                    if (g_currentTab == 0) do_pure_copy_amount();
                    else if (g_currentTab == 1) do_adv_copy_amount();
                    break;
                case IDC_TB_COPY_RMK:
                case IDM_EDIT_COPY_REMARK:
                    if (g_currentTab == 0) do_pure_copy_remark();
                    else if (g_currentTab == 1) do_adv_copy_remark();
                    break;
                case IDC_TB_ABOUT:
                case IDM_HELP_ABOUT: show_about_dialog(); break;
            }
            return 0;

        case WM_DESTROY:
            if (g_fontBold) DeleteObject(g_fontBold);
            if (g_fontBigRmb) DeleteObject(g_fontBigRmb);
            PostQuitMessage(0);
            return 0;
    }
    return W_DefWindowProc(hwnd, msg, wParam, lParam);
}

int WINAPI WinMain(HINSTANCE hInstance, HINSTANCE hPrevInstance, LPSTR lpCmdLine, int nCmdShow) {
    (void)hPrevInstance;
    (void)lpCmdLine;
    g_hInst = hInstance;

    InitCommonControls();
    init_ini_path();
    load_all_state();

    W_WNDCLASS wc;
    crt_memset(&wc, 0, sizeof(wc));
    wc.lpfnWndProc = MainWndProc;
    wc.hInstance = hInstance;
    wc.hIcon = W_LoadIcon(hInstance, W_MAKEINTRESOURCE(IDI_APP_ICON));
    wc.hCursor = W_LoadCursor(NULL, W_IDC_ARROW);
    wc.hbrBackground = (HBRUSH)(COLOR_3DFACE + 1);
    wc.lpszClassName = APP_CLASS_NAME;
    W_RegisterClass(&wc);

    W_WNDCLASS wcPage;
    crt_memset(&wcPage, 0, sizeof(wcPage));
    wcPage.lpfnWndProc = PageProc;
    wcPage.hInstance = hInstance;
    wcPage.hCursor = W_LoadCursor(NULL, W_IDC_ARROW);
    wcPage.hbrBackground = (HBRUSH)(COLOR_3DFACE + 1);
    wcPage.lpszClassName = PAGE_CLASS_NAME;
    W_RegisterClass(&wcPage);

    W_WNDCLASS wcSkin;
    crt_memset(&wcSkin, 0, sizeof(wcSkin));
    wcSkin.lpfnWndProc = SkinDlgProc;
    wcSkin.hInstance = hInstance;
    wcSkin.hCursor = W_LoadCursor(NULL, W_IDC_ARROW);
    wcSkin.hbrBackground = (HBRUSH)(COLOR_3DFACE + 1);
    wcSkin.lpszClassName = SKIN_CLASS_NAME;
    W_RegisterClass(&wcSkin);

    DWORD style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX | WS_CLIPCHILDREN;
    RECT rc = {0, 0, 662, 582};
    AdjustWindowRect(&rc, style, TRUE);
    int winW = rc.right - rc.left;
    int winH = rc.bottom - rc.top;
    int scrW = GetSystemMetrics(SM_CXSCREEN);
    int scrH = GetSystemMetrics(SM_CYSCREEN);

    TSTR wTitle[64];
    str_to_tstr("哈夫币折算器", wTitle, 64);

    HWND hwnd = W_CreateWindowEx(0, APP_CLASS_NAME, wTitle, style,
                                (scrW - winW) / 2, (scrH - winH) / 2, winW, winH,
                                NULL, create_main_menu(), hInstance, NULL);
    if (!hwnd) return 1;

    ShowWindow(hwnd, nCmdShow);
    UpdateWindow(hwnd);

    /* Classic Keyboard Accelerators */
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
    HACCEL hAccel = W_CreateAcceleratorTable(accels, (int)(sizeof(accels) / sizeof(accels[0])));

    MSG msg;
    while (W_GetMessage(&msg, NULL, 0, 0) > 0) {
        if (hAccel && W_TranslateAccelerator(hwnd, hAccel, &msg)) continue;
        TranslateMessage(&msg);
        W_DispatchMessage(&msg);
    }

    if (hAccel) DestroyAcceleratorTable(hAccel);
    return (int)msg.wParam;
}
