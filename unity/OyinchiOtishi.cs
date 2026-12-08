using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(OyinchiJamoasi), typeof(OyinchiJoni))]
public class OyinchiOtishi : NetworkBehaviour
{
    [SerializeField] OqHarakati oqPrefab;
    [SerializeField] Transform otishNuqtasi;
    [SerializeField] float otishOraligi = 0.12f;
    [SerializeField] int zarar = 20;
    [SerializeField] int magazin = 30;
    [SerializeField] float qaytaOqlashVaqti = 1.5f;
    [SerializeField] float nurUzunligi = 30f;                       // nishon nuri (lazer)
    [SerializeField] Color nurRangi = new(1f, 0.2f, 0.2f, 0.35f);

    OyinchiJamoasi jamoa;
    OyinchiJoni jon;
    LineRenderer nur;
    float keyingiOtish, oqlashTugashi, tegishPayti = -1f;
    int oqlar;
    bool oqlanmoqda, oxirgiTegishOldirdi;
    static GUIStyle uslub;

    void Awake()
    {
        jamoa = GetComponent<OyinchiJamoasi>();
        jon = GetComponent<OyinchiJoni>();
        oqlar = magazin;
        if (!otishNuqtasi)
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "OtishNuqtasi") { otishNuqtasi = t; break; }
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        NurYarat();
        if (!MobilBoshqaruv.Faol) Cursor.visible = false;          // sichqoncha o'rnida pritsel chiziladi
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner) Cursor.visible = true;
    }

    void NurYarat()
    {
        nur = new GameObject("NishonNuri").AddComponent<LineRenderer>();
        nur.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        nur.positionCount = 2;
        nur.startWidth = nur.endWidth = 0.04f;
        nur.startColor = nurRangi;
        nur.endColor = new Color(nurRangi.r, nurRangi.g, nurRangi.b, 0f);
        nur.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        if (!IsOwner) return;
        if (!otishNuqtasi) { Debug.LogError("[Otish] OtishNuqtasi topilmadi!"); enabled = false; return; }

        Vector3 yonalish = NishonYonalishi();
        NurniYangila(yonalish);

        if (!jon.Tirik.Value) { oqlar = magazin; oqlanmoqda = false; return; }   // o'lganda magazin to'ladi

        if (oqlanmoqda)
        {
            if (Time.time < oqlashTugashi) return;
            oqlanmoqda = false;
            oqlar = magazin;
        }

        var k = Keyboard.current;
        if (oqlar < magazin && k != null && k.rKey.wasPressedThisFrame) { QaytaOqla(); return; }

        bool bosildi = MobilBoshqaruv.Otish || (Mouse.current != null && Mouse.current.leftButton.isPressed);
        if (!bosildi || Time.time < keyingiOtish) return;
        keyingiOtish = Time.time + otishOraligi;

        OtishRpc(otishNuqtasi.position, yonalish);
        OyinchiHarakati.Silkit(0.06f);

        if (--oqlar <= 0) QaytaOqla();
    }

    // O'q qurol uchidan to'g'ri pritselga qarab uchadi (kompyuterda). Telefonda — askar qaragan tomonga.
    Vector3 NishonYonalishi()
    {
        Vector3 oldinga = transform.forward;
        oldinga.y = 0f;
        oldinga.Normalize();

        var kamera = Camera.main;
        if (MobilBoshqaruv.Faol || Mouse.current == null || !kamera) return oldinga;

        Ray r = kamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!new Plane(Vector3.up, otishNuqtasi.position).Raycast(r, out float masofa)) return oldinga;

        Vector3 yonalish = r.GetPoint(masofa) - otishNuqtasi.position;
        yonalish.y = 0f;
        // Pritsel askarga juda yaqin yoki orqasida bo'lsa — oddiy oldinga
        if (yonalish.magnitude < 1.5f || Vector3.Dot(yonalish.normalized, oldinga) < 0.3f) return oldinga;
        return yonalish.normalized;
    }

    void NurniYangila(Vector3 yonalish)
    {
        if (!nur) return;
        nur.enabled = jon.Tirik.Value && !oqlanmoqda;
        if (!nur.enabled) return;

        Vector3 bosh = otishNuqtasi.position;
        Vector3 oxir = bosh + yonalish * nurUzunligi;
        if (Physics.Raycast(bosh, yonalish, out RaycastHit tegish, nurUzunligi, ~0, QueryTriggerInteraction.Ignore)
            && tegish.collider.GetComponentInParent<NetworkObject>() != NetworkObject)
            oxir = tegish.point;

        nur.SetPosition(0, bosh);
        nur.SetPosition(1, oxir);
    }

    void QaytaOqla()
    {
        oqlanmoqda = true;
        oqlashTugashi = Time.time + qaytaOqlashVaqti;
        Tovushlar.QaytaOqlash(transform.position);
    }

    [Rpc(SendTo.Server)]
    void OtishRpc(Vector3 nuqta, Vector3 yonalish)
    {
        if (!jon.Tirik.Value) return;
        OqYarat(nuqta, yonalish, zarar);
        OqKorsatishRpc(nuqta, yonalish);
    }

    [Rpc(SendTo.NotServer)]
    void OqKorsatishRpc(Vector3 nuqta, Vector3 yonalish) => OqYarat(nuqta, yonalish, 0);

    void OqYarat(Vector3 nuqta, Vector3 yonalish, int oqZarari)
    {
        var oq = Instantiate(oqPrefab, nuqta, Quaternion.LookRotation(yonalish));
        oq.Sozla(NetworkObjectId, jamoa.Jamoa.Value, oqZarari);
        Tovushlar.Otish(nuqta);
    }

    // Server: o'qingiz raqibga tegdi — pritsel qizaradi
    [Rpc(SendTo.Owner)]
    public void TegdiRpc(bool oldirdi)
    {
        tegishPayti = Time.time;
        oxirgiTegishOldirdi = oldirdi;
    }

    void OnGUI()
    {
        if (!IsOwner || !IsSpawned) return;
        float k = Screen.height / 1080f;

        if (jon.Tirik.Value)
        {
            uslub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Bold };
            uslub.fontSize = (int)(32 * k);
            string matn = oqlanmoqda ? "Qayta o'qlanmoqda..." : $"{oqlar} / {magazin}";
            GUI.Label(new Rect(0, 0, Screen.width - 30, Screen.height - 20), matn, uslub);
        }

        if (!MobilBoshqaruv.Faol && Mouse.current != null) PritselChiz(k);
    }

    void PritselChiz(float k)
    {
        Vector2 m = Mouse.current.position.ReadValue();
        float x = m.x, y = Screen.height - m.y;

        float tegishdan = Time.time - tegishPayti;
        bool tegdi = tegishdan < (oxirgiTegishOldirdi ? 0.4f : 0.15f);
        float bosh = (tegdi ? 9f : 6f) * k, uzun = 10f * k, q = 2f * k;

        GUI.color = tegdi ? (oxirgiTegishOldirdi ? new Color(1f, 0.2f, 0.2f) : new Color(1f, 0.6f, 0.2f))
                          : (oqlanmoqda ? new Color(1f, 1f, 1f, 0.35f) : Color.white);
        GUI.DrawTexture(new Rect(x - q / 2, y - bosh - uzun, q, uzun), Texture2D.whiteTexture);   // tepa
        GUI.DrawTexture(new Rect(x - q / 2, y + bosh, q, uzun), Texture2D.whiteTexture);          // past
        GUI.DrawTexture(new Rect(x - bosh - uzun, y - q / 2, uzun, q), Texture2D.whiteTexture);   // chap
        GUI.DrawTexture(new Rect(x + bosh, y - q / 2, uzun, q), Texture2D.whiteTexture);          // o'ng
        GUI.DrawTexture(new Rect(x - q / 2, y - q / 2, q, q), Texture2D.whiteTexture);            // nuqta
        GUI.color = Color.white;
    }
}
