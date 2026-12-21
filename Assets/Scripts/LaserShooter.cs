using UnityEngine;

// Strzal laserem: jedno nacisniecie = jeden pocisk (LaserBolt), wylatuje z "muzzle" w strone jego osi Z (forward).
// Test na kompie: klawisz Space. Na telefonie wystarczy wywolac Fire() (np. z przycisku UI).
public class LaserShooter : MonoBehaviour
{
    [SerializeField] private KeyCode key = KeyCode.Space;
    [SerializeField] private Transform muzzle;               // skad i w ktora strone (forward); puste = ten obiekt

    [Header("Pocisk")]
    [SerializeField] private float speed = 30f;              // [j/s]
    [SerializeField] private bool inheritVelocity = true;    // kosmos: pocisk dostaje tez predkosc strzelajacego
    [SerializeField] private float length = 1.5f;
    [SerializeField] private float width = 0.25f;
    [SerializeField] private float lifetime = 2f;            // [s]
    [SerializeField] private Color color = new Color(1f, 0.15f, 0.1f, 1f);

    private Material material;
    private Rigidbody shooterBody;

    private void Awake()
    {
        shooterBody = GetComponentInParent<Rigidbody>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(key))
        {
            Fire();
        }
    }

    public void Fire()
    {
        if (material == null)
        {
            Shader shader = Shader.Find("Mobilka/LaserBolt");
            if (shader == null)
            {
                Debug.LogError("LaserShooter: brak shadera Mobilka/LaserBolt (Assets/Resources/Shaders).");
                return;
            }
            material = new Material(shader);
        }
        material.SetColor("_Color", color);

        Transform from = muzzle != null ? muzzle : transform;
        Vector3 dir = from.forward;

        GameObject bolt = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bolt.name = "LaserBolt";
        Destroy(bolt.GetComponent<Collider>());

        MeshRenderer mr = bolt.GetComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // lokalne Y pocisku = kierunek lotu (shader rozciaga go wzdluz Y)
        bolt.transform.SetPositionAndRotation(
            from.position + dir * (length * 0.5f),
            Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f));
        bolt.transform.localScale = new Vector3(width, length, width);

        Vector3 velocity = dir * speed;
        if (inheritVelocity && shooterBody != null) velocity += shooterBody.linearVelocity;
        bolt.AddComponent<LaserBolt>().Init(velocity, lifetime);
    }
}
