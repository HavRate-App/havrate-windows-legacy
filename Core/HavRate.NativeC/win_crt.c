#include "win_crt.h"

/*
 * Zero-CRT runtime helpers for bare Windows 95 / 98 / 2000 / XP builds (-nostdlib).
 * Eliminates msvcrt.dll, ucrtbase.dll, and libgcc completely.
 */

void *crt_memset(void *dst, int c, size_t n) {
    unsigned char *p = (unsigned char *)dst;
    unsigned char v = (unsigned char)c;
    while (n--) {
        *p++ = v;
    }
    return dst;
}

void *crt_memcpy(void *dst, const void *src, size_t n) {
    unsigned char *d = (unsigned char *)dst;
    const unsigned char *s = (const unsigned char *)src;
    while (n--) {
        *d++ = *s++;
    }
    return dst;
}

void *crt_memmove(void *dst, const void *src, size_t n) {
    unsigned char *d = (unsigned char *)dst;
    const unsigned char *s = (const unsigned char *)src;
    if (d == s || n == 0) return dst;
    if (d < s) {
        while (n--) *d++ = *s++;
    } else {
        d += n;
        s += n;
        while (n--) *--d = *--s;
    }
    return dst;
}

#ifdef HAVRATE_NO_CRT
/* Export standard C names for compiler-generated struct copy/zero intrinsics */
void *memset(void *dst, int c, size_t n) { return crt_memset(dst, c, n); }
void *memcpy(void *dst, const void *src, size_t n) { return crt_memcpy(dst, src, n); }
void *memmove(void *dst, const void *src, size_t n) { return crt_memmove(dst, src, n); }
#endif

size_t crt_strlen(const char *s) {
    size_t n = 0;
    if (!s) return 0;
    while (s[n] != '\0') n++;
    return n;
}

int crt_strcmp(const char *a, const char *b) {
    while (*a && (*a == *b)) {
        a++;
        b++;
    }
    return (int)(unsigned char)(*a) - (int)(unsigned char)(*b);
}

char *crt_strcpy(char *dst, const char *src) {
    char *r = dst;
    while ((*dst++ = *src++) != '\0') {}
    return r;
}

char *crt_strncpy(char *dst, const char *src, size_t n) {
    size_t i = 0;
    for (; i < n && src[i] != '\0'; i++) dst[i] = src[i];
    for (; i < n; i++) dst[i] = '\0';
    return dst;
}

char *crt_strncat(char *dst, const char *src, size_t max_append) {
    size_t len = crt_strlen(dst);
    size_t i = 0;
    while (i < max_append && src[i] != '\0') {
        dst[len + i] = src[i];
        i++;
    }
    dst[len + i] = '\0';
    return dst;
}

char *crt_strrchr(const char *s, int c) {
    const char *last = NULL;
    if (!s) return NULL;
    for (; *s; s++) {
        if ((unsigned char)*s == (unsigned char)c) last = s;
    }
    if ((unsigned char)c == 0) return (char *)s;
    return (char *)last;
}

const char *crt_strstr(const char *hay, const char *needle) {
    if (!hay || !needle) return NULL;
    if (needle[0] == '\0') return hay;
    for (const char *h = hay; *h; h++) {
        const char *p = h;
        const char *q = needle;
        while (*p && *q && *p == *q) {
            p++;
            q++;
        }
        if (*q == '\0') return h;
    }
    return NULL;
}

static char to_lower_ascii_c(char c) {
    return (c >= 'A' && c <= 'Z') ? (char)(c + ('a' - 'A')) : c;
}

int crt_stristr_ascii(const char *hay, const char *needle) {
    if (!hay || !needle) return 0;
    if (needle[0] == '\0') return 1;
    for (const char *h = hay; *h; h++) {
        const char *p = h;
        const char *q = needle;
        while (*p && *q && to_lower_ascii_c(*p) == to_lower_ascii_c(*q)) {
            p++;
            q++;
        }
        if (*q == '\0') return 1;
    }
    return 0;
}

long crt_strtol10(const char *s) {
    if (!s) return 0;
    while (*s == ' ' || *s == '\t') s++;
    int neg = 0;
    if (*s == '-') { neg = 1; s++; }
    else if (*s == '+') { s++; }
    long v = 0;
    while (*s >= '0' && *s <= '9') {
        if (v > 200000000L) break;
        v = v * 10L + (long)(*s - '0');
        s++;
    }
    return neg ? -v : v;
}

static void put_ch(char *buf, size_t sz, size_t *pos, char c) {
    if (*pos + 1 < sz) {
        buf[*pos] = c;
    }
    (*pos)++;
}

