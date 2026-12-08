using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class OyinchiHarakati : NetworkBehaviour
{
    public float tezlik = 8f;
    [SerializeField] Vector3 kameraOffset = new(0f, 20f, -11f);   // kamera o'yinchini kuzatadi

    private static float silkinish;
    private Rigidbody jism;
    private OyinchiJoni jon;
    private Camera asosiyKamera;

    private void Awake()
    {
        jism = GetComponent<Rigidbody>();
        jon = GetComponent<OyinchiJoni>();
        jism.constraints = RigidbodyConstraints.FreezeRotation;
    }

    // Otganda kamera biroz silkinadi
    public static void Silkit(float kuch) => silkinish = Mathf.Max(silkinish, kuch);

    public override void OnNetworkSpawn()
    {
        jism.isKinematic = !IsOwner;
    }

    private void Update()
    {
        if (!IsOwner || (jon && !jon.Tirik.Value)) return;

        if (asosiyKamera == null) asosiyKamera = Camera.main;
        if (asosiyKamera == null) return;

        Vector3 qarashYonalishi = Vector3.zero;

        if (MobilBoshqaruv.Faol)
        {
            // Telefonda: o'ng joystik qaragan tomonga burilish
            Vector2 n = MobilBoshqaruv.Nishon;
            if (n.sqrMagnitude > 0.04f) qarashYonalishi = new Vector3(n.x, 0f, n.y);
        }
        else if (Mouse.current != null)
        {
            Ray nur = asosiyKamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane tekislik = new Plane(Vector3.up, transform.position);
            if (tekislik.Raycast(nur, out float masofa))
            {
                qarashYonalishi = nur.GetPoint(masofa) - transform.position;
                qarashYonalishi.y = 0f;
            }
        }

        if (qarashYonalishi.sqrMagnitude > 0.01f)
            jism.MoveRotation(Quaternion.LookRotation(qarashYonalishi));
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;
        if (jon && !jon.Tirik.Value)
        {
            jism.linearVelocity = new Vector3(0f, jism.linearVelocity.y, 0f);
            return;
        }

        Vector2 kiritish = MobilBoshqaruv.Faol ? MobilBoshqaruv.Harakat : Vector2.zero;
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed) kiritish.y += 1;
            if (k.sKey.isPressed) kiritish.y -= 1;
            if (k.aKey.isPressed) kiritish.x -= 1;
            if (k.dKey.isPressed) kiritish.x += 1;
        }

        Vector3 yonalish = Vector3.ClampMagnitude(new Vector3(kiritish.x, 0f, kiritish.y), 1f);
        jism.linearVelocity = new Vector3(yonalish.x * tezlik, jism.linearVelocity.y, yonalish.z * tezlik);
    }

    private void LateUpdate()
    {
        if (!IsOwner) return;
        if (asosiyKamera == null) asosiyKamera = Camera.main;
        if (asosiyKamera == null) return;
        asosiyKamera.transform.position = transform.position + kameraOffset + Random.insideUnitSphere * silkinish;
        silkinish = Mathf.MoveTowards(silkinish, 0f, Time.deltaTime * 0.6f);
        asosiyKamera.transform.LookAt(transform.position);
    }
}
