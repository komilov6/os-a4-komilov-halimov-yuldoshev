/*
 * oyin_mantiq.c — Arena Shooter 3v3: xarita generatsiyasi, yo'l qidirish va zarar hisobi.
 */
#include "oyin_mantiq.h"
#include <stdlib.h>
#include <string.h>

/* ---------- Tasodifiy sonlar generatori ----------
 * Standart rand() har xil operatsion tizimda har xil natija beradi.
 * Mac, Windows va Android'dagi o'yinchilar bir xil xaritani ko'rishi uchun
 * o'zimizning LCG (chiziqli kongruent generator) dan foydalanamiz.          */
typedef struct { unsigned int holat; } Tasodif;

static unsigned int keyingi_son(Tasodif *t)
{
    t->holat = t->holat * 1664525u + 1013904223u;
    return t->holat;
}

/* [0, 1) oralig'idagi tasodifiy son */
static float tasodifiy01(Tasodif *t)
{
    return (keyingi_son(t) >> 8) / 16777216.0f;
}

/* Bazalar joylashgan hudud bo'sh qolishi shart */
static int baza_hududimi(int x, int y, int kenglik, int balandlik)
{
    int orta = balandlik / 2;
    int chekkada = (x <= 3) || (x >= kenglik - 4);
    return chekkada && y >= orta - 3 && y <= orta + 3;
}

/* Bo'lakni (bx, by) dan boshlab qo'yish mumkinmi:
 * xarita ichida, baza hududidan tashqarida, chap yarmida va atrofidagi 8 qo'shni katak bo'sh bo'lishi kerak. */
static int bolak_sigadimi(const unsigned char *xarita, int kenglik, int balandlik, int yarim,
                          int bx, int by, int uzunlik, int gorizontal)
{
    for (int i = 0; i < uzunlik; i++) {
        int x = bx + (gorizontal ? i : 0);
        int y = by + (gorizontal ? 0 : i);
        if (x >= yarim || y >= balandlik) return 0;
        if (x == 0 || y == 0 || y == balandlik - 1) return 0;     /* tashqi devor bo'yidagi yo'lak */
        if (baza_hududimi(x, y, kenglik, balandlik)) return 0;

        for (int qy = y - 1; qy <= y + 1; qy++)
            for (int qx = x - 1; qx <= x + 1; qx++) {
                if (qx < 0 || qy < 0 || qx >= kenglik || qy >= balandlik) continue;
                if (xarita[qy * kenglik + qx] != BOSH) return 0;
            }
    }
    return 1;
}

/* ---------- BFS (kenglik bo'yicha qidiruv) ----------
 * (bx, by) katakdan boshlab har bir bo'sh katakkacha bo'lgan masofani hisoblaydi.
 * Qaytaradi: yetib borilgan bo'sh kataklar soni.                              */
static int bfs(const unsigned char *xarita, int kenglik, int balandlik,
               int bx, int by, int *masofa, int *navbat)
{
    static const int dx[4] = { 1, -1, 0, 0 };
    static const int dy[4] = { 0, 0, 1, -1 };
    int n = kenglik * balandlik;
    int bosh = 0, oxir = 0, yetildi = 0;

    for (int i = 0; i < n; i++) masofa[i] = -1;
    if (xarita[by * kenglik + bx] != BOSH) return 0;

    masofa[by * kenglik + bx] = 0;
    navbat[oxir++] = by * kenglik + bx;

    while (bosh < oxir) {
        int joriy = navbat[bosh++];
        int x = joriy % kenglik, y = joriy / kenglik;
        yetildi++;

        for (int k = 0; k < 4; k++) {
            int nx = x + dx[k], ny = y + dy[k];
            if (nx < 0 || ny < 0 || nx >= kenglik || ny >= balandlik) continue;
            int qoshni = ny * kenglik + nx;
            if (xarita[qoshni] != BOSH || masofa[qoshni] != -1) continue;
            masofa[qoshni] = masofa[joriy] + 1;
            navbat[oxir++] = qoshni;
        }
    }
    return yetildi;
}

