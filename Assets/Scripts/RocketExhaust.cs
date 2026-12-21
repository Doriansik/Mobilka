using UnityEngine;

// Plomien silnika rakietowego: jeden ParticleSystem na tym samym obiekcie.
// Czastki leca wzdluz lokalnej osi +Z obiektu - obroc/przesun obiekt na dysze.
// Wszystkie parametry ponizej sa w jednostkach swiata (skala rodzica jest ignorowana).
[RequireComponent(typeof(ParticleSystem))]
public class RocketExhaust : MonoBehaviour
{
    [Header("Plomien")]
    [Tooltip("Czastek na sekunde")]
    public float rate = 120f;
    [Tooltip("Czas zycia czastki [s]")]
    public float lifetime = 0.35f;
    [Tooltip("Predkosc wylotu [j/s]")]
    public float speed = 6f;
    [Tooltip("Rozmiar czastki przy dyszy")]
    public float startSize = 0.35f;
    [Tooltip("Mnoznik rozmiaru na poczatku i na koncu zycia")]
    public Vector2 sizeOverLife = new Vector2(0.6f, 1.5f);
    [Tooltip("Losowy rozrzut rozmiaru (migotanie), 0..1")]
    [Range(0f, 1f)] public float flicker = 0.2f;
    [Tooltip("Kat rozwarcia stozka [deg]")]
    public float coneAngle = 6f;
    [Tooltip("Promien dyszy")]
    public float nozzleRadius = 0.08f;
    [Tooltip("Wylaczone: plomien trzyma sie statku. Wlaczone: czastki zostaja w swiecie (smuga)")]
    public bool worldSpace = false;

    [Header("Kolor")]
    public Color coreColor = new Color(0.45f, 0.65f, 1f);
    public Color midColor = new Color(1f, 0.55f, 0.15f);
    public Color tailColor = new Color(0.6f, 0.1f, 0.02f);

    [Header("Otoczka (blask wokol plomienia)")]
    [Tooltip("Ile razy otoczka jest wieksza od plomienia czastki")]
    public float haloScale = 3f;
    public Color haloColor = new Color(0.25f, 0.45f, 1f);
    [Tooltip("Jasnosc otoczki jednej czastki (sumuje sie z wielu czastek)")]
    public float haloStrength = 0.05f;
    [Tooltip("Spadek otoczki ku krawedzi: wiecej = ciasniej przy plomieniu")]
    public float haloFalloff = 2f;

    [Header("Material (Mobilka/RocketExhaust)")]
    public Material material;

    void Awake()
    {
        Apply();
    }

    public void Apply()
    {
        var ps = GetComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.8f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.85f, speed);
        // Quad czastki obejmuje plomien + otoczke; shader rysuje plomien w srodkowej 1/haloScale.
        float hs = Mathf.Max(1f, haloScale);
        main.startSize = new ParticleSystem.MinMaxCurve(startSize * hs * (1f - flicker), startSize * hs * (1f + flicker));
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 1000;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = nozzleRadius;
        shape.radiusThickness = 1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(coreColor, 0f),
                new GradientColorKey(midColor, 0.45f),
                new GradientColorKey(tailColor, 1f),
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.7f, 0.5f),
                new GradientAlphaKey(0f, 1f),
            });
        col.color = new ParticleSystem.MinMaxGradient(g);

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, sizeOverLife.x, 1f, sizeOverLife.y));

        var r = GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (material != null)
            r.sharedMaterial = material;

        var mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetFloat("_HaloScale", hs);
        mpb.SetColor("_HaloColor", haloColor);
        mpb.SetFloat("_HaloStrength", haloStrength);
        mpb.SetFloat("_HaloFalloff", haloFalloff);
        r.SetPropertyBlock(mpb);
    }

#if UNITY_EDITOR
    const string DefaultMaterialPath = "Assets/Materials/RocketExhaust.mat";

    void Reset()
    {
        if (material == null)
            material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(DefaultMaterialPath);
        Apply();
    }

    void OnValidate()
    {
        // Zmiany z Inspectora od razu w ParticleSystem (po OnValidate, bo w nim Unity nie pozwala na wszystko).
        UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f);
        Vector3 p = transform.position;
        Gizmos.DrawWireSphere(p, nozzleRadius);
        Gizmos.DrawLine(p, p + transform.forward * speed * lifetime);
    }
#endif
}
