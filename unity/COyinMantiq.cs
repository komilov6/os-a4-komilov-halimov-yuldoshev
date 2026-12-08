using System;
using System.Runtime.InteropServices;
using UnityEngine;

// C tilidagi "oyin_mantiq" kutubxonasi bilan ko'prik (P/Invoke).
// Kutubxona topilmasa o'yin to'xtamaydi: xato yoziladi va zaxira qiymat qaytariladi.
public static class COyinMantiq
{
#if UNITY_IOS && !UNITY_EDITOR
    const string Kutubxona = "__Internal";
#else
    const string Kutubxona = "oyin_mantiq";
#endif

    [DllImport(Kutubxona, CallingConvention = CallingConvention.Cdecl)]
    static extern int xarita_yarat(int urug, int kenglik, int balandlik, float zichlik, [In, Out] byte[] natija);

    [DllImport(Kutubxona, CallingConvention = CallingConvention.Cdecl)]
    static extern int eng_qisqa_yol(byte[] xarita, int kenglik, int balandlik, int x1, int y1, int x2, int y2);

    [DllImport(Kutubxona, CallingConvention = CallingConvention.Cdecl)]
    static extern int zarar_hisobla(int asosiyZarar, float masofa);

    [DllImport(Kutubxona, CallingConvention = CallingConvention.Cdecl)]
    static extern int reyting_tartibla(int[] oldirishlar, int[] olimlar, int soni, [Out] int[] tartib);

    public static bool Mavjud { get; private set; } = true;

    public static int XaritaYarat(int urug, int kenglik, int balandlik, float zichlik, byte[] natija) =>
        Chaqir(() => xarita_yarat(urug, kenglik, balandlik, zichlik, natija), -1);

    public static int EngQisqaYol(byte[] xarita, int kenglik, int balandlik, int x1, int y1, int x2, int y2) =>
        Chaqir(() => eng_qisqa_yol(xarita, kenglik, balandlik, x1, y1, x2, y2), -1);

    public static int ZararHisobla(int asosiyZarar, float masofa) =>
        Chaqir(() => zarar_hisobla(asosiyZarar, masofa), asosiyZarar);

    // O'yinchilarni reyting bo'yicha tartiblaydi (C'dagi qsort). C topilmasa — C#'dagi zaxira tartiblash.
    public static void ReytingTartibla(int[] oldirishlar, int[] olimlar, int[] tartib)
    {
        if (Chaqir(() => reyting_tartibla(oldirishlar, olimlar, tartib.Length, tartib), -1) == 0) return;
        for (int i = 0; i < tartib.Length; i++) tartib[i] = i;
        Array.Sort(tartib, (a, b) => oldirishlar[a] != oldirishlar[b] ? oldirishlar[b] - oldirishlar[a] : olimlar[a] - olimlar[b]);
    }

    static T Chaqir<T>(Func<T> funksiya, T zaxira)
    {
        if (!Mavjud) return zaxira;
        try
        {
            return funksiya();
        }
        catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
        {
            Mavjud = false;
            Debug.LogError($"[C] oyin_mantiq kutubxonasi topilmadi ({Application.platform}): {e.Message}");
            return zaxira;
        }
    }
}
