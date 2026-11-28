# HavRate — Windows 95 / 98 / 2000 Classic Edition (Dual Single-EXE, Zero CRT / Zero msvcrt.dll)
#
# Targets produced:
#   1. dist/HavRate-Win95-98-Classic-GBK.exe     — 100% ANSI 'A' Win32 + GBK (CP936) strings
#      Boots natively on bare August 1995 Windows 95 RTM, Windows 98 / 98 SE / ME!
#   2. dist/HavRate-Win2000-Classic-Unicode.exe  — 100% Unicode 'W' Win32 + pure-C UTF-8<->UTF-16
#      Boots natively on bare Windows NT 4.0 / 2000 / XP / Vista / 7 / 10 / 11 (any locale)!
#
# Zero runtime dependencies: compiled with -nostdlib -fno-builtin and pure 32-bit math
# (no msvcrt.dll, no ucrtbase.dll, no libgcc, no .NET, no VC++ Redistributable).

MINGW_CC      ?= i686-w64-mingw32-gcc
MINGW_WINDRES ?= i686-w64-mingw32-windres
HOST_CC       ?= cc
PYTHON        ?= python3

CORE_DIR      := ../../Core/HavRate.NativeC
DIST_DIR      := dist
GBK_DIR       := $(DIST_DIR)/gbk_src
TARGET_95     := $(DIST_DIR)/HavRate-Win95-98-Classic-GBK.exe
TARGET_2000   := $(DIST_DIR)/HavRate-Win2000-Classic-Unicode.exe

CFLAGS_COMMON := -std=c99 -Os -s -march=i486 -Wall -Wextra -Werror \
                 -fno-builtin -fno-asynchronous-unwind-tables -fno-ident \
                 -ffunction-sections -fdata-sections -DHAVRATE_NO_CRT
LDFLAGS_WIN95 := -nostdlib -mwindows -Wl,--gc-sections \
                 -Wl,-e,_WinMainCRTStartup \
                 -Wl,--major-subsystem-version,4 -Wl,--minor-subsystem-version,0 \
                 -Wl,--major-os-version,4 -Wl,--minor-os-version,0
WIN32_LIBS    := -lcomctl32 -lgdi32 -luser32 -lkernel32

.PHONY: all win95 win2000 test clean

all: win95 win2000

$(DIST_DIR):
	mkdir -p $(DIST_DIR)

$(DIST_DIR)/resource.o: src/resource.rc src/resource.h assets/AppIcon.ico | $(DIST_DIR)
	$(MINGW_WINDRES) -I src src/resource.rc -o $(DIST_DIR)/resource.o

$(GBK_DIR)/havoc_core.c: $(CORE_DIR)/havoc_core.c $(CORE_DIR)/tools/utf8_to_gbk_c.py | $(DIST_DIR)
	mkdir -p $(GBK_DIR)
	$(PYTHON) $(CORE_DIR)/tools/utf8_to_gbk_c.py $(CORE_DIR)/havoc_core.c $@

$(GBK_DIR)/main.c: src/main.c $(CORE_DIR)/tools/utf8_to_gbk_c.py | $(DIST_DIR)
	mkdir -p $(GBK_DIR)
	$(PYTHON) $(CORE_DIR)/tools/utf8_to_gbk_c.py src/main.c $@

win95: $(TARGET_95)
$(TARGET_95): $(GBK_DIR)/main.c $(GBK_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(DIST_DIR)/resource.o | $(DIST_DIR)
	$(MINGW_CC) $(CFLAGS_COMMON) -DHAVRATE_ANSI_GBK \
		-I $(CORE_DIR) -I src \
		$(GBK_DIR)/main.c $(GBK_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(DIST_DIR)/resource.o \
		$(LDFLAGS_WIN95) $(WIN32_LIBS) -o $@
	ls -lh $@

win2000: $(TARGET_2000)
$(TARGET_2000): src/main.c $(CORE_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(DIST_DIR)/resource.o | $(DIST_DIR)
	$(MINGW_CC) $(CFLAGS_COMMON) -DUNICODE -D_UNICODE \
		-I $(CORE_DIR) -I src \
		src/main.c $(CORE_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(DIST_DIR)/resource.o \
		$(LDFLAGS_WIN95) $(WIN32_LIBS) -o $@
	ls -lh $@

test:
	mkdir -p $(DIST_DIR)
	$(HOST_CC) -std=c99 -O2 -Wall -Wextra -Werror \
		-I $(CORE_DIR) \
		$(CORE_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(CORE_DIR)/tests/test_core.c \
		-o $(DIST_DIR)/test_core
	./$(DIST_DIR)/test_core
	rm -f $(DIST_DIR)/test_core

clean:
	rm -rf $(DIST_DIR)
