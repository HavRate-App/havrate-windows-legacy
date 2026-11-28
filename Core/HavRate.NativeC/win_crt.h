#ifndef HAVRATE_WIN_CRT_H
#define HAVRATE_WIN_CRT_H

#include <stddef.h>
#include <stdint.h>
#include <stdarg.h>

#ifdef __cplusplus
extern "C" {
#endif

/* Compiler-emitted freestanding memory intrinsics */
void *crt_memset(void *dst, int c, size_t n);
void *crt_memcpy(void *dst, const void *src, size_t n);
void *crt_memmove(void *dst, const void *src, size_t n);

/* Narrow string helpers (zero msvcrt.dll dependency) */
size_t crt_strlen(const char *s);
int crt_strcmp(const char *a, const char *b);
char *crt_strcpy(char *dst, const char *src);
char *crt_strncpy(char *dst, const char *src, size_t n);
char *crt_strncat(char *dst, const char *src, size_t max_append);
char *crt_strrchr(const char *s, int c);
const char *crt_strstr(const char *hay, const char *needle);
int crt_stristr_ascii(const char *hay, const char *needle);
long crt_strtol10(const char *s);
int crt_vsnprintf(char *buf, size_t sz, const char *fmt, va_list ap);
int crt_snprintf(char *buf, size_t sz, const char *fmt, ...);

/* Wide string helpers (UTF-16 on Windows, zero msvcrt.dll dependency) */
size_t crt_wcslen(const wchar_t *s);
wchar_t *crt_wcscpy(wchar_t *dst, const wchar_t *src);
wchar_t *crt_wcsncpy(wchar_t *dst, const wchar_t *src, size_t n);
wchar_t *crt_wcsncat(wchar_t *dst, const wchar_t *src, size_t max_append);
wchar_t *crt_wcsrchr(const wchar_t *s, wchar_t c);
int crt_wcscmp(const wchar_t *a, const wchar_t *b);
int crt_wcsistr_ascii(const wchar_t *hay, const wchar_t *needle);
int crt_vsnwprintf(wchar_t *buf, size_t sz, const wchar_t *fmt, va_list ap);
int crt_snwprintf(wchar_t *buf, size_t sz, const wchar_t *fmt, ...);

/* Pure-C UTF-8 <-> UTF-16LE converters (works even on bare 1996 Windows NT 4.0 without CP_UTF8) */
int crt_utf8_to_utf16(const char *u8, uint16_t *out, int out_cap);
int crt_utf16_to_utf8(const uint16_t *w, char *out, int out_cap);

#ifdef __cplusplus
}
#endif

#endif
