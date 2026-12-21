using UnityEngine;

// Wybuch z samych czastek. Gdy obiekt zostanie zniszczony (DestructibleObstacle.OnDestroyed),
// w jego miejscu powstaje osobny obiekt "Explosion" z trzema ParticleSystemami:
// blysk, ogien, iskry. Usuwa sie sam po wygasnieciu. Obiekt moze wracac do puli - dziala wielokrotnie.
public class ParticleExplosion : MonoBehaviour
{
    [Header("Blysk")]
    public float flashSize = 2.5f;
    public float flashLifetime = 0.15f;
    public Color flashColor = new Color(1f, 0.95f, 0.85f);

    [Header("Ogien")]
    public int fireCount = 40;
    public float fireSpeed = 3f;
    public float fireSize = 0.6f;
    public float fireLifetime = 0.8f;
    public Color fireHot = new Color(1f, 0.9f, 0.6f);
    public Color fireMid = new Color(1f, 0.45f, 0.1f);
    public Color fireEnd = new Color(0.5f, 0.08f, 0.02f);

    [Header("Iskry")]
    public int sparkCount = 30;
    public float sparkSpeed = 8f;
    public float sparkSize = 0.08f;
    public float sparkLifetime = 0.6f;
    public Color sparkColor = new Color(1f, 0.8f, 0.4f);

    [Header("Jasnosc (Intensity shadera) dla warstw")]
    public float flashIntensity = 1.5f;
    public float fireIntensity = 1.2f;
    public float sparkIntensity = 2f;

    [Header("Skala")]
    [Tooltip("Wlaczone: wartosci powyzej mnozone przez rozmiar obiektu / referenceSize")]
    public bool scaleToObject = true;
    [Tooltip("Rozmiar obiektu (najdluzszy bok bounds), przy ktorym wartosci sa 1:1")]
    public float referenceSize = 1f;

    [Header("Material (Mobilka/RocketExhaust)")]
    public Material material;

    static Material fallbackMaterial;
    DestructibleObstacle destructible;

    void OnEnable()
    {
        destructible = GetComponent<DestructibleObstacle>();
        if (destructible != null) destructible.OnDestroyed += Explode;
    }

    void OnDisable()
    {
        if (destructible != null) destructible.OnDestroyed -= Explode;
    }

    public void Explode()
    {
        Vector3 center = transform.position;
        float s = 1f;
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            center = b.center;
            if (scaleToObject)
                s = Mathf.Max(b.size.x, b.size.y, b.size.z) / Mathf.Max(0.0001f, referenceSize);
        }

        var root = new GameObject("Explosion");
        root.transform.position = center;
        Material mat = GetMaterial();

        // Blysk: jedna duza czastka, bardzo krotko.
        var flash = AddSystem(root, "Flash", mat, flashIntensity);
        {
            var main = flash.main;
            main.startLifetime = flashLifetime;
            main.startSpeed = 0f;
            main.startSize = flashSize * s;
            Burst(flash, 1);
            Fade(flash, flashColor, flashColor, flashColor);
            Grow(flash, 0.6f, 1.2f);
        }

        // Ogien: kula czastek rozlatujaca sie i hamujaca.
        var fire = AddSystem(root, "Fire", mat, fireIntensity);
        {
            var main = fire.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(fireLifetime * 0.6f, fireLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(fireSpeed * 0.3f * s, fireSpeed * s);
            main.startSize = new ParticleSystem.MinMaxCurve(fireSize * 0.6f * s, fireSize * 1.2f * s);
            var shape = fire.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f * s;
            var lim = fire.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = fireSpeed * 0.3f * s;
            lim.dampen = 0.15f;
            Burst(fire, fireCount);
            Fade(fire, fireHot, fireMid, fireEnd);
            Grow(fire, 0.5f, 1.5f);
        }

        // Iskry: male, szybkie, rozciagniete wzdluz ruchu.
        var sparks = AddSystem(root, "Sparks", mat, sparkIntensity);
        {
            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(sparkLifetime * 0.5f, sparkLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sparkSpeed * 0.5f * s, sparkSpeed * s);
            main.startSize = sparkSize * s;
            var shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f * s;
            Burst(sparks, sparkCount);
            Fade(sparks, sparkColor, sparkColor, sparkColor);
            var r = sparks.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2f;
            r.velocityScale = 0.04f;
        }

        float maxLife = Mathf.Max(flashLifetime, fireLifetime, sparkLifetime);
        Destroy(root, maxLife + 0.5f);
    }

    ParticleSystem AddSystem(GameObject root, string name, Material mat, float intensity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = false;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = mat;
        var mpb = new MaterialPropertyBlock();
        mpb.SetFloat("_Intensity", intensity);
        mpb.SetFloat("_HaloScale", 1f);       // bez otoczki - caly quad to czastka
        mpb.SetFloat("_HaloStrength", 0f);
        r.SetPropertyBlock(mpb);

        ps.Play();
        return ps;
    }

    static void Burst(ParticleSystem ps, int count)
    {
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count)) });
    }

    static void Fade(ParticleSystem ps, Color a, Color b, Color c)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.25f), new GradientColorKey(c, 0.7f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    static void Grow(ParticleSystem ps, float from, float to)
    {
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
    }

    Material GetMaterial()
    {
        if (material != null) return material;
        if (fallbackMaterial == null)
        {
            var sh = Shader.Find("Mobilka/RocketExhaust");
            if (sh != null) fallbackMaterial = new Material(sh);
        }
        return fallbackMaterial;
    }
}