static void put_uint_a(char *buf, size_t sz, size_t *pos, unsigned long val,
                       unsigned long base, int width, char pad, int neg) {
    char tmp[32];
    int n = 0;
    if (val == 0) {
        tmp[n++] = '0';
    } else {
        while (val > 0 && n < 30) {
            unsigned long d = val % base;
            tmp[n++] = (char)(d < 10 ? ('0' + d) : ('a' + (d - 10)));
            val /= base;
        }
    }
    int total = n + (neg ? 1 : 0);
    if (neg && pad == '0') {
        put_ch(buf, sz, pos, '-');
    }
    while (total < width) {
        put_ch(buf, sz, pos, pad);
        total++;
    }
    if (neg && pad != '0') {
        put_ch(buf, sz, pos, '-');
    }
    while (n > 0) {
        put_ch(buf, sz, pos, tmp[--n]);
    }
}

int crt_vsnprintf(char *buf, size_t sz, const char *fmt, va_list ap) {
    size_t pos = 0;
    if (!fmt) {
        if (buf && sz > 0) buf[0] = '\0';
        return 0;
    }
    for (const char *p = fmt; *p; p++) {
        if (*p != '%') {
            put_ch(buf, sz, &pos, *p);
            continue;
        }
        p++;
        if (*p == '%') {
            put_ch(buf, sz, &pos, '%');
            continue;
        }
        char pad = ' ';
        if (*p == '0') {
            pad = '0';
            p++;
        }
        int width = 0;
        while (*p >= '0' && *p <= '9') {
            width = width * 10 + (*p - '0');
            p++;
        }
        int is_long = 0;
        if (*p == 'l') {
            is_long = 1;
            p++;
        }
        switch (*p) {
            case 's': {
                const char *s = va_arg(ap, const char *);
                if (!s) s = "";
                while (*s) put_ch(buf, sz, &pos, *s++);
                break;
            }
            case 'c': {
                char c = (char)va_arg(ap, int);
                put_ch(buf, sz, &pos, c);
                break;
            }
            case 'd':
            case 'i': {
                long v = is_long ? va_arg(ap, long) : (long)va_arg(ap, int);
                int neg = (v < 0);
                unsigned long uv = neg ? (unsigned long)(-(v + 1)) + 1UL : (unsigned long)v;
                put_uint_a(buf, sz, &pos, uv, 10UL, width, pad, neg);
                break;
            }
            case 'u': {
                unsigned long uv = is_long ? va_arg(ap, unsigned long) : (unsigned long)va_arg(ap, unsigned int);
                put_uint_a(buf, sz, &pos, uv, 10UL, width, pad, 0);
                break;
            }
            case 'x': {
                unsigned long uv = is_long ? va_arg(ap, unsigned long) : (unsigned long)va_arg(ap, unsigned int);
                put_uint_a(buf, sz, &pos, uv, 16UL, width, pad, 0);
                break;
            }
            default:
                if (*p) put_ch(buf, sz, &pos, *p);
                break;
        }
        if (*p == '\0') break;
    }
    if (buf && sz > 0) {
        buf[(pos < sz) ? pos : (sz - 1)] = '\0';
    }
    return (int)pos;
}

int crt_snprintf(char *buf, size_t sz, const char *fmt, ...) {
    va_list ap;
    va_start(ap, fmt);
    int r = crt_vsnprintf(buf, sz, fmt, ap);
    va_end(ap);
    return r;
}

/* ==================== Wide String Helpers ==================== */

size_t crt_wcslen(const wchar_t *s) {
    size_t n = 0;
    if (!s) return 0;
    while (s[n] != 0) n++;
    return n;
}

wchar_t *crt_wcscpy(wchar_t *dst, const wchar_t *src) {
    wchar_t *r = dst;
    while ((*dst++ = *src++) != 0) {}
    return r;
}

wchar_t *crt_wcsncpy(wchar_t *dst, const wchar_t *src, size_t n) {
    size_t i = 0;
    for (; i < n && src[i] != 0; i++) dst[i] = src[i];
    for (; i < n; i++) dst[i] = 0;
    return dst;
}

wchar_t *crt_wcsncat(wchar_t *dst, const wchar_t *src, size_t max_append) {
    size_t len = crt_wcslen(dst);
    size_t i = 0;
    while (i < max_append && src[i] != 0) {
        dst[len + i] = src[i];
        i++;
    }
    dst[len + i] = 0;
    return dst;
}

wchar_t *crt_wcsrchr(const wchar_t *s, wchar_t c) {
    const wchar_t *last = NULL;
    if (!s) return NULL;
    for (; *s; s++) {
        if (*s == c) last = s;
    }
    if (c == 0) return (wchar_t *)s;
    return (wchar_t *)last;
}

