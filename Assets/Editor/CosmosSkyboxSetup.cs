using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Kosmiczne niebo z panoramy cosmos_jpeg.jpg (2:1), dwa materialy z tej samej grafiki:
//  - SWIATLO: CosmosSkyboxLight.mat = pelne 360 (HFov 360, VFov 180) jako globalny skybox sceny
//    (RenderSettings.skybox) - z niego Unity liczy ambient i odbicia (Generate Lighting).
//  - WIDOK:   CosmosSkybox.mat = pol-skybox tylko przed kamera, jako komponent Skybox na kamerze
//    (komponent Skybox na kamerze podmienia tylko to, co kamera rysuje w tle, nie oswietlenie).
// Oba maja ten sam kierunek srodka/gory obrazu, wiec widoczna polowa = ta sama czesc, ktora swieci z tej strony.
// Uwaga: okno Scene pokazuje globalny skybox (360), okno Game - ten z kamery (pol).
// Odpala sie sam po kompilacji, jesli cos nie jest ustawione, albo z menu Mobilka.
[InitializeOnLoad]
public static class CosmosSkyboxSetup
{
    private const string TexturePath = "Assets/Resources/cosmos_jpeg.jpg";
    private const string ViewMaterialPath = "Assets/Materials/CosmosSkybox.mat";       // widok (pol)
    private const string LightMaterialPath = "Assets/Materials/CosmosSkyboxLight.mat"; // swiatlo (360)
    private const string ShaderName = "Mobilka/HalfSkybox";
    private const string LightingSettingsPath = "Assets/Scenes/DorianLighting.lighting";
    // mnoznik swiatla otoczenia z HDRI (Lighting > Environment > Intensity Multiplier, zakres 0..8)
    private const float AmbientIntensity = 3f;

    // Wbudowany domyslny Lighting Data Unity (z domyslnego nieba) nie lezy w Assets/ - wtedy trzeba przeliczyc.
    private static bool HasOwnLightingData()
    {
        LightingDataAsset lda = Lightmapping.lightingDataAsset;
        return lda != null && AssetDatabase.GetAssetPath(lda).StartsWith("Assets/");
    }

    private static Camera FindCamera()
    {
        Camera cam = Camera.main;
        return cam != null ? cam : Object.FindFirstObjectByType<Camera>();
    }

    static CosmosSkyboxSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Material view = AssetDatabase.LoadAssetAtPath<Material>(ViewMaterialPath);
            Material light = AssetDatabase.LoadAssetAtPath<Material>(LightMaterialPath);
            Camera cam = FindCamera();
            Skybox camSky = cam != null ? cam.GetComponent<Skybox>() : null;

            bool setUp = view != null && light != null
                         && RenderSettings.skybox == light
                         && camSky != null && camSky.material == view;

            if (!setUp)
            {
                Apply();
            }
            else if (!HasOwnLightingData() || !Mathf.Approximately(RenderSettings.ambientIntensity, AmbientIntensity))
            {
                BakeEnvironmentLighting();
            }
        };
    }

    [MenuItem("Mobilka/Ustaw kosmiczny skybox")]
    public static void Apply()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"CosmosSkyboxSetup: brak shadera {ShaderName}");
            return;
        }

        // 1) tekstura 2D: clamp (obraz sie nie powtarza), bez mipmap (brak szwow przy atan2)
        var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"CosmosSkyboxSetup: nie ma tekstury {TexturePath}");
            return;
        }
        if (importer.textureShape != TextureImporterShape.Texture2D || importer.wrapMode != TextureWrapMode.Clamp || importer.mipmapEnabled)
        {
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        if (tex == null)
        {
            Debug.LogError("CosmosSkyboxSetup: tekstura nie zaimportowala sie jako 2D");
            return;
        }

        // 2) material WIDOKU (pol) - nie ruszamy jego ustawien, tylko shader + tekstura
        Material view = LoadOrCreate(ViewMaterialPath, shader);
        view.shader = shader;
        view.SetTexture("_MainTex", tex);
        EditorUtility.SetDirty(view);

        // 3) material SWIATLA (360) - ta sama grafika na calej sferze, ten sam kierunek co widok
        Material light = LoadOrCreate(LightMaterialPath, shader);
        light.shader = shader;
        light.SetTexture("_MainTex", tex);
        light.SetFloat("_HFov", 360f);
        light.SetFloat("_VFov", 180f);
        light.SetFloat("_EdgeFade", 0f);
        light.SetVector("_Forward", view.GetVector("_Forward"));
        light.SetVector("_Up", view.GetVector("_Up"));
        EditorUtility.SetDirty(light);
        AssetDatabase.SaveAssets();

        // 4) swiatlo: globalny skybox sceny
        RenderSettings.skybox = light;

        // 5) widok: komponent Skybox na kamerze
        Camera cam = FindCamera();
        if (cam == null)
        {
            Debug.LogError("CosmosSkyboxSetup: brak kamery w scenie - widok zostaje z globalnego skyboxa (360).");
        }
        else
        {
            Skybox camSky = cam.GetComponent<Skybox>();
            if (camSky == null) camSky = Undo.AddComponent<Skybox>(cam.gameObject);
            camSky.material = view;
            EditorUtility.SetDirty(camSky);
            if (cam.clearFlags != CameraClearFlags.Skybox) cam.clearFlags = CameraClearFlags.Skybox;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"CosmosSkyboxSetup: swiatlo = '{LightMaterialPath}' (360), widok kamery '{(cam != null ? cam.name : "-")}' = '{ViewMaterialPath}' (pol) - zapisz scene (Ctrl+S).");

        BakeEnvironmentLighting();
    }

    private static Material LoadOrCreate(string path, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Swiatlo otoczenia (ambient) i odbicia z globalnego skyboxa (360) zamiast domyslnego nieba Unity.
    // Od Unity 2023 nie ma auto-generowania: bez "Generate Lighting" scena uzywa domyslnego ambientu.
    // Trzeba odpalic ponownie po kazdej zmianie materialu CosmosSkyboxLight (Exposure, kierunek).
    [MenuItem("Mobilka/Przelicz swiatlo z HDRI")]
    public static void BakeEnvironmentLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        RenderSettings.ambientIntensity = AmbientIntensity;

        // scena nie ma wlasnego Lighting Settings - tworzymy (bez lightmap, liczy sie tylko otoczenie)
        if (Lightmapping.TryGetLightingSettings(out LightingSettings settings) == false || settings == null)
        {
            settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = "DorianLighting", bakedGI = false, realtimeGI = false };
                AssetDatabase.CreateAsset(settings, LightingSettingsPath);
            }
            Lightmapping.lightingSettings = settings;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        if (Lightmapping.isRunning) return;
        if (Lightmapping.BakeAsync())
        {
            Debug.Log("CosmosSkyboxSetup: generuje oswietlenie z HDRI 360 (ambient + odbicia) - po zakonczeniu zapisz scene (Ctrl+S).");
        }
        else
        {
            Debug.LogError("CosmosSkyboxSetup: nie udalo sie uruchomic Generate Lighting (Window > Rendering > Lighting).");
        }
    }
}
