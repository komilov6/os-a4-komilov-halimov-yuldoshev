using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Har raundda C kutubxonasi yordamida yangi xarita quradi.
// OyinBoshqaruvi obyektiga (NetworkObject bilan) qo'yiladi.
// Server faqat bitta son — urug'ni yuboradi, har bir o'yinchi xaritani o'zida C orqali bir xil quradi.
public class XaritaQuruvchi : NetworkBehaviour
{
    public static XaritaQuruvchi Singleton { get; private set; }

    [SerializeField] int kenglik = 19, balandlik = 13;   // kataklar soni
    [SerializeField] float katak = 2f;                   // bitta katak o'lchami (metr)
    [Range(0f, 0.35f)] [SerializeField] float zichlik = 0.15f;
    [SerializeField] float devorBalandligi = 2.5f;
    [SerializeField] float pastTosiqBalandligi = 2.0f;   // avval 1.2 edi
    [SerializeField] float qutiBalandligi = 1.8f;        // avval 1.0 edi
    [SerializeField] float devorQalinligi = 1f;
    [SerializeField] float tosiqQalinligi = 0.6f;
    [SerializeField] Material devorMat, tosiqMat, qutiMat;
    [SerializeField] bool eskiTosiqlarniOchir = true;

    public readonly NetworkVariable<int> Urug = new();

    static readonly string[] Saqlanadigan =
        { "Pol", "Devor_Shimol", "Devor_Janub", "Devor_Garb", "Devor_Sharq", "Baza_Kok", "Baza_Qizil" };

    readonly List<GameObject> tosiqlar = new();
    Transform ildiz;
    string malumot = "";
    static GUIStyle uslub;

    void Awake() => Singleton = this;

    public override void OnNetworkSpawn()
    {
        Urug.OnValueChanged += (_, yangi) => Qur(yangi);
        if (IsServer) YangiXarita();
        else if (Urug.Value != 0) Qur(Urug.Value);
    }

    // Faqat serverda: yangi urug' — hamma o'yinchida yangi xarita
    public void YangiXarita()
    {
        if (IsServer) Urug.Value = Random.Range(1, int.MaxValue);
    }

    void Qur(int urug)
    {
        var xarita = new byte[kenglik * balandlik];
        int urinish = COyinMantiq.XaritaYarat(urug, kenglik, balandlik, zichlik, xarita);
        if (urinish < 0)
        {
            malumot = "C kutubxonasi topilmadi — oddiy xarita ishlatilmoqda";
            return;
        }

        if (eskiTosiqlarniOchir) EskiTosiqlarniOchir();
        foreach (var g in tosiqlar) if (g) Destroy(g);
        tosiqlar.Clear();
        if (!ildiz) ildiz = new GameObject("C_Xarita").transform;

        for (int y = 0; y < balandlik; y++)
            for (int x = 0; x < kenglik; x++)
            {
                byte tur = xarita[y * kenglik + x];
                if (tur == 0) continue;

                var joy = new Vector3((x - (kenglik - 1) / 2f) * katak, 0f, (y - (balandlik - 1) / 2f) * katak);
                bool yotiq = Yotiqmi(xarita, x, y, tur);
                switch (tur)
                {
                    case 1: Bolak(joy, yotiq, devorBalandligi, devorQalinligi, devorMat, new Color(0.3f, 0.33f, 0.4f)); break;
                    case 2: Bolak(joy, yotiq, pastTosiqBalandligi, tosiqQalinligi, tosiqMat, new Color(0.45f, 0.38f, 0.3f)); break;
                    case 3: Blok(joy + Vector3.up * qutiBalandligi / 2f, new Vector3(1.2f, qutiBalandligi, 1.2f), qutiMat, new Color(0.6f, 0.45f, 0.25f)); break;
                }
            }

        int yol = COyinMantiq.EngQisqaYol(xarita, kenglik, balandlik, 1, balandlik / 2, kenglik - 2, balandlik / 2);
        malumot = $"Xarita C'da yaratildi | urug' {urug} | {urinish}-urinish | bazalar orasidagi yo'l: {yol} katak";
        Debug.Log("[C] " + malumot);
    }

    // Bo'lak yo'nalishi: chap yoki o'ng qo'shnisi xuddi shu turdagi to'siq bo'lsa — gorizontal (X bo'yicha)
    bool Yotiqmi(byte[] xarita, int x, int y, byte tur) =>
        (x > 0 && xarita[y * kenglik + x - 1] == tur) || (x < kenglik - 1 && xarita[y * kenglik + x + 1] == tur);

    void Bolak(Vector3 joy, bool yotiq, float h, float qalinlik, Material mat, Color rang) =>
        Blok(joy + Vector3.up * h / 2f, yotiq ? new Vector3(katak, h, qalinlik) : new Vector3(qalinlik, h, katak), mat, rang);

    void Blok(Vector3 markaz, Vector3 olcham, Material mat, Color zaxiraRang)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "C_Tosiq";
        g.transform.SetParent(ildiz, false);
        g.transform.position = markaz;
        g.transform.localScale = olcham;

        var r = g.GetComponent<MeshRenderer>();
        if (mat) r.sharedMaterial = mat;
        else
        {
            r.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            r.material.SetColor("_BaseColor", zaxiraRang);
        }
        tosiqlar.Add(g);
    }

    // MaydonQuruvchi yaratgan qo'lda joylashtirilgan to'siqlar o'chiriladi (pol, devorlar va bazalar qoladi)
    static void EskiTosiqlarniOchir()
    {
        var arena = GameObject.Find("Arena");
        if (!arena) return;
        foreach (Transform bola in arena.transform)
            if (System.Array.IndexOf(Saqlanadigan, bola.name) < 0) bola.gameObject.SetActive(false);
    }

    void OnGUI()
    {
        if (!IsSpawned || malumot.Length == 0) return;
        uslub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft };
        uslub.fontSize = (int)(18 * Screen.height / 1080f);
        GUI.Label(new Rect(15, 0, Screen.width, Screen.height - 10), malumot, uslub);
    }
}
