using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Wysadza obiekt (razem z dziecmi) po wcisnieciu klawisza:
// mesh rozpada sie na rozgrzane trojkaty + blysk, kula ognia i fala uderzeniowa.
// Kosmos: brak grawitacji i oporu - odlamki leca ze stala predkoscia.
// Shadery leza w Assets/Resources/Shaders, wiec Shader.Find dziala tez w buildzie.
// Mesh musi miec wlaczone Read/Write w imporcie modelu.
public class SpaceExplosion : MonoBehaviour
{
    [SerializeField] private KeyCode key = KeyCode.X;

    [Header("Odlamki")]
    [SerializeField] private float debrisSpeed = 4f;          // srednia predkosc odlamkow [j/s]
    [SerializeField, Range(0f, 1f)] private float debrisSpeedJitter = 0.6f; // rozrzut predkosci
    [SerializeField] private float debrisSpin = 6f;           // max predkosc obrotu odlamka [rad/s]
    [SerializeField] private float debrisLife = 3f;           // po ilu sekundach odlamki znikaja
    [SerializeField] private float coolTime = 1.2f;           // jak szybko stygnie zar [s]

    [Header("Kula ognia")]
    [SerializeField] private float fireballLife = 1.6f;
    [SerializeField] private float fireballSizeMul = 2.5f;    // promien kuli = promien obiektu * mnoznik

    [Header("Blysk i fala uderzeniowa")]
    [SerializeField] private float shockwaveLife = 1.2f;
    [SerializeField] private float shockwaveSizeMul = 6f;     // promien pierscienia = promien obiektu * mnoznik
    [SerializeField] private float flashDecay = 8f;           // jak szybko gasnie blysk [1/s]

    private bool exploded;

    private void Start()
    {
        // DEBUG: czy komponent w ogole jest na scenie i dziala
        Debug.Log($"SpaceExplosion: gotowy na '{name}', klawisz {key}", this);
    }

    private void Update()
    {
        // DEBUG: czy klawisze w ogole dochodza do gry
        if (Input.GetKeyDown(key))
        {
            Debug.Log($"SpaceExplosion: wcisnieto {key} (exploded={exploded})", this);
        }
        else if (Input.anyKeyDown)
        {
            Debug.Log($"SpaceExplosion: wcisnieto inny klawisz: '{Input.inputString}'", this);
        }

        if (!exploded && Input.GetKeyDown(key))
        {
            Explode();
        }
    }

    public void Explode()
    {
        if (exploded) return;
        exploded = true;
        Debug.Log($"SpaceExplosion: wybuch '{name}' w {transform.position}", this);
        StartCoroutine(ExplosionRoutine());
    }

    private IEnumerator ExplosionRoutine()
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>();

