using System.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(OyinchiJamoasi))]
public class OyinchiJoni : NetworkBehaviour
{
    [SerializeField] int maksJon = 100;
    [SerializeField] float tirilishVaqti = 3f;     // o'lgandan keyin necha soniyada tiriladi
    [SerializeField] float himoyaVaqti = 2f;       // tirilgandan keyin necha soniya zarar o'tmaydi
    [SerializeField] Vector2 chiziqOlchami = new(50f, 6f);

    public readonly NetworkVariable<int> JoriyJon = new(100);
    public readonly NetworkVariable<bool> Tirik = new(true);
    readonly NetworkVariable<double> tirilishPayti = new();
    readonly NetworkVariable<double> himoyaTugashi = new();

    OyinchiJamoasi jamoa;
    Renderer[] rendererlar;
    Vector3 tanaMarkazi;
    float boshBalandligi = 2.1f;
    float zararPayti = -1f;
    bool korinadi = true;
    static GUIStyle markazUslubi, ismUslubi;

    double ServerVaqti => NetworkManager ? NetworkManager.ServerTime.Time : 0;
    public bool Himoyada => ServerVaqti < himoyaTugashi.Value;

    void Awake()
    {
        jamoa = GetComponent<OyinchiJamoasi>();
        rendererlar = GetComponentsInChildren<Renderer>();
        NishonniSozla();
    }

