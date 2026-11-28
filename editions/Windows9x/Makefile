CC      ?= i686-w64-mingw32-gcc
WINDRES ?= i686-w64-mingw32-windres
HOST_CC ?= gcc

CFLAGS  = -std=c99 -Os -Wall -Wextra -march=i586 -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0500 -D_WIN32_IE=0x0500
LDFLAGS = -mwindows -s -static-libgcc -Wl,--subsystem,windows:4.0
LIBS    = -lcomctl32 -lgdi32 -luser32 -lkernel32

OUT     = dist/HavRate-Win9x-Classic.exe

.PHONY: all test clean

all: $(OUT)

dist:
	mkdir -p dist

dist/resource.o: src/resource.rc src/resource.h assets/AppIcon.ico | dist
	$(WINDRES) -I . -I src src/resource.rc -o dist/resource.o

$(OUT): src/main.c src/havoc_core.c src/havoc_core.h src/resource.h dist/resource.o | dist
	$(CC) $(CFLAGS) src/main.c src/havoc_core.c dist/resource.o $(LDFLAGS) $(LIBS) -o $(OUT)

test: src/havoc_core.c src/havoc_core.h tests/test_core.c
	$(HOST_CC) -std=c99 -Wall -Wextra -Werror -O2 src/havoc_core.c tests/test_core.c -o dist_test_core
	./dist_test_core
	rm -f dist_test_core

clean:
	rm -rf dist dist_test_core