        // srodek i promien wybuchu z bounding boxa calego obiektu
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (i == 0) bounds = renderers[i].bounds;
            else bounds.Encapsulate(renderers[i].bounds);
        }
        Vector3 center = bounds.center;
        float radius = Mathf.Max(bounds.extents.magnitude, 0.5f);

        Shader debrisShader = Shader.Find("Mobilka/SpaceDebris");
        Shader fireballShader = Shader.Find("Mobilka/SpaceFireball");
        Shader shockwaveShader = Shader.Find("Mobilka/SpaceShockwave");
        if (debrisShader == null || fireballShader == null || shockwaveShader == null)
        {
            Debug.LogError("SpaceExplosion: brak shaderow Mobilka/Space* (Assets/Resources/Shaders).");
            yield break;
        }

        GameObject fxRoot = new GameObject(name + "_Explosion");
        fxRoot.transform.position = center;

        // --- odlamki ---
        Mesh debrisMesh = BuildDebrisMesh(renderers, center, radius);
        Material debrisMat = new Material(debrisShader);
        Material source = renderers.Length > 0 ? renderers[0].sharedMaterial : null;
        if (source != null)
        {
            if (source.HasProperty("_MainTex") && source.mainTexture != null) debrisMat.SetTexture("_MainTex", source.mainTexture);
            if (source.HasProperty("_Color")) debrisMat.SetColor("_Color", source.color);
        }
        debrisMat.SetFloat("_CoolTime", coolTime);

        GameObject debris = new GameObject("Debris");
        debris.transform.SetParent(fxRoot.transform, false);
        debris.AddComponent<MeshFilter>().sharedMesh = debrisMesh;
        MeshRenderer debrisRenderer = debris.AddComponent<MeshRenderer>();
        debrisRenderer.sharedMaterial = debrisMat;
        debrisRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        debrisRenderer.receiveShadows = false;

        // --- kula ognia ---
        Material fireballMat = new Material(fireballShader);
        fireballMat.SetFloat("_Seed", Random.Range(0f, 100f));
        GameObject fireball = CreateEffectPrimitive(PrimitiveType.Sphere, "Fireball", fxRoot.transform, fireballMat);
        fireball.transform.rotation = Random.rotation;

        // --- blysk + fala uderzeniowa ---
        Material shockMat = new Material(shockwaveShader);
        shockMat.SetFloat("_Seed", Random.Range(0f, 100f));
        GameObject shockwave = CreateEffectPrimitive(PrimitiveType.Quad, "Shockwave", fxRoot.transform, shockMat);

        // oryginalny obiekt znika (bez wylaczania GameObjectu - ten skrypt musi dalej dzialac)
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        Camera cam = Camera.main;
        float total = Mathf.Max(debrisLife, fireballLife, shockwaveLife);
        float t = 0f;

        while (t < total)
        {
            t += Time.deltaTime;

            debrisMat.SetFloat("_ExplodeTime", t);

            float pFire = t / fireballLife;
            if (pFire < 1f)
            {
                float ease = 1f - Mathf.Pow(1f - pFire, 3f); // szybki start, wolniejsze dociaganie
                fireball.transform.localScale = Vector3.one * (2f * radius * fireballSizeMul * Mathf.Max(ease, 0.05f));
                fireballMat.SetFloat("_Progress", pFire);
            }
            else if (fireball.activeSelf)
            {
                fireball.SetActive(false);
            }

            float pShock = t / shockwaveLife;
            if (pShock < 1f)
            {
                if (cam != null) shockwave.transform.rotation = cam.transform.rotation; // zawsze przodem do kamery
                shockwave.transform.localScale = Vector3.one * (2f * radius * shockwaveSizeMul);
                shockMat.SetFloat("_Progress", pShock);
                shockMat.SetFloat("_Flash", Mathf.Exp(-t * flashDecay));
            }
            else if (shockwave.activeSelf)
            {
                shockwave.SetActive(false);
            }

            yield return null;
        }

        Destroy(debrisMesh);
        Destroy(debrisMat);
        Destroy(fireballMat);
        Destroy(shockMat);
        Destroy(fxRoot);
        Destroy(gameObject);
    }

    // Kazdy trojkat dostaje wlasne 3 wierzcholki (w world space wzgledem srodka wybuchu)
    // i swoje dane ruchu w UV1..UV3 - reszte robi vertex shader.
    private Mesh BuildDebrisMesh(MeshRenderer[] renderers, Vector3 center, float radius)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv0 = new List<Vector2>();
        var centroids = new List<Vector4>();  // xyz srodek trojkata, w losowa
        var velocities = new List<Vector4>(); // xyz predkosc, w predkosc obrotu
        var axes = new List<Vector4>();       // xyz os obrotu, w czas zycia

        foreach (MeshRenderer r in renderers)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Mesh m = mf.sharedMesh;
            if (!m.isReadable)
            {
                Debug.LogError($"SpaceExplosion: mesh '{m.name}' nie ma wlaczonego Read/Write w imporcie modelu.");
                continue;
            }

            Vector3[] mv = m.vertices;
            Vector2[] muv = m.uv;
            bool hasUv = muv != null && muv.Length == mv.Length;
            Matrix4x4 toWorld = r.localToWorldMatrix;

            for (int sub = 0; sub < m.subMeshCount; sub++)
            {
                if (m.GetTopology(sub) != MeshTopology.Triangles) continue;
                int[] tris = m.GetTriangles(sub);

                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    Vector3 a = toWorld.MultiplyPoint3x4(mv[tris[i]]) - center;
                    Vector3 b = toWorld.MultiplyPoint3x4(mv[tris[i + 1]]) - center;
                    Vector3 c = toWorld.MultiplyPoint3x4(mv[tris[i + 2]]) - center;
                    Vector3 mid = (a + b + c) / 3f;

                    Vector3 n = Vector3.Cross(b - a, c - a);
                    n = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;

                    // na zewnatrz od srodka + troche losowosci
                    Vector3 outward = mid.sqrMagnitude > 1e-6f ? mid.normalized : Random.onUnitSphere;
                    Vector3 dir = (outward + Random.insideUnitSphere * 0.5f).normalized;
                    float speed = debrisSpeed * Random.Range(1f - debrisSpeedJitter, 1f + debrisSpeedJitter);

                    var centroid = new Vector4(mid.x, mid.y, mid.z, Random.value);
                    var velocity = new Vector4(dir.x * speed, dir.y * speed, dir.z * speed, Random.Range(0.3f, 1f) * debrisSpin);
                    Vector3 axis = Random.onUnitSphere;
                    var axisLife = new Vector4(axis.x, axis.y, axis.z, debrisLife * Random.Range(0.6f, 1f));

                    vertices.Add(a); vertices.Add(b); vertices.Add(c);
                    for (int k = 0; k < 3; k++)
                    {
                        normals.Add(n);
                        uv0.Add(hasUv ? muv[tris[i + k]] : Vector2.zero);
                        centroids.Add(centroid);
                        velocities.Add(velocity);
                        axes.Add(axisLife);
                    }
                }
            }
        }

        var mesh = new Mesh { name = "ExplosionDebris" };
        if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv0);
        mesh.SetUVs(1, centroids);
        mesh.SetUVs(2, velocities);
        mesh.SetUVs(3, axes);

        var indices = new int[vertices.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        mesh.SetTriangles(indices, 0);

        // wierzcholki ruszaja sie w shaderze - bounds na caly zasieg lotu, inaczej mesh zostanie wyciety (culling)
        float reach = radius + debrisSpeed * (1f + debrisSpeedJitter) * debrisLife;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * reach));
        return mesh;
    }

    private static GameObject CreateEffectPrimitive(PrimitiveType type, string objName, Transform parent, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }
}
