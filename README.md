# Arena Shooter 3v3 — C mantiq kutubxonasi

**F.I.Sh:** Komilov Jahongir, Halimov Sarvar, Yo'ldoshev G'olib
**Guruh:** SRM002-2
**Fan:** Operatsion tizimlar (4-topshiriq, erkin mavzu)
**Mavzu:** Game loyihasi — Arena Shooter 3v3 (Unity + C kutubxonasi)

## Tavsif
Unity (C#) da yozilgan 3v3 arena shooter o'yini. O'yin mantiqi C tilidagi
dinamik kutubxonada (`oyin_mantiq`) yozilgan va Unity uni `DllImport` (P/Invoke) orqali chaqiradi.

Kutubxona funksiyalari:
- `xarita_yarat` — urug' (seed) bo'yicha simmetrik tasodifiy xarita. O'zining LCG generatori
  (hamma OTda bir xil natija uchun), BFS bilan yopiq joylarni tekshirish, `malloc/free`.
- `eng_qisqa_yol` — BFS (kenglik bo'yicha qidiruv) bilan eng qisqa yo'l.
- `zarar_hisobla` — o'q uchgan masofaga qarab zararni kamaytirish.
- `reyting_tartibla` — `qsort` bilan o'yinchilar reytingi.

Kutubxona dinamik yig'iladi: Linux `.so`, macOS `.dylib`, Windows `.dll`.

## Fayllar
- `oyin_mantiq.c`, `oyin_mantiq.h` — kutubxona
- `test_xarita.c` — kutubxonani terminalda sinash dasturi
- `Makefile` — yig'ish
- `yig.sh` — macOS/Windows uchun yig'ish skripti
- `unity/` — Unity (C#) kodlari

## Ishga tushirish
```
make
./test_xarita 2026      # yoki: make run
```
Boshqa urug' bilan: `./test_xarita 123`. Tozalash: `make clean`.
