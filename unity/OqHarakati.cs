using Unity.Netcode;
using UnityEngine;

public class OqHarakati : MonoBehaviour
{
    [SerializeField] float tezlik = 45f;
    [SerializeField] float umr = 2f;
    [SerializeField] float radius = 0.1f;
    [SerializeField] LayerMask tegadiganQatlam = ~0;
    [SerializeField] Color izRangi = new(1f, 0.85f, 0.2f);   // o'q va izning rangi
    [SerializeField] bool jamoaRangida;                       // belgilansa — o'q jamoa rangida bo'ladi

    ulong egaId;
    int egaJamoa;
    int zarar;                                   // 0 bo'lsa — faqat vizual o'q
    float bosibOtildi;                           // o'q uchgan masofa (zarar C'da shunga qarab hisoblanadi)
    readonly RaycastHit[] tegishlar = new RaycastHit[16];

    static Material izMateriali;

    public void Sozla(ulong ega, int jamoa, int zararMiqdori)
    {
        egaId = ega;
        egaJamoa = jamoa;
        zarar = zararMiqdori;
    }

    void Start()
    {
        Color rang = jamoaRangida && egaJamoa >= 0
            ? Color.Lerp(OyinchiJamoasi.JamoaRangi(egaJamoa), Color.white, 0.25f)
            : izRangi;
        var blok = new MaterialPropertyBlock();
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(blok);
            blok.SetColor("_BaseColor", rang);
            r.SetPropertyBlock(blok);
        }
        IzQoshish(rang);
        Destroy(gameObject, umr);
    }

    // Yorqin iz — kichik o'q tepadan ham aniq ko'rinishi uchun
    void IzQoshish(Color rang)
    {
        if (!izMateriali) izMateriali = new Material(Shader.Find("Sprites/Default"));
        var iz = gameObject.AddComponent<TrailRenderer>();
        iz.sharedMaterial = izMateriali;
        iz.time = 0.08f;
        iz.startWidth = 0.15f;
        iz.endWidth = 0f;
        iz.startColor = rang;
        iz.endColor = new Color(rang.r, rang.g, rang.b, 0f);
        iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        float masofa = tezlik * Time.deltaTime;
        int soni = Physics.SphereCastNonAlloc(transform.position, radius, transform.forward, tegishlar, masofa,
                                              tegadiganQatlam, QueryTriggerInteraction.Collide);

        int eng = -1;
        for (int i = 0; i < soni; i++)
        {
            var t = tegishlar[i];
            var no = t.collider.GetComponentInParent<NetworkObject>();
            if (no && no.NetworkObjectId == egaId) continue;                    // otganning o'zi
            if (t.collider.GetComponentInParent<OqHarakati>()) continue;        // boshqa o'qlar
            var oyinchi = t.collider.GetComponentInParent<OyinchiJoni>();
            if (oyinchi && !oyinchi.Tirik.Value) continue;                      // o'lik o'yinchidan o'tib ketadi
            bool boshidaIchida = t.distance <= 0f;
            if (boshidaIchida && !oyinchi) continue; // qurol uchi devorga kirib turgan holat
            if (eng < 0 || t.distance < tegishlar[eng].distance) eng = i;
        }

        if (eng >= 0) { Tegdi(tegishlar[eng].collider); return; }
        transform.position += transform.forward * masofa;
        bosibOtildi += masofa;
    }

    void Tegdi(Collider kollayder)
    {
        if (zarar > 0)
        {
            var jon = kollayder.GetComponentInParent<OyinchiJoni>();
            if (jon && jon.GetComponent<OyinchiJamoasi>().Jamoa.Value != egaJamoa)
                jon.ZararOl(COyinMantiq.ZararHisobla(zarar, bosibOtildi), egaId);
        }
        Destroy(gameObject);
    }
}