int crt_wcscmp(const wchar_t *a, const wchar_t *b) {
    while (*a && (*a == *b)) {
        a++;
        b++;
    }
    return (int)(unsigned int)(*a) - (int)(unsigned int)(*b);
}

static wchar_t to_lower_ascii_w(wchar_t c) {
    return (c >= L'A' && c <= L'Z') ? (wchar_t)(c + (L'a' - L'A')) : c;
}

int crt_wcsistr_ascii(const wchar_t *hay, const wchar_t *needle) {
    if (!hay || !needle) return 0;
    if (needle[0] == 0) return 1;
    for (const wchar_t *h = hay; *h; h++) {
        const wchar_t *p = h;
        const wchar_t *q = needle;
        while (*p && *q && to_lower_ascii_w(*p) == to_lower_ascii_w(*q)) {
            p++;
            q++;
        }
        if (*q == 0) return 1;
    }
    return 0;
}

static void put_wch(wchar_t *buf, size_t sz, size_t *pos, wchar_t c) {
    if (*pos + 1 < sz) {
        buf[*pos] = c;
    }
    (*pos)++;
}

static void put_uint_w(wchar_t *buf, size_t sz, size_t *pos, unsigned long val,
                       unsigned long base, int width, wchar_t pad, int neg) {
    wchar_t tmp[32];
    int n = 0;
    if (val == 0) {
        tmp[n++] = L'0';
    } else {
        while (val > 0 && n < 30) {
            unsigned long d = val % base;
            tmp[n++] = (wchar_t)(d < 10 ? (L'0' + d) : (L'a' + (d - 10)));
            val /= base;
        }
    }
    int total = n + (neg ? 1 : 0);
    if (neg && pad == L'0') {
        put_wch(buf, sz, pos, L'-');
    }
    while (total < width) {
        put_wch(buf, sz, pos, pad);
        total++;
    }
    if (neg && pad != L'0') {
        put_wch(buf, sz, pos, L'-');
    }
    while (n > 0) {
        put_wch(buf, sz, pos, tmp[--n]);
    }
}

int crt_vsnwprintf(wchar_t *buf, size_t sz, const wchar_t *fmt, va_list ap) {
    size_t pos = 0;
    if (!fmt) {
        if (buf && sz > 0) buf[0] = 0;
        return 0;
    }
    for (const wchar_t *p = fmt; *p; p++) {
        if (*p != L'%') {
            put_wch(buf, sz, &pos, *p);
            continue;
        }
        p++;
        if (*p == L'%') {
            put_wch(buf, sz, &pos, L'%');
            continue;
        }
        wchar_t pad = L' ';
        if (*p == L'0') {
            pad = L'0';
            p++;
        }
        int width = 0;
        while (*p >= L'0' && *p <= L'9') {
            width = width * 10 + (int)(*p - L'0');
            p++;
        }
        int is_long = 0;
        if (*p == L'l') {
            is_long = 1;
            p++;
        }
        switch (*p) {
            case L's': {
                const wchar_t *s = va_arg(ap, const wchar_t *);
                if (!s) s = L"";
                while (*s) put_wch(buf, sz, &pos, *s++);
                break;
            }
            case L'c': {
                wchar_t c = (wchar_t)va_arg(ap, int);
                put_wch(buf, sz, &pos, c);
                break;
            }
            case L'd':
            case L'i': {
                long v = is_long ? va_arg(ap, long) : (long)va_arg(ap, int);
                int neg = (v < 0);
                unsigned long uv = neg ? (unsigned long)(-(v + 1)) + 1UL : (unsigned long)v;
                put_uint_w(buf, sz, &pos, uv, 10UL, width, pad, neg);
                break;
            }
            case L'u': {
                unsigned long uv = is_long ? va_arg(ap, unsigned long) : (unsigned long)va_arg(ap, unsigned int);
                put_uint_w(buf, sz, &pos, uv, 10UL, width, pad, 0);
                break;
            }
            case L'x': {
                unsigned long uv = is_long ? va_arg(ap, unsigned long) : (unsigned long)va_arg(ap, unsigned int);
                put_uint_w(buf, sz, &pos, uv, 16UL, width, pad, 0);
                break;
            }
            default:
                if (*p) put_wch(buf, sz, &pos, *p);
                break;
        }
        if (*p == 0) break;
    }
    if (buf && sz > 0) {
        buf[(pos < sz) ? pos : (sz - 1)] = 0;
    }
    return (int)pos;
}

int crt_snwprintf(wchar_t *buf, size_t sz, const wchar_t *fmt, ...) {
    va_list ap;
    va_start(ap, fmt);
    int r = crt_vsnwprintf(buf, sz, fmt, ap);
    va_end(ap);
    return r;
}

