using UnityEngine;

// O'yin tovushlari. Fayl kerak emas — tovushlar kodda yasaladi.
// O'zingizning tovushingizni qo'ymoqchi bo'lsangiz: Assets/Resources/Tovushlar/ papkasiga
// Otish, Tegish, Olim, Tirilish yoki QaytaOqlash nomli audio fayl qo'ying — o'shasi ishlatiladi.
public static class Tovushlar
{
    static AudioSource manba;
    static AudioClip otish, tegish, olim, tirilish, qaytaOqlash;

    public static void Otish(Vector3 joy) => Ijro(ref otish, "Otish", joy, 0.45f);
    public static void Tegish(Vector3 joy) => Ijro(ref tegish, "Tegish", joy, 0.6f);
    public static void Olim(Vector3 joy) => Ijro(ref olim, "Olim", joy, 0.8f);
    public static void Tirilish(Vector3 joy) => Ijro(ref tirilish, "Tirilish", joy, 0.6f);
    public static void QaytaOqlash(Vector3 joy) => Ijro(ref qaytaOqlash, "QaytaOqlash", joy, 0.6f);

    static void Ijro(ref AudioClip klip, string nom, Vector3 joy, float balandlik)
    {
        if (!manba)
        {
            var g = new GameObject("Tovushlar");
            Object.DontDestroyOnLoad(g);
            manba = g.AddComponent<AudioSource>();
            manba.spatialBlend = 0f;
        }
        if (!klip)
        {
            klip = Resources.Load<AudioClip>("Tovushlar/" + nom);
            if (!klip) klip = Yasash(nom);
        }

        // Kamera qaragan nuqtadan uzoqlashgan sari tovush pasayadi
        float hajm = balandlik;
        var kamera = Camera.main;
        if (kamera && new Plane(Vector3.up, Vector3.zero).Raycast(new Ray(kamera.transform.position, kamera.transform.forward), out float t))
        {
            Vector3 markaz = kamera.transform.position + kamera.transform.forward * t;
            hajm *= Mathf.Clamp01(1.2f - Vector3.Distance(markaz, joy) / 30f);
        }
        if (hajm > 0.01f) manba.PlayOneShot(klip, hajm);
    }

    static AudioClip Yasash(string nom)
    {
        const int chastota = 44100;
        var tasodif = new System.Random(7);
        float davom = nom switch { "Otish" => 0.15f, "Tegish" => 0.08f, "Olim" => 0.5f, "Tirilish" => 0.35f, _ => 0.25f };
        int n = (int)(chastota * davom);
        var d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)chastota;
            float shovqin = (float)(tasodif.NextDouble() * 2 - 1);
            d[i] = nom switch
            {
                "Otish" => (shovqin * 0.7f + Mathf.Sin(2 * Mathf.PI * 110 * t) * 0.5f) * Mathf.Exp(-t * 30),
                "Tegish" => Mathf.Sin(2 * Mathf.PI * 1300 * t) * Mathf.Exp(-t * 45) * 0.6f,
                "Olim" => Mathf.Sin(2 * Mathf.PI * (420 - 300 * t) * t) * Mathf.Exp(-t * 5) * 0.5f,
                "Tirilish" => Mathf.Sin(2 * Mathf.PI * (300 + 700 * t) * t) * (1 - t / davom) * 0.4f,
                _ => Mathf.Sin(2 * Mathf.PI * 900 * t) * (t < 0.04f || (t > 0.18f && t < 0.22f) ? 0.4f : 0f)
            };
        }

        var klip = AudioClip.Create(nom, n, 1, chastota, false);
        klip.SetData(d, 0);
        return klip;
    }
}
