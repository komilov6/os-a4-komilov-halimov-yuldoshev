using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// Sahnadagi obyektga qo'yiladi (NetworkObject komponenti bilan birga).
public class JamoaBoshqaruvi : NetworkBehaviour
{
    public static JamoaBoshqaruvi Singleton { get; private set; }

    [SerializeField] int galabaOchkosi = 15;        // shuncha ochko to'plagan jamoa yutadi
    [SerializeField] float galabaKorsatish = 5f;    // g'olib yozuvi necha soniya turadi

    public readonly NetworkVariable<int> KokOchko = new();
    public readonly NetworkVariable<int> QizilOchko = new();
    public readonly NetworkVariable<int> Golib = new(-1);

    static GUIStyle uslub, kichikUslub, golibUslubi, xabarUslubi, jadvalUslubi;

    // Kim kimni o'ldirgani haqidagi xabarlar (o'ng yuqori burchakda 5 soniya turadi)
    readonly List<(string matn, float vaqt)> xabarlar = new();

    void Awake() => Singleton = this;

    public override void OnDestroy()
    {
        if (Singleton == this) Singleton = null;
        base.OnDestroy();
    }

    // Faqat serverda ishlaydi. jamoa: 0 = Ko'k, 1 = Qizil
    public void OchkoQoshish(int jamoa)
    {
        if (!IsServer || Golib.Value >= 0) return;

        var ochko = jamoa == OyinchiJamoasi.Kok ? KokOchko : QizilOchko;
        ochko.Value++;

        if (ochko.Value >= galabaOchkosi)
        {
            Golib.Value = jamoa;
            StartCoroutine(YangiRaund());
        }
    }

    IEnumerator YangiRaund()
    {
        yield return new WaitForSeconds(galabaKorsatish);
        KokOchko.Value = 0;
        QizilOchko.Value = 0;
        Golib.Value = -1;
        if (XaritaQuruvchi.Singleton) XaritaQuruvchi.Singleton.YangiXarita();   // har raundda yangi xarita (C)
        foreach (var o in FindObjectsByType<OyinchiJamoasi>(FindObjectsSortMode.None)) o.StatistikaniTozala();
        foreach (var o in FindObjectsByType<OyinchiJoni>(FindObjectsSortMode.None)) o.QaytaBoshlash();
    }

    [Rpc(SendTo.Everyone)]
    public void OldirishXabariRpc(string otgan, int otganJamoa, string olgan, int olganJamoa)
    {
        xabarlar.Add(($"{Rangli(otgan, otganJamoa)}  »  {Rangli(olgan, olganJamoa)}", Time.time));
        if (xabarlar.Count > 5) xabarlar.RemoveAt(0);
    }

    static string Rangli(string matn, int jamoa) =>
        $"<color=#{ColorUtility.ToHtmlStringRGB(OyinchiJamoasi.JamoaRangi(jamoa))}>{matn}</color>";

    void OnGUI()
    {
        if (!IsSpawned) return;
        float k = Screen.height / 1080f;

        uslub ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
        kichikUslub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
        golibUslubi ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        uslub.fontSize = (int)(40 * k);
        kichikUslub.fontSize = (int)(20 * k);
        golibUslubi.fontSize = (int)(80 * k);

        GUI.Label(new Rect(0, 10 * k, Screen.width, 60 * k), $"KO'K {KokOchko.Value} : {QizilOchko.Value} QIZIL", uslub);
        GUI.Label(new Rect(0, 60 * k, Screen.width, 30 * k), $"{galabaOchkosi} ochkogacha", kichikUslub);

        XabarlarniChiz(k);
        if (Keyboard.current != null && Keyboard.current.tabKey.isPressed) JadvalniChiz(k);

        if (Golib.Value < 0) return;
        GUI.color = OyinchiJamoasi.JamoaRangi(Golib.Value);
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height * 0.6f),
                  Golib.Value == OyinchiJamoasi.Kok ? "KO'K JAMOA G'OLIB!" : "QIZIL JAMOA G'OLIB!", golibUslubi);
        GUI.color = Color.white;
    }

    void XabarlarniChiz(float k)
    {
        xabarUslubi ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, richText = true, fontStyle = FontStyle.Bold };
        xabarUslubi.fontSize = (int)(22 * k);
        xabarlar.RemoveAll(x => Time.time - x.vaqt > 5f);
        for (int i = 0; i < xabarlar.Count; i++)
            GUI.Label(new Rect(0, (20 + i * 30) * k, Screen.width - 20 * k, 30 * k), xabarlar[i].matn, xabarUslubi);
    }

    // Tab bosib turilganda — o'yinchilar jadvali. Tartiblash C kutubxonasida (qsort).
    void JadvalniChiz(float k)
    {
        var oyinchilar = FindObjectsByType<OyinchiJamoasi>(FindObjectsSortMode.None);
        int n = oyinchilar.Length;
        if (n == 0) return;

        var oldirishlar = new int[n];
        var olimlar = new int[n];
        var tartib = new int[n];
        for (int i = 0; i < n; i++)
        {
            oldirishlar[i] = oyinchilar[i].Oldirishlar.Value;
            olimlar[i] = oyinchilar[i].Olimlar.Value;
        }
        COyinMantiq.ReytingTartibla(oldirishlar, olimlar, tartib);

        jadvalUslubi ??= new GUIStyle(GUI.skin.label) { richText = true };
        jadvalUslubi.fontSize = (int)(24 * k);
        float w = 520 * k, qator = 36 * k, x = (Screen.width - w) / 2f, y = 140 * k;

        GUI.color = new Color(0, 0, 0, 0.75f);
        GUI.DrawTexture(new Rect(x - 20 * k, y - 15 * k, w + 40 * k, qator * (n + 1) + 30 * k), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(x, y, w * 0.6f, qator), "<b>O'yinchi</b>", jadvalUslubi);
        GUI.Label(new Rect(x + w * 0.6f, y, w * 0.2f, qator), "<b>O'ldirdi</b>", jadvalUslubi);
        GUI.Label(new Rect(x + w * 0.8f, y, w * 0.2f, qator), "<b>O'ldi</b>", jadvalUslubi);

        for (int i = 0; i < n; i++)
        {
            var o = oyinchilar[tartib[i]];
            float qy = y + qator * (i + 1);
            GUI.Label(new Rect(x, qy, w * 0.6f, qator), $"{i + 1}. {Rangli(o.KorinadiganIsm, o.Jamoa.Value)}", jadvalUslubi);
            GUI.Label(new Rect(x + w * 0.6f, qy, w * 0.2f, qator), o.Oldirishlar.Value.ToString(), jadvalUslubi);
            GUI.Label(new Rect(x + w * 0.8f, qy, w * 0.2f, qator), o.Olimlar.Value.ToString(), jadvalUslubi);
        }
    }
}
