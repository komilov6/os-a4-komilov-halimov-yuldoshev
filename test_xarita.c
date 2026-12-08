/*
 * test_xarita.c — kutubxonani Unity'siz, terminalda sinash uchun dastur.
 * Ishlatish:  ./test_xarita [urug']
 */
#include <stdio.h>
#include <stdlib.h>
#include "oyin_mantiq.h"

#define KENGLIK   19
#define BALANDLIK 13

int main(int argc, char **argv)
{
    int urug = argc > 1 ? atoi(argv[1]) : 2026;
    unsigned char xarita[KENGLIK * BALANDLIK];

    int urinish = xarita_yarat(urug, KENGLIK, BALANDLIK, 0.15f, xarita);
    int yol = eng_qisqa_yol(xarita, KENGLIK, BALANDLIK, 1, BALANDLIK / 2, KENGLIK - 2, BALANDLIK / 2);

    printf("Urug': %d   Urinishlar: %d   Bazalar orasidagi eng qisqa yo'l: %d katak\n\n", urug, urinish, yol);

    for (int y = BALANDLIK - 1; y >= 0; y--) {
        for (int x = 0; x < KENGLIK; x++) {
            char belgi = ".#=o"[xarita[y * KENGLIK + x]];
            if (y == BALANDLIK / 2 && x == 1) belgi = 'K';
            if (y == BALANDLIK / 2 && x == KENGLIK - 2) belgi = 'Q';
            printf("%c ", belgi);
        }
        printf("\n");
    }
    printf("\n. bo'sh   # devor   = past to'siq   o quti   K ko'k baza   Q qizil baza\n");

    printf("\nZarar (asosiy 20):");
    for (int m = 5; m <= 40; m += 5) printf("  %dm=%d", m, zarar_hisobla(20, (float)m));
    printf("\n");

    int oldirish[5] = { 3, 7, 7, 1, 5 }, olim[5] = { 2, 4, 1, 0, 5 }, tartib[5];
    reyting_tartibla(oldirish, olim, 5, tartib);
    printf("\nReyting (o'ldirdi/o'ldi):");
    for (int i = 0; i < 5; i++) printf("  #%d=%d/%d", tartib[i], oldirish[tartib[i]], olim[tartib[i]]);
    printf("\n");
    return 0;
}