OYIN_API int xarita_yarat(int urug, int kenglik, int balandlik, float zichlik, unsigned char *natija)
{
    if (!natija || kenglik < 7 || balandlik < 7) return -1;
    if (zichlik < 0.0f) zichlik = 0.0f;
    if (zichlik > 0.35f) zichlik = 0.35f;

    int n = kenglik * balandlik;
    int *masofa = (int *)malloc(sizeof(int) * n);
    int *navbat = (int *)malloc(sizeof(int) * n);
    if (!masofa || !navbat) { free(masofa); free(navbat); return -1; }

    Tasodif t = { (unsigned int)urug ^ 0x9E3779B9u };
    int yarim = (kenglik + 1) / 2;          /* chap yarmi + o'rta ustun */

    for (int urinish = 1; urinish <= 50; urinish++) {
        memset(natija, BOSH, (size_t)n);

        /* 1) To'siqlarni "bo'lak" sifatida qo'yamiz: devor 2-3 katak, past to'siq 2 katak, quti 1 katak.
         *    Har bir bo'lak atrofida kamida bitta bo'sh katak qoladi — o'tish yo'llari ochiq bo'ladi.
         *    Chap yarmiga qo'yilgan har bir bo'lak o'ng yarmiga ko'zgudek nusxalanadi. */
        int maqsad = (int)(zichlik * yarim * balandlik);   /* chap yarmidagi to'siq kataklar soni */
        int qoyildi = 0;

        /* Markazda doim vertikal devor — bazalar o'rtasidagi to'g'ri chiziqni to'sadi */
        int mx = kenglik / 2, my = balandlik / 2;
        for (int dy = -1; dy <= 1; dy++) natija[(my + dy) * kenglik + mx] = DEVOR;
        qoyildi += 2;

        for (int sinov = 0; sinov < 400 && qoyildi < maqsad; sinov++) {
            int bx = (int)(tasodifiy01(&t) * yarim);
            int by = (int)(tasodifiy01(&t) * balandlik);
            float r = tasodifiy01(&t);
            int gorizontal = tasodifiy01(&t) < 0.5f;

            unsigned char tur;
            int uzunlik;
            if (r < 0.4f)       { tur = DEVOR;      uzunlik = 2 + (tasodifiy01(&t) < 0.5f); }
            else if (r < 0.75f) { tur = PAST_TOSIQ; uzunlik = 2; }
            else                { tur = QUTI;       uzunlik = 1; }

            if (bolak_sigadimi(natija, kenglik, balandlik, yarim, bx, by, uzunlik, gorizontal)) {
                for (int i = 0; i < uzunlik; i++) {
                    int x = bx + (gorizontal ? i : 0);
                    int y = by + (gorizontal ? 0 : i);
                    natija[y * kenglik + x] = tur;
                    natija[y * kenglik + (kenglik - 1 - x)] = tur;
                }
                qoyildi += uzunlik;
            }
        }

        /* 2) Tekshiruv: har bir bo'sh katakka bazadan yetib borish mumkinmi?
         *    Yopiq "cho'ntak"lar bo'lsa, xarita rad etiladi va qaytadan yaratiladi. */
        int bosh_kataklar = 0;
        for (int i = 0; i < n; i++) if (natija[i] == BOSH) bosh_kataklar++;

        int yetildi = bfs(natija, kenglik, balandlik, 1, balandlik / 2, masofa, navbat);
        if (yetildi == bosh_kataklar) {
            free(masofa); free(navbat);
            return urinish;
        }
    }

    memset(natija, BOSH, (size_t)n);         /* 50 urinishda topilmasa — bo'sh xarita */
    free(masofa); free(navbat);
    return 0;
}

OYIN_API int eng_qisqa_yol(const unsigned char *xarita, int kenglik, int balandlik,
                           int x1, int y1, int x2, int y2)
{
    if (!xarita || kenglik <= 0 || balandlik <= 0) return -1;
    if (x1 < 0 || y1 < 0 || x2 < 0 || y2 < 0 ||
        x1 >= kenglik || x2 >= kenglik || y1 >= balandlik || y2 >= balandlik) return -1;

    int n = kenglik * balandlik;
    int *masofa = (int *)malloc(sizeof(int) * n);
    int *navbat = (int *)malloc(sizeof(int) * n);
    if (!masofa || !navbat) { free(masofa); free(navbat); return -1; }

    bfs(xarita, kenglik, balandlik, x1, y1, masofa, navbat);
    int natija = masofa[y2 * kenglik + x2];

    free(masofa); free(navbat);
    return natija;
}

OYIN_API int zarar_hisobla(int asosiy_zarar, float masofa)
{
    const float yaqin = 15.0f, uzoq = 35.0f;
    if (masofa <= yaqin) return asosiy_zarar;
    if (masofa >= uzoq) return asosiy_zarar / 2;

    float ulush = 1.0f - 0.5f * (masofa - yaqin) / (uzoq - yaqin);
    return (int)(asosiy_zarar * ulush + 0.5f);
}

/* ---------- Reyting: o'ldirishlar kamayish, o'limlar o'sish tartibida ---------- */
typedef struct { int indeks, oldirish, olim; } ReytingQator;

static int reyting_solishtir(const void *a, const void *b)
{
    const ReytingQator *x = (const ReytingQator *)a;
    const ReytingQator *y = (const ReytingQator *)b;
    if (x->oldirish != y->oldirish) return y->oldirish - x->oldirish;
    if (x->olim != y->olim)         return x->olim - y->olim;
    return x->indeks - y->indeks;
}

OYIN_API int reyting_tartibla(const int *oldirishlar, const int *olimlar, int soni, int *tartib)
{
    if (!oldirishlar || !olimlar || !tartib || soni <= 0) return -1;

    ReytingQator *qatorlar = (ReytingQator *)malloc(sizeof(ReytingQator) * soni);
    if (!qatorlar) return -1;

    for (int i = 0; i < soni; i++) {
        qatorlar[i].indeks = i;
        qatorlar[i].oldirish = oldirishlar[i];
        qatorlar[i].olim = olimlar[i];
    }
    qsort(qatorlar, (size_t)soni, sizeof(ReytingQator), reyting_solishtir);
    for (int i = 0; i < soni; i++) tartib[i] = qatorlar[i].indeks;

    free(qatorlar);
    return 0;
}
