using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gdy nie ma Assets/Prefab/jet.prefab: robi go z obiektu "jet" w otwartej scenie,
// dodaje mu dziecko EngineExhaust (ParticleSystem + RocketExhaust) i laczy obiekt ze sceny z prefabem.
// Gdy prefab juz jest, a w scenie siedzi zwykly (nie-prefabowy) "jet": podmienia go na instancje
// prefabu (ten sam rodzic, kolejnosc, pozycja, obrot, skala) - prefab NIE jest nadpisywany.
// Uruchamia sie samo po kompilacji, albo z menu Mobilka.
[InitializeOnLoad]
static class JetPrefabSetup
{
    const string PrefabPath = "Assets/Prefab/jet.prefab";
    const string MaterialPath = "Assets/Materials/RocketExhaust.mat";
    const string ShaderName = "Mobilka/RocketExhaust";

    static JetPrefabSetup()
    {
        EditorApplication.delayCall += AutoRun;
        // Takze po otwarciu/przeladowaniu sceny z dysku (np. po git pull), inaczej zostaje zwykly jet bez plomieni.
        EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var jet = FindJet();
        if (jet == null) return;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) Create(jet);
        else ReplaceWithPrefab(jet, prefab);
    }

    [MenuItem("Mobilka/Zrob prefab jet z silnikiem")]
    static void MenuCreate()
    {
        var jet = FindJet();
        if (jet == null)
        {
            Debug.LogWarning("JetPrefabSetup: nie ma w scenie obiektu 'jet' (bez prefabu).");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null &&
            !EditorUtility.DisplayDialog("jet.prefab juz istnieje",
                "Nadpisac " + PrefabPath + " obiektem 'jet' ze sceny? Ustawione w prefabie emitery zostana utracone.",
                "Nadpisz", "Anuluj"))
            return;
        Create(jet);
    }

    [MenuItem("Mobilka/Podmien jet w scenie na prefab")]
    static void MenuReplace()
    {
        var jet = FindJet();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (jet == null || prefab == null)
        {
            Debug.LogWarning("JetPrefabSetup: brak zwyklego obiektu 'jet' w scenie albo brak " + PrefabPath);
            return;
        }
        ReplaceWithPrefab(jet, prefab);
    }

    static void ReplaceWithPrefab(GameObject jet, GameObject prefab)
    {
        var t = jet.transform;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, jet.scene);
        Undo.RegisterCreatedObjectUndo(inst, "Podmien jet na prefab");
        inst.transform.SetParent(t.parent, false);
        inst.transform.SetSiblingIndex(t.GetSiblingIndex());
        inst.transform.localPosition = t.localPosition;
        inst.transform.localRotation = t.localRotation;
        inst.transform.localScale = t.localScale;
        inst.name = jet.name;
        Undo.DestroyObjectImmediate(jet);
        EditorSceneManager.MarkSceneDirty(inst.scene);
        Debug.Log("JetPrefabSetup: jet w scenie podmieniony na " + PrefabPath + " - zapisz scene (Ctrl+S).");
    }

    static GameObject FindJet()
    {
        return Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(mf => mf.gameObject)
            .FirstOrDefault(go => go.name == "jet" && !PrefabUtility.IsPartOfAnyPrefab(go));
    }

    static Material GetOrCreateMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat != null) return mat;
        var shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError("JetPrefabSetup: brak shadera " + ShaderName);
            return null;
        }
        mat = new Material(shader) { name = "RocketExhaust" };
        AssetDatabase.CreateAsset(mat, MaterialPath);
        return mat;
    }

    static void Create(GameObject jet)
    {
        var mat = GetOrCreateMaterial();

        var exhaust = jet.transform.Find("EngineExhaust")?.gameObject;
        if (exhaust == null)
        {
            exhaust = new GameObject("EngineExhaust");
            exhaust.transform.SetParent(jet.transform, false);
            // Os +Z emitera skierowana w +Y swiata (w gore, za spadajacym statkiem) - do ustawienia recznie.
            exhaust.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            exhaust.AddComponent<ParticleSystem>();
            var rx = exhaust.AddComponent<RocketExhaust>();
            rx.material = mat;
            rx.Apply();
        }

        PrefabUtility.SaveAsPrefabAssetAndConnect(jet, PrefabPath, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(jet.scene);
        Debug.Log("JetPrefabSetup: zapisano " + PrefabPath + " - zapisz scene (Ctrl+S).");
    }
}
