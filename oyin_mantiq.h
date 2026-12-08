/*
 * oyin_mantiq.h — Arena Shooter 3v3 o'yinining C tilidagi mantiq kutubxonasi.
 *
 * Unity (C#) bu funksiyalarni DllImport orqali chaqiradi.
 *   macOS   -> oyin_mantiq.dylib
 *   Windows -> oyin_mantiq.dll
 */
#ifndef OYIN_MANTIQ_H
#define OYIN_MANTIQ_H

#if defined(_WIN32)
  #define OYIN_API __declspec(dllexport)
#else
  #define OYIN_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

/* Xarita kataklarining turlari */
enum KatakTuri {
    BOSH       = 0,   /* bo'sh joy, yurish mumkin */
    DEVOR      = 1,   /* baland devor              */
    PAST_TOSIQ = 2,   /* past to'siq               */
    QUTI       = 3    /* quti                      */
};

/*
 * Simmetrik tasodifiy xarita yaratadi.
 *   urug'    — bir xil urug' har doim bir xil xaritani beradi (tarmoqda hamma bir xil xaritani ko'radi)
 *   kenglik, balandlik — xarita o'lchami (kataklarda)
 *   zichlik  — to'siqlar egallaydigan kataklar ulushi (0.0 — 0.35)
 *   To'siqlar bo'laklar bilan qo'yiladi (devor 2-3, past to'siq 2, quti 1 katak),
 *   har bir bo'lak atrofida kamida bitta bo'sh katak qoldiriladi.
 *   natija   — kenglik*balandlik o'lchamdagi massiv, natija[y*kenglik + x]
 * Qaytaradi: nechanchi urinishda to'g'ri xarita topilgani (1..50), 0 — topilmadi (bo'sh xarita), -1 — xato.
 */
OYIN_API int xarita_yarat(int urug, int kenglik, int balandlik, float zichlik, unsigned char *natija);

/*
 * Ikki katak orasidagi eng qisqa yo'l uzunligi (BFS — kenglik bo'yicha qidiruv).
 * Qaytaradi: qadamlar soni yoki -1 (yo'l yo'q).
 */
OYIN_API int eng_qisqa_yol(const unsigned char *xarita, int kenglik, int balandlik,
                           int x1, int y1, int x2, int y2);

/*
 * O'q bosib o'tgan masofaga qarab zararni hisoblaydi.
 * 15 m gacha — to'liq zarar, 35 m va undan uzoqda — yarim zarar, oralig'ida chiziqli kamayadi.
 */
OYIN_API int zarar_hisobla(int asosiy_zarar, float masofa);

/*
 * O'yinchilar reytingi: o'ldirishlar soni bo'yicha kamayish, teng bo'lsa o'limlar bo'yicha o'sish tartibida.
 *   tartib — natija: o'yinchilar indekslari tartiblangan holda (soni ta element)
 * Qaytaradi: 0 — muvaffaqiyat, -1 — xato.
 */
OYIN_API int reyting_tartibla(const int *oldirishlar, const int *olimlar, int soni, int *tartib);

#ifdef __cplusplus
}
#endif

#endif