int crt_utf8_to_utf16(const char *u8, uint16_t *out, int out_cap) {
    if (!out || out_cap <= 0) return 0;
    if (!u8) {
        out[0] = 0;
        return 1;
    }
    int pos = 0;
    const unsigned char *p = (const unsigned char *)u8;
    while (*p && pos + 1 < out_cap) {
        uint32_t cp = 0;
        if (*p < 0x80) {
            cp = *p++;
        } else if ((*p & 0xE0) == 0xC0 && p[1]) {
            cp = ((uint32_t)(p[0] & 0x1F) << 6) | (uint32_t)(p[1] & 0x3F);
            p += 2;
        } else if ((*p & 0xF0) == 0xE0 && p[1] && p[2]) {
            cp = ((uint32_t)(p[0] & 0x0F) << 12) | ((uint32_t)(p[1] & 0x3F) << 6) | (uint32_t)(p[2] & 0x3F);
            p += 3;
        } else if ((*p & 0xF8) == 0xF0 && p[1] && p[2] && p[3]) {
            cp = ((uint32_t)(p[0] & 0x07) << 18) | ((uint32_t)(p[1] & 0x3F) << 12) |
                 ((uint32_t)(p[2] & 0x3F) << 6) | (uint32_t)(p[3] & 0x3F);
            p += 4;
        } else {
            cp = '?';
            p++;
        }
        if (cp <= 0xFFFF) {
            out[pos++] = (uint16_t)cp;
        } else if (pos + 2 < out_cap) {
            cp -= 0x10000;
            out[pos++] = (uint16_t)(0xD800 + (cp >> 10));
            out[pos++] = (uint16_t)(0xDC00 + (cp & 0x3FF));
        }
    }
    out[pos] = 0;
    return pos + 1;
}

int crt_utf16_to_utf8(const uint16_t *w, char *out, int out_cap) {
    if (!out || out_cap <= 0) return 0;
    if (!w) {
        out[0] = '\0';
        return 1;
    }
    int pos = 0;
    while (*w && pos + 1 < out_cap) {
        uint32_t cp = *w++;
        if (cp >= 0xD800 && cp <= 0xDBFF && *w >= 0xDC00 && *w <= 0xDFFF) {
            cp = 0x10000 + (((cp - 0xD800) << 10) | ((uint32_t)(*w++) - 0xDC00));
        }
        if (cp < 0x80) {
            out[pos++] = (char)cp;
        } else if (cp < 0x800) {
            if (pos + 2 >= out_cap) break;
            out[pos++] = (char)(0xC0 | (cp >> 6));
            out[pos++] = (char)(0x80 | (cp & 0x3F));
        } else if (cp < 0x10000) {
            if (pos + 3 >= out_cap) break;
            out[pos++] = (char)(0xE0 | (cp >> 12));
            out[pos++] = (char)(0x80 | ((cp >> 6) & 0x3F));
            out[pos++] = (char)(0x80 | (cp & 0x3F));
        } else {
            if (pos + 4 >= out_cap) break;
            out[pos++] = (char)(0xF0 | (cp >> 18));
            out[pos++] = (char)(0x80 | ((cp >> 12) & 0x3F));
            out[pos++] = (char)(0x80 | ((cp >> 6) & 0x3F));
            out[pos++] = (char)(0x80 | (cp & 0x3F));
        }
    }
    out[pos] = '\0';
    return pos + 1;
}

/* ==================== i686 MinGW -nostdlib Entry & Stack Probe ==================== */

#if defined(_WIN32) && defined(HAVRATE_NO_CRT)
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>

#if defined(__i386__)
/* Textbook i386 ___chkstk_ms: touches guard pages every 4KB without altering ESP or clobbering regs */
__asm__(
    ".text\n"
    ".globl ___chkstk_ms\n"
    "___chkstk_ms:\n"
    "  pushl %ecx\n"
    "  pushl %eax\n"
    "  cmpl $0x1000, %eax\n"
    "  leal 12(%esp), %ecx\n"
    "  jb 2f\n"
    "1:\n"
    "  subl $0x1000, %ecx\n"
    "  orl $0x0, (%ecx)\n"
    "  subl $0x1000, %eax\n"
    "  cmpl $0x1000, %eax\n"
    "  ja 1b\n"
    "2:\n"
    "  subl %eax, %ecx\n"
    "  orl $0x0, (%ecx)\n"
    "  popl %eax\n"
    "  popl %ecx\n"
    "  ret\n"
);
#endif

void WinMainCRTStartup(void) {
    HINSTANCE hInst = GetModuleHandleA(NULL);
    int rc = WinMain(hInst, NULL, (LPSTR)"", SW_SHOWNORMAL);
    ExitProcess((UINT)rc);
}
#endif
