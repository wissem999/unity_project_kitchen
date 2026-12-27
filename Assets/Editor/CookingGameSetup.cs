using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class CookingGameSetup
{
    const string ScenePath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Scenes/Scene_demo_Room_Kitchen.unity";
    const string PrefabPath = "Assets/Prefabs/Poulet.prefab";

    [MenuItem("Tools/Setup Cooking Game (Auto)")]
    public static void Setup() { Run(); }

    [InitializeOnLoadMethod]
    static void AutoRun()
    {
        if (Application.isPlaying || EditorApplication.isCompiling) return;
        if (EditorPrefs.GetBool("CookingGameSetupDone", false)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorPrefs.GetBool("CookingGameSetupDone", false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorPrefs.SetBool("CookingGameSetupDone", true);
            Run();
        };
    }

    static GameObject FindDeep(string name)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.name == name && go.scene.IsValid() && go.scene.isLoaded) return go;
        return null;
    }

    static Material Mat(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + name + ".mat");
    }

    static GameObject CreateChickenPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/poulet.glb");
        if (model == null) { Debug.LogError("poulet.glb not found"); return null; }

        GameObject root = Object.Instantiate(model);
        root.name = "Poulet";
        root.tag = "Chicken";

        Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (Renderer r in rends) b.Encapsulate(r.bounds);
            float h = Mathf.Max(0.001f, b.size.y);
            float scale = 0.5f / h;
            root.transform.localScale = root.transform.localScale * scale;
            b = rends[0].bounds;
            foreach (Renderer r in rends) b.Encapsulate(r.bounds);

            BoxCollider box = root.GetComponent<BoxCollider>();
            if (box == null) box = root.AddComponent<BoxCollider>();
            box.center = root.transform.InverseTransformPoint(b.center);
            box.size = b.size / Mathf.Max(0.001f, root.transform.lossyScale.x);
        }
        else
        {
            root.AddComponent<BoxCollider>();
        }

        Rigidbody rb = root.GetComponent<Rigidbody>();
        if (rb == null) rb = root.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.useGravity = true;

        ChickenState cs = root.GetComponent<ChickenState>();
        if (cs == null) cs = root.AddComponent<ChickenState>();
        cs.matRaw = Mat("0000_basecolor");
        cs.matFloured = Mat("0000_basecolor 1");
        cs.matBreaded = Mat("hy3d-model-textured_baseColor_0_2048x2048");
        cs.matFried = Mat("0000_basecolor 2");
        cs.matRuined = Mat("Chicken_Ruined");

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject MakeStation(string name, CookingStation.StationType type, Vector3 pos, Color color, PrimitiveType shape, Vector3 scale)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;

        Renderer r = go.GetComponent<Renderer>();
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;
        r.sharedMaterial = m;

        go.AddComponent<CookingStation>().stationType = type;

        GameObject label = new GameObject("Label");
        label.transform.SetParent(go.transform, false);
        label.transform.localPosition = new Vector3(0, 1.2f, 0);
        label.transform.localRotation = Quaternion.identity;
        label.transform.localScale = Vector3.one;
        TextMeshPro tmp = label.AddComponent<TextMeshPro>();
        tmp.text = name;
        tmp.fontSize = 4;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.black;
        tmp.fontStyle = FontStyles.Bold;

        return go;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = name;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.black;
        t.fontStyle = FontStyles.Bold;
        return t;
    }

    static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode before running cooking setup.");
            return;
        }

        // Backup scene
        if (System.IO.File.Exists(ScenePath))
            System.IO.File.Copy(ScenePath, ScenePath + ".backup.txt", true);

        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject prefab = CreateChickenPrefab();
        if (prefab == null) return;

        // Clear previous setup if re-run
        foreach (string n in new[] { "GameManager", "CookingStations", "CookingHUD" })
        {
            GameObject old = FindDeep(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        GameObject player = FindDeep("Player");
        if (player == null)
        {
            Debug.LogError("Player not found in scene");
            return;
        }

        Vector3 fwd = player.transform.forward;
        Vector3 right = player.transform.right;
        Vector3 basePos = player.transform.position + fwd * 2.2f - right * 1.8f;
        basePos.y = player.transform.position.y - 1.0f;

        GameObject stationsRoot = new GameObject("CookingStations");
        GameObject flour = MakeStation("FLOUR BOWL", CookingStation.StationType.FlourBowl, basePos, new Color(0.95f, 0.92f, 0.85f), PrimitiveType.Cylinder, new Vector3(0.7f, 0.18f, 0.7f));
        GameObject bread = MakeStation("BREADCRUMBS BOWL", CookingStation.StationType.BreadcrumbsBowl, basePos + right * 1.2f, new Color(0.85f, 0.65f, 0.35f), PrimitiveType.Cylinder, new Vector3(0.7f, 0.18f, 0.7f));
        GameObject fryer = MakeStation("DEEP FRYER", CookingStation.StationType.DeepFryer, basePos + right * 2.4f, new Color(0.55f, 0.55f, 0.58f), PrimitiveType.Cube, new Vector3(0.8f, 0.5f, 0.8f));
        GameObject bucket = MakeStation("KFC BUCKET", CookingStation.StationType.KFCBucket, basePos + right * 3.6f, new Color(0.85f, 0.1f, 0.1f), PrimitiveType.Cylinder, new Vector3(0.65f, 0.4f, 0.65f));
        GameObject trash = MakeStation("TRASH", CookingStation.StationType.Trash, basePos + right * 4.8f, new Color(0.2f, 0.2f, 0.22f), PrimitiveType.Cylinder, new Vector3(0.6f, 0.5f, 0.6f));
        foreach (GameObject s in new[] { flour, bread, fryer, bucket, trash })
            s.transform.SetParent(stationsRoot.transform, true);

        GameObject spawn = new GameObject("ChickenSpawnPoint");
        spawn.transform.position = player.transform.position + fwd * 1.2f + Vector3.up * 0.3f;

        GameObject gm = new GameObject("GameManager");
        GameManager manager = gm.AddComponent<GameManager>();
        manager.chickenPrefab = prefab;
        manager.spawnPoint = spawn.transform;
        manager.piecesNeededToWin = 4;

        // UI
        Canvas canvas = FindDeep("Canvas") != null ? FindDeep("Canvas").GetComponent<Canvas>() : null;
        if (canvas == null)
        {
            GameObject cgo = new GameObject("CookingHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(null, false);
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }
        Transform ctf = canvas.transform;

        GameObject hud = FindDeep("CookingHUD");
        if (hud == null) hud = new GameObject("CookingHUD", typeof(RectTransform));

        GameUI ui = hud.GetComponent<GameUI>();
        if (ui == null) ui = hud.AddComponent<GameUI>();

        TextMeshProUGUI step = Txt(ctf, "StepHintText", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(720, 60), 26, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI count = Txt(ctf, "PieceCountText", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(360, 60), 28, TextAlignmentOptions.TopRight);
        TextMeshProUGUI feedback = Txt(ctf, "FeedbackText", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(1400, 100), 34, TextAlignmentOptions.Center);

        GameObject winPanel = new GameObject("WinPanel", typeof(RectTransform), typeof(Image));
        winPanel.transform.SetParent(ctf, false);
        RectTransform wrt = winPanel.GetComponent<RectTransform>();
        wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one;
        wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
        winPanel.GetComponent<Image>().color = new Color(0, 0, 0, 0.75f);

        TextMeshProUGUI win = Txt(winPanel.transform, "WinText", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 200), 52, TextAlignmentOptions.Center);
        win.color = Color.white;
        TextMeshProUGUI wasted = Txt(winPanel.transform, "WastedText", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(1400, 80), 30, TextAlignmentOptions.Center);
        wasted.color = Color.white;
        winPanel.SetActive(false);

        ui.stepHintText = step;
        ui.pieceCountText = count;
        ui.feedbackText = feedback;
        ui.winScreenPanel = winPanel;
        ui.winText = win;
        ui.wastedText = wasted;

        // Player interaction wiring
        PlayerInteraction pi = player.GetComponent<PlayerInteraction>();
        if (pi == null) pi = player.AddComponent<PlayerInteraction>();
        GameObject prompt = FindDeep("InteractionPrompt");
        if (prompt != null) pi.promptText = prompt.GetComponent<TextMeshProUGUI>();
        pi.gameUI = ui;

        // Ensure only one GameUI (hud)
        hud.transform.SetParent(ctf, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Cooking game setup complete. Player=" + player.transform.position +
                  " Stations=" + basePos + " Prefab=" + PrefabPath);
    }
}