    // Tana ustidagi kapsula + jon chizig'i balandligi model o'lchamidan avtomatik olinadi
    void NishonniSozla()
    {
        Renderer[] tana = GetComponentsInChildren<SkinnedMeshRenderer>();
        if (tana.Length == 0) tana = rendererlar;
        if (tana.Length == 0) return;

        Bounds chegara = tana[0].bounds;
        foreach (var r in tana) chegara.Encapsulate(r.bounds);

        var kapsula = GetComponent<CapsuleCollider>();
        if (!kapsula) kapsula = gameObject.AddComponent<CapsuleCollider>();

        Vector3 m = transform.lossyScale;
        Vector3 markaz = transform.InverseTransformPoint(chegara.center);
        kapsula.isTrigger = false;
        kapsula.direction = 1;
        kapsula.height = chegara.size.y / m.y;
        kapsula.radius = 0.4f / m.x;
        kapsula.center = markaz;
        tanaMarkazi = new Vector3(markaz.x, 0f, markaz.z);
        boshBalandligi = chegara.max.y - transform.position.y + 0.25f;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            JoriyJon.Value = maksJon;
            Tirik.Value = true;
            himoyaTugashi.Value = ServerVaqti + himoyaVaqti;
        }
        JoriyJon.OnValueChanged += JonOzgardi;
        Tirik.OnValueChanged += TirikOzgardi;
    }

    public override void OnNetworkDespawn()
    {
        JoriyJon.OnValueChanged -= JonOzgardi;
        Tirik.OnValueChanged -= TirikOzgardi;
    }

    void JonOzgardi(int eski, int yangi)
    {
        if (yangi >= eski) return;
        Tovushlar.Tegish(transform.position);
        if (IsOwner) zararPayti = Time.time;
    }

    void TirikOzgardi(bool eski, bool yangi)
    {
        if (yangi) Tovushlar.Tirilish(transform.position);
        else Tovushlar.Olim(transform.position);
    }

    // Faqat serverda chaqiriladi (OqHarakati ichidan). otganId — o'q otgan o'yinchining NetworkObjectId'si
    public void ZararOl(int miqdor, ulong otganId)
    {
        if (!IsServer || !Tirik.Value || Himoyada) return;
        JoriyJon.Value = Mathf.Max(0, JoriyJon.Value - miqdor);

        OyinchiOtishi otgan = NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(otganId, out var no)
            ? no.GetComponent<OyinchiOtishi>() : null;
        if (otgan) otgan.TegdiRpc(JoriyJon.Value == 0);     // otganning pritseli qizarib ketadi

        if (JoriyJon.Value == 0) Olish(otgan);
    }

    void Olish(OyinchiOtishi otgan)
    {
        Tirik.Value = false;
        tirilishPayti.Value = ServerVaqti + tirilishVaqti;
        jamoa.Olimlar.Value++;

        if (otgan)
        {
            var otganJamoa = otgan.GetComponent<OyinchiJamoasi>();
            otganJamoa.Oldirishlar.Value++;
            if (JamoaBoshqaruvi.Singleton)
                JamoaBoshqaruvi.Singleton.OldirishXabariRpc(otganJamoa.KorinadiganIsm, otganJamoa.Jamoa.Value,
                                                            jamoa.KorinadiganIsm, jamoa.Jamoa.Value);
        }

        int raqib = jamoa.Jamoa.Value == OyinchiJamoasi.Kok ? OyinchiJamoasi.Qizil : OyinchiJamoasi.Kok;
        if (JamoaBoshqaruvi.Singleton) JamoaBoshqaruvi.Singleton.OchkoQoshish(raqib);

        TirilishRpc();                 // ko'rinmas holda darhol bazaga ko'chadi
        StartCoroutine(Tirilish());
    }

    IEnumerator Tirilish()
    {
        yield return new WaitForSeconds(tirilishVaqti);
        JoriyJon.Value = maksJon;
        himoyaTugashi.Value = ServerVaqti + himoyaVaqti;
        Tirik.Value = true;
    }

    // Yangi raund boshlanganda (JamoaBoshqaruvi chaqiradi)
    public void QaytaBoshlash()
    {
        if (!IsServer) return;
        StopAllCoroutines();
        JoriyJon.Value = maksJon;
        himoyaTugashi.Value = ServerVaqti + himoyaVaqti;
        Tirik.Value = true;
        TirilishRpc();
    }

    [Rpc(SendTo.Owner)]
    void TirilishRpc() => jamoa.BazagaKochir();

    void Update()
    {
        // O'lik — ko'rinmaydi, himoyada — miltillaydi
        bool kerak = Tirik.Value && (!Himoyada || Mathf.Repeat(Time.time * 8f, 1f) > 0.35f);
        if (kerak == korinadi) return;
        korinadi = kerak;
        foreach (var r in rendererlar) if (r) r.enabled = kerak;
    }

    void OnGUI()
    {
        var kamera = Camera.main;
        if (!IsSpawned || !kamera) return;
        if (IsOwner) EgaEkrani();
        if (!Tirik.Value || jamoa.Jamoa.Value < 0) return;

        Vector3 ekran = kamera.WorldToScreenPoint(transform.TransformPoint(tanaMarkazi) + Vector3.up * boshBalandligi);
        if (ekran.z < 0) return;

        float k = Screen.height / 1080f;
        float w = chiziqOlchami.x * k, h = chiziqOlchami.y * k;
        var fon = new Rect(ekran.x - w / 2f, Screen.height - ekran.y - h, w, h);
        float ulush = (float)JoriyJon.Value / maksJon;

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(fon, Texture2D.whiteTexture);
        GUI.color = Himoyada ? Color.white : OyinchiJamoasi.JamoaRangi(jamoa.Jamoa.Value);
        GUI.DrawTexture(new Rect(fon.x, fon.y, w * ulush, h), Texture2D.whiteTexture);

        // Ism — jon chizig'i ustida
        ismUslubi ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold };
        ismUslubi.fontSize = (int)(16 * k);
        GUI.Label(new Rect(ekran.x - 100 * k, fon.y - 26 * k, 200 * k, 24 * k), jamoa.KorinadiganIsm, ismUslubi);
        GUI.color = Color.white;
    }

    // Faqat o'z ekraningizda: zarar olganda qizil chaqnash va qayta tirilish sanog'i
    void EgaEkrani()
    {
        float otgan = Time.time - zararPayti;
        if (otgan < 0.2f)
        {
            GUI.color = new Color(1f, 0f, 0f, 0.25f * (1f - otgan / 0.2f));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (Tirik.Value) return;
        markazUslubi ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        markazUslubi.fontSize = (int)(48 * Screen.height / 1080f);
        double qolgan = System.Math.Max(0, tirilishPayti.Value - ServerVaqti);
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), $"Qayta tirilish: {qolgan:0.0}", markazUslubi);
    }
}
