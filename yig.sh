#!/bin/sh
# C kutubxonasini yig'ish (Mac'da ishga tushiriladi):  sh yig.sh
set -e
cd "$(dirname "$0")"
mkdir -p chiqish

# macOS: Apple silicon + Intel uchun bitta fayl
clang -O2 -Wall -shared -fPIC -arch arm64 -arch x86_64 -o chiqish/oyin_mantiq.dylib oyin_mantiq.c
echo "Tayyor: chiqish/oyin_mantiq.dylib"

# Terminalda sinash dasturi
clang -O2 -Wall -o chiqish/test_xarita test_xarita.c oyin_mantiq.c
echo "Tayyor: chiqish/test_xarita"

# Windows (64-bit) — avval:  brew install mingw-w64
if command -v x86_64-w64-mingw32-gcc >/dev/null 2>&1; then
    x86_64-w64-mingw32-gcc -O2 -Wall -shared -o chiqish/oyin_mantiq.dll oyin_mantiq.c
    echo "Tayyor: chiqish/oyin_mantiq.dll"
else
    echo "Windows DLL yig'ilmadi. O'rnating:  brew install mingw-w64"
fi
