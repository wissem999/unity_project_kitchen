using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.OpenXR.Features;

public static class VRSetupPro
{
    const string RigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string LeftHandPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/Hands Interaction Demo/Prefabs/LeftHandQuestVisual.prefab";
    const string RightHandPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/Hands Interaction Demo/Prefabs/RightHandQuestVisual.prefab";
    const string ScenePath = "Assets/Game/Scenes/vr game.unity";
    const string MenuScenePath = "Assets/Game/Scenes/XR Menu.unity";

    [MenuItem("Tools/VR Setup Pro/Apply VR Setup")]
    public static void Apply()
    {
        if (!EditorUtility.DisplayDialog("VR Setup", "Replace the desktop Player with a VR rig, add grab, sockets and teleport, then save the scene?", "Apply", "Cancel"))
            return;
        ApplyInternal(true);
    }

    [InitializeOnLoadMethod]
    static void AutoRunOnce()
    {
        if (SessionState.GetBool("VRSetupPro.AutoRun", false)) return;
        SessionState.SetBool("VRSetupPro.AutoRun", true);
    }

    static void ApplyInternal(bool interactive)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Object.FindAnyObjectByType<GameManagerPro>() == null)
        {
            if (interactive) EditorUtility.DisplayDialog("VR Setup", "Open the 'vr game' scene first.", "OK");
            return;
        }

        EnableOpenXRFeatures();
        RemoveOldPlayer();
        GameObject rig = CreateRig();
        SetupTeleportArea(rig);
        AddInteractionManager();
        AttachHandVisuals(rig);
        SetupChickens();
        SetupBucket();
        SetupStations();
        SetupCustomers();
        UpdateGameManagerAndBuildSettings();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("VR setup applied and scene saved. Press Play.");

        if (interactive)
            EditorUtility.DisplayDialog("VR Setup", "VR setup applied. Scene saved.\n\nNow press Play with your headset connected.", "OK");
    }

    public static void BatchApply()
    {
        EditorSceneManager.OpenScene(ScenePath);
        ApplyInternal(false);
    }

    public static void DebugReport()
    {
        EditorSceneManager.OpenScene(ScenePath);
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        Debug.Log("RIG=" + (origin != null ? origin.name : "NONE"));
        if (origin != null) DumpTree(origin.transform, 0);

        Debug.Log("HANDS_PICKABLE=" + Object.FindObjectsByType<ChickenPro>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(c =>
        {
            return c.GetComponent<XRGrabInteractable>() != null && c.GetComponent<Rigidbody>() != null;
        }));
        Debug.Log("SOCKETS=" + Object.FindObjectsByType<CookingSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Debug.Log("BUCKET_SOCKETS=" + Object.FindObjectsByType<BucketChickenSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Debug.Log("SERVE_SOCKETS=" + Object.FindObjectsByType<CustomerServeSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Debug.Log("TELEPORT_AREAS=" + Object.FindObjectsByType<TeleportationArea>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Debug.Log("MANAGERS=" + Object.FindObjectsByType<XRInteractionManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Debug.Log("PLAYERS=" + Object.FindObjectsByType<PlayerControllerPro>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        if (origin != null)
        {
            Transform l = FindDeepChild(origin.transform, "Left Controller");
            Transform r = FindDeepChild(origin.transform, "Right Controller");
            Debug.Log("COMFORT height=" + (origin.GetComponent<KitchenVR.VRCameraHeightPro>() != null) + " leftTele=" + (l != null && l.GetComponentInChildren<KitchenVR.VRPointTeleportPro>(true) != null) + " rightTele=" + (r != null && r.GetComponentInChildren<KitchenVR.VRPointTeleportPro>(true) != null));
        }
    }

    static void DumpTree(Transform t, int depth)
    {
        if (depth > 4) return;
        Debug.Log(new string(' ', depth * 2) + t.name);
        foreach (Transform child in t) DumpTree(child, depth + 1);
    }

    public static void ReportStations()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("bowl") || n.Contains("plat") || n.Contains("assiet"))
            {
                Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
                Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position, Vector3.zero);
                Debug.Log("BOWL name=" + t.name + " pos=" + t.position + " bounds=" + b.center + " size=" + b.size + " parent=" + (t.parent != null ? t.parent.name : "-"));
            }
        }
        foreach (CookingSocketPro s in Object.FindObjectsByType<CookingSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Collider c = s.GetComponent<Collider>();
            Debug.Log("COOKSOCK parent=" + s.transform.parent.name + " pos=" + s.transform.position + " station=" + (s.station != null ? s.station.name + "/" + s.station.kind : "NULL") + " radius=" + (s.GetComponent<SphereCollider>() != null ? s.GetComponent<SphereCollider>().radius : -1f) + " ring=" + (s.transform.Find("Slot Ring") != null));
        }
        foreach (BucketChickenSocketPro s in Object.FindObjectsByType<BucketChickenSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Debug.Log("BUCKETSOCK parent=" + s.transform.parent.name + " pos=" + s.transform.position);
        }
        Debug.Log("STATIONS reported");
    }

    [MenuItem("Tools/VR Setup Pro/Fix Build Scenes")]
    public static void FixBuildScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (string path in new[]
        {
            "Assets/Game/Scenes/XR Menu.unity",
            "Assets/Game/Scenes/vr game.unity",
            "Assets/Game/Scenes/FriedChickenRestaurant.unity"
        })
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("BUILDSCENES " + string.Join(" | ", scenes.Select(s => s.path)));
    }

    [MenuItem("Tools/VR Setup Pro/Add Menu Hit Button")]
    public static void AddMenuHitButton()
    {
        EditorSceneManager.OpenScene(MenuScenePath);
        GameObject root = GameObject.Find("XR Start Menu");
        if (root == null) { Debug.LogError("MENUHIT no menu root"); return; }
        VRMenuLoaderPro loader = root.GetComponent<VRMenuLoaderPro>();
        Transform canvas = root.transform.Find("Canvas");
        if (canvas == null) { Debug.LogError("MENUHIT no canvas"); return; }

        Transform old = canvas.Find("StartHit");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject hit = new GameObject("StartHit", typeof(RectTransform), typeof(BoxCollider), typeof(XRSimpleInteractable), typeof(VRMenuButtonPro));
        hit.transform.SetParent(canvas, false);
        RectTransform rect = hit.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.28f, 0.1f);
        rect.anchorMax = new Vector2(0.72f, 0.4f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localPosition = new Vector3(0f, 0f, 0f);
        BoxCollider box = hit.GetComponent<BoxCollider>();
        box.center = Vector3.zero;
        box.size = new Vector3(340f, 140f, 8f);
        VRMenuButtonPro buttonPro = hit.GetComponent<VRMenuButtonPro>();
        buttonPro.loader = loader;

        Image bg = canvas.Find("Background")?.GetComponent<Image>();
        if (bg != null) bg.raycastTarget = false;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("MENUHIT added to menu scene");
    }

    [MenuItem("Tools/VR Setup Pro/Verify Menu Scene")]
    public static void VerifyMenuScene()
    {
        Scene menu = EditorSceneManager.OpenScene(MenuScenePath);
        foreach (GameObject go in menu.GetRootGameObjects())
        {
            string comps = string.Join(",", go.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
            Debug.Log("MENUROOT " + go.name + " [" + comps + "]");
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                if (child.name.Contains("StartButton") || child.name == "EventSystem" || child.name == "XR Origin Hands (XR Rig)")
                    Debug.Log("MENUITEM " + child.name + " parent=" + (child.parent != null ? child.parent.name : "-"));
        }
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            Debug.Log("MENUBUILD " + s.path + " enabled=" + s.enabled);
        EventSystem es = Object.FindAnyObjectByType<EventSystem>();
        Debug.Log("MENUEVENT " + (es != null ? es.name + " modules=" + string.Join(",", es.GetComponents<BaseInputModule>().Select(m => m.GetType().Name)) : "none"));
        GameObject button = GameObject.Find("StartButton");
        Button b = button != null ? button.GetComponent<Button>() : null;
        Debug.Log("MENUBUTTON listeners=" + (b != null ? b.onClick.GetPersistentEventCount() : -1));
        GameObject rigRoot = GameObject.Find("XR Origin Hands (XR Rig)");
        if (rigRoot != null)
            foreach (Transform t in rigRoot.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Visual") || t.name.Contains("Hand") || t.name.Contains("Interactor") || t.name.Contains("Ray") || t.name.Contains("Camera"))
                    Debug.Log("MENURIG " + t.name + " active=" + t.gameObject.activeSelf);
    }

    [MenuItem("Tools/VR Setup Pro/Create XR Menu Scene")]
    public static void CreateMenuScene()
    {
        EditorSceneManager.OpenScene(ScenePath);
        GameObject oldMenu = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(go => go.name == "XR Start Menu");
        if (oldMenu != null) Object.DestroyImmediate(oldMenu);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("MENU removed in-game start menu");

        Scene menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightGo = new GameObject("Directional Light");
        Light dirLight = lightGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/VR/Materials/MenuFloor.mat");
        if (floorMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            floorMat = new Material(shader != null ? shader : Shader.Find("Standard"));
            floorMat.color = new Color(0.13f, 0.15f, 0.2f, 1f);
            AssetDatabase.CreateAsset(floorMat, "Assets/Game/VR/Materials/MenuFloor.mat");
        }
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0f, -0.1f, 0f);
        floor.transform.localScale = new Vector3(14f, 0.2f, 14f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
        GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
        rig.name = "XR Origin Hands (XR Rig)";
        rig.transform.position = Vector3.zero;

        if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager));

        EnsureXRUIEventSystem();

        GameObject root = new GameObject("XR Start Menu");
        root.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 1.4f), Quaternion.Euler(0f, 180f, 0f));

        GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(root.transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(760f, 440f);
        canvasRect.localScale = Vector3.one * 0.0015f;
        canvasRect.localPosition = Vector3.zero;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            TMP_Text any = Object.FindAnyObjectByType<TMP_Text>(FindObjectsInactive.Include);
            if (any != null) font = any.font;
        }

        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.94f);

        TMP_Text title = MakeText("Title", "KITCHEN VR", canvasGo.transform, font, 84f, FontStyles.Bold, new Color(1f, 0.85f, 0.2f));
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0.6f);
        titleRect.anchorMax = new Vector2(1f, 0.95f);
        titleRect.offsetMin = new Vector2(20f, 0f);
        titleRect.offsetMax = new Vector2(-20f, 0f);

        TMP_Text hint = MakeText("Hint", "Point at START and press trigger", canvasGo.transform, font, 28f, FontStyles.Normal, new Color(0.85f, 0.88f, 0.95f));
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 0.42f);
        hintRect.anchorMax = new Vector2(1f, 0.6f);
        hintRect.offsetMin = new Vector2(20f, 0f);
        hintRect.offsetMax = new Vector2(-20f, 0f);

        GameObject buttonGo = new GameObject("StartButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(canvasGo.transform, false);
        RectTransform buttonRect = buttonGo.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.28f, 0.1f);
        buttonRect.anchorMax = new Vector2(0.72f, 0.4f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;
        Image buttonImage = buttonGo.GetComponent<Image>();
        buttonImage.color = new Color(0.15f, 0.7f, 0.3f, 1f);
        Button button = buttonGo.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.15f, 0.7f, 0.3f, 1f);
        colors.highlightedColor = new Color(0.25f, 0.9f, 0.4f, 1f);
        colors.pressedColor = new Color(0.1f, 0.5f, 0.2f, 1f);
        colors.selectedColor = new Color(0.25f, 0.9f, 0.4f, 1f);
        button.colors = colors;

        TMP_Text buttonText = MakeText("Label", "START", buttonGo.transform, font, 56f, FontStyles.Bold, Color.white);
        RectTransform labelRect = buttonText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        VRMenuLoaderPro loader = root.AddComponent<VRMenuLoaderPro>();
        loader.sceneName = "vr game";
        UnityEventTools.AddPersistentListener(button.onClick, loader.LoadGame);

        EditorSceneManager.SaveScene(menu, MenuScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(ScenePath, true)
        };
        Debug.Log("MENU scene created " + MenuScenePath);
    }

    [MenuItem("Tools/VR Setup Pro/Add XR Start Menu")]
    public static void AddStartMenu()
    {
        EditorSceneManager.OpenScene(ScenePath);

        GameManagerPro manager = Object.FindAnyObjectByType<GameManagerPro>();
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        if (manager == null) { Debug.Log("STARTMENU no manager"); return; }

        GameObject old = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(go => go.name == "XR Start Menu");
        if (old != null) Object.DestroyImmediate(old);

        Vector3 originPos = origin != null ? origin.transform.position : new Vector3(-1.5f, 0f, 4.2f);
        Vector3 menuPos = originPos + new Vector3(0f, 1.45f, -1.35f);

        GameObject root = new GameObject("XR Start Menu");
        root.transform.SetPositionAndRotation(menuPos, Quaternion.identity);

        GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasScaler));
        canvasGo.transform.SetParent(root.transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(760f, 440f);
        canvasRect.localScale = Vector3.one * 0.0015f;
        canvasRect.localPosition = Vector3.zero;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            TMP_Text any = Object.FindAnyObjectByType<TMP_Text>(FindObjectsInactive.Include);
            if (any != null) font = any.font;
        }

        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.94f);

        TMP_Text title = MakeText("Title", "KITCHEN VR", canvasGo.transform, font, 84f, FontStyles.Bold, new Color(1f, 0.85f, 0.2f));
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0.6f);
        titleRect.anchorMax = new Vector2(1f, 0.95f);
        titleRect.offsetMin = new Vector2(20f, 0f);
        titleRect.offsetMax = new Vector2(-20f, 0f);

        TMP_Text hint = MakeText("Hint", "Point at START and press the trigger", canvasGo.transform, font, 28f, FontStyles.Normal, new Color(0.85f, 0.88f, 0.95f));
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 0.42f);
        hintRect.anchorMax = new Vector2(1f, 0.6f);
        hintRect.offsetMin = new Vector2(20f, 0f);
        hintRect.offsetMax = new Vector2(-20f, 0f);

        GameObject buttonGo = new GameObject("StartButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(canvasGo.transform, false);
        RectTransform buttonRect = buttonGo.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.28f, 0.1f);
        buttonRect.anchorMax = new Vector2(0.72f, 0.4f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;
        Image buttonImage = buttonGo.GetComponent<Image>();
        buttonImage.color = new Color(0.15f, 0.7f, 0.3f, 1f);
        Button button = buttonGo.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.15f, 0.7f, 0.3f, 1f);
        colors.highlightedColor = new Color(0.25f, 0.9f, 0.4f, 1f);
        colors.pressedColor = new Color(0.1f, 0.5f, 0.2f, 1f);
        colors.selectedColor = new Color(0.25f, 0.9f, 0.4f, 1f);
        button.colors = colors;

        TMP_Text buttonText = MakeText("Label", "START", buttonGo.transform, font, 56f, FontStyles.Bold, Color.white);
        RectTransform labelRect = buttonText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        VRStartMenuPro menu = root.AddComponent<VRStartMenuPro>();
        menu.manager = manager;
        UnityEventTools.AddPersistentListener(button.onClick, menu.StartGame);

        EnsureXRUIEventSystem();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("STARTMENU added at " + menuPos + " manager=" + manager.name);
    }

    static TMP_Text MakeText(string name, string text, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text tmp = go.GetComponent<TMP_Text>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        return tmp;
    }

    static void EnsureXRUIEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = go.GetComponent<EventSystem>();
        }

        foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
        {
            if (module is XRUIInputModule) continue;
            Object.DestroyImmediate(module);
        }
        if (eventSystem.GetComponent<XRUIInputModule>() == null) eventSystem.gameObject.AddComponent<XRUIInputModule>();
    }

    [MenuItem("Tools/VR Setup Pro/Remove Slot Rings")]
    public static void RemoveSlotRings()
    {
        EditorSceneManager.OpenScene(ScenePath);
        int removed = 0;
        foreach (CookingSocketPro socket in Object.FindObjectsByType<CookingSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform ring = socket.transform.Find("Slot Ring");
            if (ring != null)
            {
                Object.DestroyImmediate(ring.gameObject);
                removed++;
            }
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("RINGS removed=" + removed);
    }

    [MenuItem("Tools/VR Setup Pro/Fix Sockets + Half Chickens")]
    public static void FixSocketsAndScale()
    {
        UpgradeBowlSockets();
        ScaleChickensHalf();
    }

    public static void ScaleChickensHalf()
    {
        const string MarkerPath = "Assets/Game/VR/ChickenHalfScale.txt";
        bool already = AssetDatabase.LoadAssetAtPath<TextAsset>(MarkerPath) != null;

        GameObject prefabRoot = null;
        string prefabPath = null;
        foreach (string guid in AssetDatabase.FindAssets("ChickenPiece t:Prefab", new[] { "Assets/Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject candidate = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (candidate != null && candidate.GetComponent<ChickenPro>() != null)
            {
                prefabRoot = candidate;
                prefabPath = path;
                break;
            }
        }

        if (!already && prefabPath != null)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            contents.transform.localScale *= 0.5f;
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            Debug.Log("CHICKEN prefab scaled half: " + prefabPath);
        }

        Vector3 targetScale = prefabRoot != null ? prefabRoot.transform.localScale : Vector3.one * 0.5f;
        foreach (ChickenPro chicken in Object.FindObjectsByType<ChickenPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject root = PrefabUtility.GetNearestPrefabInstanceRoot(chicken.gameObject);
            if (root != null && prefabRoot != null && PrefabUtility.GetCorrespondingObjectFromSource(root) == prefabRoot)
                root.transform.localScale = targetScale;
            else if (!already)
                chicken.transform.localScale *= 0.5f;
        }

        if (!already)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/VR")) AssetDatabase.CreateFolder("Assets/Game", "VR");
            AssetDatabase.CreateAsset(new TextAsset("half"), MarkerPath);
            AssetDatabase.SaveAssets();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("CHICKEN half scale done already=" + already + " prefab=" + (prefabPath ?? "none"));
    }

    [MenuItem("Tools/VR Setup Pro/Upgrade Bowl Sockets")]
    public static void UpgradeBowlSockets()
    {
        EditorSceneManager.OpenScene(ScenePath);

        Material ringMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/VR/Materials/SlotRing.mat");
        if (ringMat == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/VR/Materials"))
                AssetDatabase.CreateFolder("Assets/Game/VR", "Materials");
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            ringMat = new Material(shader != null ? shader : Shader.Find("Standard"));
            ringMat.color = new Color(1f, 0.85f, 0.15f, 1f);
            AssetDatabase.CreateAsset(ringMat, "Assets/Game/VR/Materials/SlotRing.mat");
        }

        CookingSocketPro[] socks = Object.FindObjectsByType<CookingSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log("SOCKFOUND=" + socks.Length);
        foreach (CookingSocketPro socket in socks)
        {
            if (socket.station == null) socket.station = socket.GetComponentInParent<CookingStationPro>();
            if (socket.station == null) continue;

            SphereCollider sphere = socket.GetComponent<SphereCollider>();
            if (sphere == null) sphere = socket.gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.7f;
            sphere.center = Vector3.zero;

            if (socket.GetComponent<ChickenSocketPreviewPro>() == null)
                socket.gameObject.AddComponent<ChickenSocketPreviewPro>();

            if (socket.station.kind == StationKindPro.FlourBowl ||
                socket.station.kind == StationKindPro.MixtureBowl ||
                socket.station.kind == StationKindPro.SeasonedFlourBowl)
            {
                Transform existingRing = socket.transform.Find("Slot Ring");
                if (existingRing != null) existingRing.localPosition = new Vector3(0f, -0.02f, 0f);
                else CreateRing(socket.transform, ringMat);
            }
            Debug.Log("SOCKET upgraded " + socket.station.name + " radius=" + sphere.radius);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("SOCKETS upgraded done");
    }

    static void CreateRing(Transform parent, Material mat)
    {
        GameObject ring = new GameObject("Slot Ring");
        ring.transform.SetParent(parent, false);
        ring.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        ring.transform.localRotation = Quaternion.identity;

        const int count = 16;
        const float radius = 0.3f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dot.name = "Dot";
            Object.DestroyImmediate(dot.GetComponent<Collider>());
            dot.transform.SetParent(ring.transform, false);
            dot.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            dot.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            dot.transform.localScale = new Vector3(0.05f, 0.012f, 0.02f);
            Renderer renderer = dot.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    [MenuItem("Tools/VR Setup Pro/Add Comfort (Teleport + Taller)")]
    public static void AddComfortPro()
    {
        EditorSceneManager.OpenScene(ScenePath);
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        if (origin == null) { Debug.Log("COMFORT no rig"); return; }

        Transform left = FindDeepChild(origin.transform, "Left Controller");
        Transform right = FindDeepChild(origin.transform, "Right Controller");
        AddOrGet<KitchenVR.VRPointTeleportPro>(left != null ? left.gameObject : null);
        AddOrGet<KitchenVR.VRPointTeleportPro>(right != null ? right.gameObject : null);
        AddOrGet<KitchenVR.VRCameraHeightPro>(origin.gameObject);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("COMFORT done teleport=" + (left != null && left.GetComponentInChildren<KitchenVR.VRPointTeleportPro>(true) != null) + " height=" + (origin.GetComponent<KitchenVR.VRCameraHeightPro>() != null));
    }

    static T AddOrGet<T>(GameObject go) where T : Component
    {
        if (go == null) return null;
        T existing = go.GetComponent<T>();
        return existing != null ? existing : go.AddComponent<T>();
    }

    [MenuItem("Tools/VR Setup Pro/Show Controllers (Hide Hands)")]
    public static void ShowControllers()
    {
        EditorSceneManager.OpenScene(ScenePath);
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        if (origin == null) { Debug.Log("SHOW no rig"); return; }

        Transform left = FindDeepChild(origin.transform, "Left Controller");
        Transform right = FindDeepChild(origin.transform, "Right Controller");
        ShowController(left);
        ShowController(right);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("SHOW done leftModel=" + (left != null && FindDeepChildStartsWith(left, "Left Controller Visual") != null) + " rightModel=" + (right != null && FindDeepChildStartsWith(right, "Right Controller Visual") != null));
    }

    static void ShowController(Transform controller)
    {
        if (controller == null) return;
        Transform hand = controller.Find("Hand Visual");
        if (hand != null) Object.DestroyImmediate(hand.gameObject);
        Transform model = FindDeepChildStartsWith(controller, controller.name + " Visual");
        if (model == null) return;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
        Debug.Log("SHOW model " + model.name + " enabled");
    }

    public static void RepairHands()
    {
        EditorSceneManager.OpenScene(ScenePath);
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        if (origin == null) { Debug.Log("REPAIR no rig"); return; }

        Transform left = FindDeepChild(origin.transform, "Left Controller");
        Transform right = FindDeepChild(origin.transform, "Right Controller");
        AttachHand(left, AssetDatabase.LoadMainAssetAtPath(LeftHandPath) as GameObject, "Left Controller Visual");
        AttachHand(right, AssetDatabase.LoadMainAssetAtPath(RightHandPath) as GameObject, "Right Controller Visual");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("REPAIR done leftChild=" + (left != null && left.Find("Hand Visual") != null) + " rightChild=" + (right != null && right.Find("Hand Visual") != null));
    }

    static void EnableOpenXRFeatures()
    {
        string[] ids =
        {
            "com.unity.openxr.feature.input.oculustouch",
            "com.unity.openxr.feature.input.metaquestplus"
        };
        foreach (string id in ids)
        {
            OpenXRFeature feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(BuildTargetGroup.Standalone, id);
            if (feature == null) continue;
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }
        AssetDatabase.SaveAssets();
    }

    static void RemoveOldPlayer()
    {
        foreach (PlayerControllerPro player in Object.FindObjectsByType<PlayerControllerPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(player.gameObject);
        foreach (XROrigin origin in Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(origin.gameObject);

        GameObject named = GameObject.Find("Player");
        if (named != null) Object.DestroyImmediate(named);
    }

    static GameObject CreateRig()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("XR Origin prefab missing: " + RigPrefabPath);
            return null;
        }

        GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rig.name = "XR Origin Hands (XR Rig)";
        rig.transform.SetPositionAndRotation(new Vector3(-1.5f, 0f, 4.2f), Quaternion.identity);
        Selection.activeGameObject = rig;
        return rig;
    }

    static void AddInteractionManager()
    {
        if (Object.FindAnyObjectByType<XRInteractionManager>() != null) return;
        GameObject go = new GameObject("XR Interaction Manager");
        go.AddComponent<XRInteractionManager>();
    }

    static void SetupTeleportArea(GameObject rig)
    {
        if (Object.FindAnyObjectByType<TeleportationArea>() != null) return;

        GameObject floor = GameObject.Find("Floor");
        Collider floorCollider = floor != null ? floor.GetComponent<Collider>() : null;

        if (floorCollider == null)
        {
            Collider best = null;
            float bestArea = 0f;
            foreach (Collider col in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                if (rig != null && col.transform.IsChildOf(rig.transform)) continue;
                Bounds b = col.bounds;
                if (b.center.y > 2f) continue;
                float footprint = b.size.x * b.size.z;
                if (b.size.y > 1.5f) continue;
                if (footprint > bestArea)
                {
                    bestArea = footprint;
                    best = col;
                }
            }
            floorCollider = best;
        }

        if (floorCollider == null)
        {
            Debug.LogWarning("No floor collider found. Add a Teleportation Area manually.");
            return;
        }

        TeleportationArea area = floorCollider.gameObject.GetComponent<TeleportationArea>();
        if (area == null) area = floorCollider.gameObject.AddComponent<TeleportationArea>();
        area.enabled = true;
        EditorUtility.SetDirty(area);
    }

    static void AttachHandVisuals(GameObject rig)
    {
        if (rig == null) return;

        Transform left = FindDeepChildStartsWith(rig.transform, "Left Controller");
        Transform right = FindDeepChildStartsWith(rig.transform, "Right Controller");

        AttachHand(left, AssetDatabase.LoadMainAssetAtPath(LeftHandPath) as GameObject, "Left Controller Visual");
        AttachHand(right, AssetDatabase.LoadMainAssetAtPath(RightHandPath) as GameObject, "Right Controller Visual");
    }

    static void AttachHand(Transform controller, GameObject prefab, string controllerModelName)
    {
        if (controller == null) return;
        if (controller.Find("Hand Visual") != null) return;

        if (prefab == null)
        {
            Debug.LogWarning("Hand prefab missing");
            return;
        }

        GameObject hand = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller);
        Debug.Log("Hand attached: " + prefab.name + " -> " + controller.name);
        hand.name = "Hand Visual";
        hand.transform.localPosition = Vector3.zero;
        hand.transform.localRotation = Quaternion.identity;
        hand.transform.localScale = Vector3.one;

        foreach (XRHandTrackingEvents events in hand.GetComponentsInChildren<XRHandTrackingEvents>(true)) events.enabled = false;
        foreach (XRHandSkeletonDriver driver in hand.GetComponentsInChildren<XRHandSkeletonDriver>(true)) driver.enabled = false;
        foreach (XRHandMeshController mesh in hand.GetComponentsInChildren<XRHandMeshController>(true)) mesh.enabled = false;
        foreach (Renderer renderer in hand.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;

        Transform model = FindDeepChildStartsWith(controller, controllerModelName);
        if (model != null)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        }
    }

    static void SetupChickens()
    {
        foreach (ChickenPro chicken in Object.FindObjectsByType<ChickenPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            PrepareChicken(chicken.gameObject);

        foreach (string guid in AssetDatabase.FindAssets("ChickenPiece t:Prefab", new[] { "Assets/Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (contents.GetComponent<ChickenPro>() == null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                continue;
            }
            PrepareChicken(contents);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    static void PrepareChicken(GameObject go)
    {
        if (go.GetComponent<ChickenPro>() == null) return;

        Rigidbody body = go.GetComponent<Rigidbody>();
        if (body == null) body = go.AddComponent<Rigidbody>();
        body.mass = 0.2f;
        body.linearDamping = 2f;
        body.angularDamping = 3f;
        body.useGravity = false;
        body.isKinematic = true;

        foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = true;
            col.isTrigger = false;
        }

        XRGrabInteractable grab = go.GetComponent<XRGrabInteractable>();
        if (grab == null) grab = go.AddComponent<XRGrabInteractable>();
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;

        if (go.GetComponent<ChickenGrabBridgePro>() == null)
            go.AddComponent<ChickenGrabBridgePro>();
    }

    static void SetupBucket()
    {
        BucketPro[] buckets = Object.FindObjectsByType<BucketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (BucketPro bucket in buckets)
        {
            GameObject go = bucket.gameObject;

            Rigidbody body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.mass = 1.5f;
            body.linearDamping = 2f;
            body.angularDamping = 3f;
            body.useGravity = true;
            body.isKinematic = false;

            XRGrabInteractable grab = go.GetComponent<XRGrabInteractable>();
            if (grab == null) grab = go.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = false;
            grab.useDynamicAttach = false;

            if (go.transform.Find("VR Chicken Socket") == null)
            {
                GameObject socket = new GameObject("VR Chicken Socket");
                socket.transform.SetParent(go.transform, false);
                socket.transform.localPosition = new Vector3(0f, 0.30f, 0f);
                SphereCollider sphere = socket.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 0.46f;
                BucketChickenSocketPro script = socket.AddComponent<BucketChickenSocketPro>();
                script.bucket = bucket;
            }
        }
    }

    static void SetupStations()
    {
        foreach (CookingStationPro station in Object.FindObjectsByType<CookingStationPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (station.transform.Find("VR Cooking Socket") != null) continue;

            Transform anchor = station.itemSlot != null ? station.itemSlot : station.transform;
            GameObject socket = new GameObject("VR Cooking Socket");
            socket.transform.SetParent(anchor, false);
            socket.transform.localPosition = Vector3.zero;
            SphereCollider sphere = socket.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = station.kind == StationKindPro.Fryer ? 0.4f : station.kind == StationKindPro.Trash ? 0.5f : 0.32f;
            CookingSocketPro script = socket.AddComponent<CookingSocketPro>();
            script.station = station;
        }
    }

    static void SetupCustomers()
    {
        foreach (CustomerPro customer in Object.FindObjectsByType<CustomerPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (customer.transform.Find("VR Serve Socket") != null) continue;

            GameObject socket = new GameObject("VR Serve Socket");
            socket.transform.SetParent(customer.transform, false);
            socket.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            SphereCollider sphere = socket.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.8f;
            CustomerServeSocketPro script = socket.AddComponent<CustomerServeSocketPro>();
            script.customer = customer;
        }
    }

    static void UpdateGameManagerAndBuildSettings()
    {
        GameManagerPro manager = Object.FindAnyObjectByType<GameManagerPro>();
        if (manager != null)
        {
            manager.gameSceneName = "vr game";
            EditorUtility.SetDirty(manager);
        }

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != ScenePath && !string.IsNullOrEmpty(s.path)));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeepChild(child, name);
            if (found != null) return found;
        }
        return null;
    }

    static Transform FindDeepChildStartsWith(Transform parent, string prefix)
    {
        foreach (Transform child in parent)
        {
            if (child.name.StartsWith(prefix)) return child;
            Transform found = FindDeepChildStartsWith(child, prefix);
            if (found != null) return found;
        }
        return null;
    }
}
