using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class OyinchiJamoasi : NetworkBehaviour
{
    public const int Kok = 0, Qizil = 1;

    public readonly NetworkVariable<int> Jamoa = new(-1);
    public readonly NetworkVariable<FixedString32Bytes> Ism =
        new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public readonly NetworkVariable<int> Oldirishlar = new();
    public readonly NetworkVariable<int> Olimlar = new();

    public string KorinadiganIsm => Ism.Value.Length > 0 ? Ism.Value.ToString() : $"O'yinchi {OwnerClientId}";

    [SerializeField] float bazaX = 17f;          // "Baza_Kok"/"Baza_Qizil" topilmasa ishlatiladi
    [SerializeField] float bazaZOraligi = 2f;

    Rigidbody tana;
    NetworkTransform tarmoqTransform;

    public static Color JamoaRangi(int jamoa) =>
        jamoa == Kok ? new Color(0.25f, 0.55f, 1f) : new Color(1f, 0.3f, 0.25f);

    void Awake()
    {
        tana = GetComponent<Rigidbody>();
        tarmoqTransform = GetComponent<NetworkTransform>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            Jamoa.Value = JamoaTanlash();
            Debug.Log($"[Jamoa] O'yinchi {OwnerClientId} -> {(Jamoa.Value == Kok ? "KO'K" : "QIZIL")}");
        }
        Jamoa.OnValueChanged += (_, yangi) => RangBer(yangi);
        RangBer(Jamoa.Value);
        if (IsOwner)
        {
            var ism = new FixedString32Bytes();
            ism.CopyFromTruncated(UlanishMenyusi.Ism);
            Ism.Value = ism;
            StartCoroutine(BoshlanishdaKochir());
        }
    }

    // Yangi raundda (faqat server)
    public void StatistikaniTozala()
    {
        if (!IsServer) return;
        Oldirishlar.Value = 0;
        Olimlar.Value = 0;
    }

    IEnumerator BoshlanishdaKochir()
    {
        yield return new WaitUntil(() => Jamoa.Value >= 0);
        yield return null;
        BazagaKochir();
    }

    int JamoaTanlash()
    {
        int kok = 0, qizil = 0;
        foreach (var o in FindObjectsByType<OyinchiJamoasi>(FindObjectsSortMode.None))
        {
            if (o == this) continue;
            if (o.Jamoa.Value == Kok) kok++;
            else if (o.Jamoa.Value == Qizil) qizil++;
        }
        return kok <= qizil ? Kok : Qizil;
    }

    // Askarni jamoa rangiga bo'yash — ikki jamoa bir-biridan farq qilishi uchun
    void RangBer(int jamoa)
    {
        if (jamoa < 0) return;
        var blok = new MaterialPropertyBlock();
        Color rang = Color.Lerp(Color.white, JamoaRangi(jamoa), 0.65f);
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(blok);
            blok.SetColor("_BaseColor", rang);
            r.SetPropertyBlock(blok);
        }
    }

    public Vector3 BazaPozitsiyasi()
    {
        var baza = GameObject.Find(Jamoa.Value == Kok ? "Baza_Kok" : "Baza_Qizil");
        float x = baza ? baza.transform.position.x : (Jamoa.Value == Kok ? -bazaX : bazaX);
        float z = (baza ? baza.transform.position.z : 0f) + ((int)(OwnerClientId % 3) - 1) * bazaZOraligi;
        return new Vector3(x, transform.position.y, z);
    }

    // Faqat egasida: ClientNetworkTransform'da pozitsiyani faqat ega o'zgartira oladi
    public void BazagaKochir()
    {
        if (!IsOwner) return;
        Vector3 joy = BazaPozitsiyasi();

        if (tana)
        {
            if (!tana.isKinematic)
            {
                tana.linearVelocity = Vector3.zero;
                tana.angularVelocity = Vector3.zero;
            }
            tana.position = joy;
        }
        transform.position = joy;

        if (tarmoqTransform) tarmoqTransform.Teleport(joy, transform.rotation, transform.localScale);
    }
}
