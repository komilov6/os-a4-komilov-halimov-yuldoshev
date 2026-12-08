using UnityEngine;
using UnityEngine.InputSystem;

// Telefonda ikki virtual joystik: chap yarim ekran — yurish, o'ng yarim ekran — nishon olish va otish.
// Sahnadagi istalgan obyektga qo'yiladi (masalan, TarmoqMenejeri). Kompyuterda o'zi o'chib turadi.
public class MobilBoshqaruv : MonoBehaviour
{
    public static bool Faol { get; private set; }
    public static Vector2 Harakat { get; private set; }
    public static Vector2 Nishon { get; private set; }
    public static bool Otish { get; private set; }

    [SerializeField] float radius = 110f;              // 1080p ekrandagi joystik radiusi (piksel)
    [SerializeField] float otishChegarasi = 0.35f;     // o'ng joystik shuncha surilganda otadi
    [SerializeField] bool muharrirdaSinash;            // Device Simulator'da sinash uchun

    int chapId = -1, ongId = -1;
    Vector2 chapMarkaz, chapNuqta, ongMarkaz, ongNuqta;
    static Texture2D doira;

    void Start()
    {
        Faol = Application.isMobilePlatform || muharrirdaSinash;
        if (Faol) Screen.orientation = ScreenOrientation.LandscapeLeft;
    }

    void OnDisable() { Harakat = Nishon = Vector2.zero; Otish = false; }

    void Update()
    {
        var ekran = Touchscreen.current;
        if (!Faol || ekran == null) return;

        bool chapBor = false, ongBor = false;
        foreach (var t in ekran.touches)
        {
            if (!t.press.isPressed) continue;
            int id = t.touchId.ReadValue();
            Vector2 p = t.position.ReadValue();

            if (id == chapId) { chapNuqta = p; chapBor = true; }
            else if (id == ongId) { ongNuqta = p; ongBor = true; }
            else if (chapId < 0 && p.x < Screen.width * 0.5f) { chapId = id; chapMarkaz = chapNuqta = p; chapBor = true; }
            else if (ongId < 0 && p.x >= Screen.width * 0.5f) { ongId = id; ongMarkaz = ongNuqta = p; ongBor = true; }
        }
        if (!chapBor) chapId = -1;
        if (!ongBor) ongId = -1;

        float r = Radius();
        Harakat = chapId >= 0 ? Vector2.ClampMagnitude((chapNuqta - chapMarkaz) / r, 1f) : Vector2.zero;
        Nishon = ongId >= 0 ? Vector2.ClampMagnitude((ongNuqta - ongMarkaz) / r, 1f) : Vector2.zero;
        Otish = Nishon.magnitude > otishChegarasi;
    }

    float Radius() => radius * Screen.height / 1080f;

    void OnGUI()
    {
        if (!Faol) return;
        if (!doira) doira = DoiraYasash();

        float r = Radius();
        Vector2 chapJoy = chapId >= 0 ? chapMarkaz : new Vector2(r * 1.6f, r * 1.6f);
        Vector2 ongJoy = ongId >= 0 ? ongMarkaz : new Vector2(Screen.width - r * 1.6f, r * 1.6f);

        Chiz(chapJoy, r, new Color(1, 1, 1, 0.15f));
        Chiz(chapId >= 0 ? chapMarkaz + Harakat * r : chapJoy, r * 0.4f, new Color(1, 1, 1, 0.5f));
        Chiz(ongJoy, r, new Color(1, 0.4f, 0.3f, 0.15f));
        Chiz(ongId >= 0 ? ongMarkaz + Nishon * r : ongJoy, r * 0.4f,
             Otish ? new Color(1, 0.3f, 0.2f, 0.8f) : new Color(1, 0.6f, 0.5f, 0.5f));
        GUI.color = Color.white;
    }

    // Ekran koordinatasi (pastdan) -> OnGUI koordinatasi (tepadan)
    static void Chiz(Vector2 markaz, float r, Color rang)
    {
        GUI.color = rang;
        GUI.DrawTexture(new Rect(markaz.x - r, Screen.height - markaz.y - r, r * 2, r * 2), doira);
    }

    static Texture2D DoiraYasash()
    {
        const int o = 128;
        var tex = new Texture2D(o, o, TextureFormat.RGBA32, false);
        float yarim = o / 2f;
        for (int y = 0; y < o; y++)
            for (int x = 0; x < o; x++)
            {
                float m = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(yarim, yarim));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(yarim - m)));
            }
        tex.Apply();
        return tex;
    }
}
