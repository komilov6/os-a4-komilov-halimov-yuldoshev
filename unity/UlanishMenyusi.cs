using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

// TarmoqMenejeri obyektiga (NetworkManager bilan birga) qo'yiladi.
public class UlanishMenyusi : MonoBehaviour
{
    [SerializeField] ushort port = 7777;

    public static string Ism { get; private set; } = "";

    string manzil = "192.168.1.";
    string ozimningManzilim;
    GUIStyle uslub, kichikUslub, tugmaUslubi, maydonUslubi;

    void Start()
    {
        ozimningManzilim = MahalliyIP();
        Ism = PlayerPrefs.GetString("ism", "");
        manzil = PlayerPrefs.GetString("manzil", manzil);
    }

    void OnGUI()
    {
        var tarmoq = NetworkManager.Singleton;
        if (!tarmoq) return;
        float k = Screen.height / 1080f;

        uslub ??= new GUIStyle(GUI.skin.label);
        kichikUslub ??= new GUIStyle(GUI.skin.label);
        tugmaUslubi ??= new GUIStyle(GUI.skin.button);
        maydonUslubi ??= new GUIStyle(GUI.skin.textField);
        uslub.fontSize = tugmaUslubi.fontSize = maydonUslubi.fontSize = (int)(26 * k);
        kichikUslub.fontSize = (int)(18 * k);

        if (!tarmoq.IsClient && !tarmoq.IsServer)
        {
            GUILayout.BeginArea(new Rect(30 * k, 30 * k, 460 * k, 520 * k));
            GUILayout.Label("Ismingiz:", uslub);
            Ism = GUILayout.TextField(Ism, 14, maydonUslubi, GUILayout.Height(48 * k));

            GUILayout.Space(20 * k);
            if (GUILayout.Button("O'yin yaratish (Host)", tugmaUslubi, GUILayout.Height(60 * k)))
            {
                Saqlash();
                Transport().SetConnectionData("0.0.0.0", port, "0.0.0.0");
                tarmoq.StartHost();
            }

            GUILayout.Space(20 * k);
            GUILayout.Label("Host manzili:", uslub);
            manzil = GUILayout.TextField(manzil, maydonUslubi, GUILayout.Height(48 * k));
            if (GUILayout.Button("Ulanish (Client)", tugmaUslubi, GUILayout.Height(60 * k)))
            {
                Saqlash();
                Transport().SetConnectionData(manzil.Trim(), port);
                tarmoq.StartClient();
            }
            GUILayout.EndArea();
            return;
        }

        // O'yin davomida — kichik ma'lumot va chiqish tugmasi
        GUILayout.BeginArea(new Rect(20 * k, 20 * k, 420 * k, 140 * k));
        if (tarmoq.IsHost) GUILayout.Label($"Host manzili: {ozimningManzilim}", kichikUslub);
        else if (!tarmoq.IsConnectedClient) GUILayout.Label($"{manzil} ga ulanmoqda...", kichikUslub);
        if (GUILayout.Button("Chiqish", tugmaUslubi, GUILayout.Height(44 * k), GUILayout.Width(150 * k)))
        {
            tarmoq.Shutdown();
            Cursor.visible = true;
        }
        GUILayout.Label("Tab — jadval, R — qayta o'qlash", kichikUslub);
        GUILayout.EndArea();
    }

    void Saqlash()
    {
        Ism = Ism.Trim();
        PlayerPrefs.SetString("ism", Ism);
        PlayerPrefs.SetString("manzil", manzil.Trim());
    }

    static UnityTransport Transport() => NetworkManager.Singleton.GetComponent<UnityTransport>();

    // Shu kompyuterning Wi-Fi/LAN tarmog'idagi manzili (masalan 192.168.1.25)
    static string MahalliyIP()
    {
        var ip = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));
        return ip?.ToString() ?? "topilmadi";
    }
}
