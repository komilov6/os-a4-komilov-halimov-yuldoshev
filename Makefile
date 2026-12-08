CC = gcc
CFLAGS = -O2 -Wall

all: test_xarita liboyin_mantiq.so

test_xarita: test_xarita.c oyin_mantiq.c oyin_mantiq.h
	$(CC) $(CFLAGS) -o test_xarita test_xarita.c oyin_mantiq.c

liboyin_mantiq.so: oyin_mantiq.c oyin_mantiq.h
	$(CC) $(CFLAGS) -shared -fPIC -o liboyin_mantiq.so oyin_mantiq.c

run: test_xarita
	./test_xarita 2026

clean:
	rm -f test_xarita liboyin_mantiq.so

.PHONY: all run clean
