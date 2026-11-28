# HavRate — Windows XP Luna Edition (Pure C99 Win32 + ComCtl32 v6, Zero .NET / Zero CRT)
#
# Runs natively out-of-the-box on bare Windows XP RTM / SP1 / SP2 / SP3 (2001–2008)
# as well as Windows Vista / 7 / 8 / 10 / 11 with ZERO external runtimes!
#
# Linked libraries: ONLY kernel32, user32, gdi32, comctl32 (no msvcrt.dll, no libgcc, no .NET).

MINGW_CC      ?= i686-w64-mingw32-gcc
MINGW_WINDRES ?= i686-w64-mingw32-windres
HOST_CC       ?= cc

CORE_DIR      := ../../Core/HavRate.NativeC
DIST_DIR      := dist
TARGET_XP     := $(DIST_DIR)/HavRate-WinXP-Luna.exe

CFLAGS_XP     := -std=c99 -Os -s -march=i586 -Wall -Wextra -Werror \
                 -fno-builtin -fno-asynchronous-unwind-tables -fno-ident \
                 -ffunction-sections -fdata-sections -DHAVRATE_NO_CRT \
                 -DUNICODE -D_UNICODE
LDFLAGS_XP    := -nostdlib -mwindows -Wl,--gc-sections \
                 -Wl,-e,_WinMainCRTStartup \
                 -Wl,--major-subsystem-version,5 -Wl,--minor-subsystem-version,1 \
                 -Wl,--major-os-version,5 -Wl,--minor-os-version,1
WIN32_LIBS    := -lcomctl32 -lgdi32 -luser32 -lkernel32

.PHONY: all test clean

all: $(TARGET_XP)

$(DIST_DIR):
	mkdir -p $(DIST_DIR)

$(DIST_DIR)/resource.o: src/resource.rc src/resource.h src/app.manifest assets/AppIcon.ico | $(DIST_DIR)
	$(MINGW_WINDRES) -I src src/resource.rc -o $(DIST_DIR)/resource.o

$(TARGET_XP): src/main.c $(CORE_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(DIST_DIR)/resource.o | $(DIST_DIR)
	$(MINGW_CC) $(CFLAGS_XP) -I $(CORE_DIR) -I src \
		src/main.c $(CORE_DIR)/havoc_core.c $(CORE_DIR)/win_crt.c $(DIST_DIR)/resource.o \
		$(LDFLAGS_XP) $(WIN32_LIBS) -o $@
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
