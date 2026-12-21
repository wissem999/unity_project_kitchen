using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEditor.Animations;
using TMPro;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class RestaurantSetup
{
    const string ScenePath = "Assets/Game/Scenes/FriedChickenRestaurant.unity";
    const string ChickenPrefabPath = "Assets/Game/Prefabs/ChickenPiece.prefab";
    const string RatPrefabPath = "Assets/PolyOne/Lowpoly Animal/Prefabs/SM_LowpolyAnimal_Rat.prefab";
    const string Root = "Assets/Game";
    const string SetupPrefsKey = "KFC_RestaurantSetup_v2";
    // Bumped whenever the generated scene needs to be rebuilt (e.g. after changing how
    // the character animation is wired). The tag object is written into the scene and
    // checked again, so a change here forces exactly one automatic rebuild.
    const string SceneBuildTag = "BUILD_MOUSE_RAT";

    static TMP_FontAsset font;

    [MenuItem("Tools/Build Fried Chicken Game")]
    public static void BuildMenu() { Build(); }

    const string BuildAttemptSessionKey = "KFC_CharacterBuildAttempted";

    [InitializeOnLoadMethod]
    static void AutoBuild()
    {
        if (Application.isBatchMode) return;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += TryAutoBuild;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += TryAutoBuild;
    }

    /// <summary>
    /// Rebuilds the generated scene whenever the imported characters are missing from it.
    /// Checks the scene asset itself (not an EditorPrefs flag) so a failed or interrupted
    /// build is retried on the next domain reload / exit from play mode.
    /// </summary>
    static void TryAutoBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoBuild;
            return;
        }
        if (SessionState.GetBool(BuildAttemptSessionKey, false)) return;
        if (CharactersInScene()) return;

        SessionState.SetBool(BuildAttemptSessionKey, true);
        EditorPrefs.SetBool(SetupPrefsKey, true);
        Debug.Log("Scene has no imported characters - rebuilding " + ScenePath);
        Build();

        if (!CharactersInScene())
            Debug.LogError("The character models did not make it into the scene. " +
                "Run Tools > Build Fried Chicken Game and send me the red error above the scene rebuild in the Console.");
    }

    static bool CharactersInScene()
    {
        if (!File.Exists(CharacterControllerPath) || !File.Exists(ScenePath)) return false;
        string guid = AssetDatabase.AssetPathToGUID(CharacterControllerPath);
        if (string.IsNullOrEmpty(guid)) return false;
        string scene = File.ReadAllText(ScenePath);
        // Also require the mouse, so a build that ran before it existed gets redone.
        return scene.Contains(guid) && scene.Contains(SceneBuildTag) && scene.Contains("m_Name: Mouse");
    }

    static bool trashSceneCheckActive;

    [InitializeOnLoadMethod]
    static void EnsureTrashBinOnLoad()
    {
        if (Application.isBatchMode || trashSceneCheckActive) return;
        trashSceneCheckActive = true;
        EditorApplication.update += EnsureTrashBinTick;
    }

    static void EnsureTrashBinTick()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            StopTrashBinCheck();
            return;
        }

        TrashBinPro existing = UnityEngine.Object.FindAnyObjectByType<TrashBinPro>();
        if (existing != null)
        {
            Transform sign = existing.transform.Find("Sign");
            if (sign != null && Quaternion.Angle(sign.localRotation, Quaternion.Euler(0f, 180f, 0f)) > 1f)
            {
                sign.localRotation = Quaternion.Euler(0f, 180f, 0f);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            StopTrashBinCheck();
            return;
        }

        GameObject env = GameObject.Find("RESTAURANT");
        MakeTrashBin(env != null ? env.transform : null, new Vector3(5.2f, 0f, 2.4f));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Persistent Trash Bin added to scene.");
        StopTrashBinCheck();
    }

    static void StopTrashBinCheck()
    {
        trashSceneCheckActive = false;
        EditorApplication.update -= EnsureTrashBinTick;
    }

    // ─────────────────────────────────────────────────────────────
    // ASSETS
    // ─────────────────────────────────────────────────────────────
    static void AddSceneIfExists(List<EditorBuildSettingsScene> scenes, string path)
    {
        if (File.Exists(path) || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            scenes.Add(new EditorBuildSettingsScene(path, true));
    }

    static void EnsureFolders()
    {
        foreach (string f in new[] { "Scenes", "Scripts", "Prefabs", "Materials", "Textures", "Audio", "Fonts", "Models", "Animations" })
        {
            string p = Root + "/" + f;
            if (!AssetDatabase.IsValidFolder(p))
            {
                if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "Game");
                AssetDatabase.CreateFolder(Root, f);
            }
        }
    }

    static Texture2D SaveTexture(string name, int w, int h, Func<int, int, Color> pixel)
    {
        string path = Root + "/Textures/" + name + ".png";
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] cols = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                cols[y * w + x] = pixel(x, y);
        tex.SetPixels(cols);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Mat(string name, Color color, float metallic, float smoothness, Texture2D tex = null)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Emissive(string name, Color color, float intensity)
    {
        Material m = Mat(name, color, 0f, 0.3f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        return m;
    }

    // ─────────────────────────────────────────────────────────────
    // PRIMITIVES + BUILD HELPERS
    // ─────────────────────────────────────────────────────────────
    static GameObject Prim(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool collider = true, bool walkable = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        if (!collider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
        }
        // NavMesh: floor is walkable, everything else is an obstacle.
        NavMeshModifier mod = go.AddComponent<NavMeshModifier>();
        mod.overrideArea = true;
        mod.area = walkable ? 0 : 1; // 0 = Walkable, 1 = Not Walkable
        return go;
    }

    static GameObject Group(string name, Transform parent, Vector3 worldPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        return go;
    }

    static GameObject MakeTrashBin(Transform parent, Vector3 worldPos)
    {
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null) font = TMP_Settings.defaultFontAsset;

        GameObject root = Group("Trash Bin", parent, worldPos);

        Material body = Mat("TrashGreen", new Color(0.12f, 0.24f, 0.16f), 0.3f, 0.3f);
        Material lid = Mat("TrashLid", new Color(0.05f, 0.06f, 0.05f), 0.5f, 0.5f);
        Material trim = Mat("TrashTrim", new Color(0.55f, 0.57f, 0.6f), 0.7f, 0.7f);
        Material warning = Mat("TrashSign", new Color(0.8f, 0.75f, 0.2f), 0.4f, 0.4f);

        Prim("Body", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f), body, false);
        Prim("Rim", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.88f, 0f), new Vector3(0.66f, 0.03f, 0.66f), trim, false);
        Prim("Lid", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.94f, 0f), new Vector3(0.62f, 0.05f, 0.62f), lid, false);
        Prim("Pedal", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.06f, 0.34f), new Vector3(0.3f, 0.06f, 0.16f), trim, false);

        GameObject sign = new GameObject("Sign");
        sign.transform.SetParent(root.transform, false);
        sign.transform.localPosition = new Vector3(0f, 0.62f, 0.318f);
        sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        Prim("Stripe", PrimitiveType.Cube, sign.transform, Vector3.zero, new Vector3(0.36f, 0.16f, 0.02f), warning, false);

        GameObject labelGo = Tmp3D("Label", "TRASH", sign.transform, new Vector3(0f, 0f, -0.03f), 3.2f, new Color(0.08f, 0.06f, 0.03f), Vector3.one * 0.04f);
        TextMeshPro label = labelGo.GetComponent<TextMeshPro>();
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.5f, 0f);
        box.size = new Vector3(0.78f, 1f, 0.78f);

        CookingStationPro station = root.AddComponent<CookingStationPro>();
        station.kind = StationKindPro.Trash;
        station.displayName = "Trash Bin";

        root.AddComponent<TrashBinPro>();
        return root;
    }

    static GameObject Tmp3D(string name, string text, Transform parent, Vector3 localPos, float fontSize, Color color, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(6f, 1.4f);
        if (font != null) t.font = font;
        return go;
    }

    static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, Color color, float size, float rate, float speed, float life, Texture2D tex)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.maxParticles = 300;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f;
        shape.radius = 0.25f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Material pm = new Material(sh);
        pm.SetColor("_BaseColor", color);
        if (pm.HasProperty("_Color")) pm.SetColor("_Color", color);
        if (tex != null) pm.SetTexture("_BaseMap", tex);
        renderer.material = pm;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    static GameObject MakeBowl(string name, Transform parent, Vector3 pos, Material bowlMat, Material contentMat, StationKindPro kind, string label)
    {
        GameObject root = Group(name, parent, pos);
        Prim("BowlOuter", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.09f, 0f), new Vector3(0.62f, 0.09f, 0.62f), bowlMat, false);
        Prim("BowlRim", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.66f, 0.015f, 0.66f), bowlMat, false);
        Prim("Contents", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.165f, 0f), new Vector3(0.56f, 0.02f, 0.56f), contentMat, false);
        GameObject slot = new GameObject("ItemSlot");
        slot.transform.SetParent(root.transform, false);
        slot.transform.localPosition = new Vector3(0f, 0.22f, 0f);

        CookingStationPro st = root.AddComponent<CookingStationPro>();
        st.kind = kind;
        st.displayName = label;
        st.itemSlot = slot.transform;

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.12f, 0f);
        box.size = new Vector3(0.72f, 0.32f, 0.72f);

        Tmp3D("Label", label, root.transform, new Vector3(0f, 0.55f, 0f), 3.2f, new Color(0.1f, 0.1f, 0.1f), Vector3.one * 0.16f);
        return root;
    }

    static GameObject MakeFryer(Transform parent, Vector3 pos, Material steel, Material dark, Material oilMat, Texture2D soft)
    {
        GameObject root = Group("Deep Fryer", parent, pos);
        Prim("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.15f, 0.9f, 1.15f), steel, true);
        Prim("Top", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.2f, 0.08f, 1.2f), dark, true);
        Prim("Oil", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.985f, 0f), new Vector3(1.0f, 0.02f, 1.0f), oilMat, false);
        Prim("ControlPanel", PrimitiveType.Cube, root.transform, new Vector3(0.45f, 0.55f, 0.6f), new Vector3(0.22f, 0.3f, 0.04f), dark, false);
        Prim("Knob", PrimitiveType.Cylinder, root.transform, new Vector3(0.45f, 0.62f, 0.63f), new Vector3(0.07f, 0.02f, 0.07f), steel, false);
        Tmp3D("Label", "DEEP FRYER", root.transform, new Vector3(0f, 1.25f, 0f), 3.2f, new Color(0.1f, 0.1f, 0.1f), Vector3.one * 0.16f);

        GameObject basket = new GameObject("Basket");
        basket.transform.SetParent(root.transform, false);
        basket.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        Prim("BasketMesh", PrimitiveType.Cylinder, basket.transform, Vector3.zero, new Vector3(0.42f, 0.16f, 0.42f), dark, false);
        Prim("HandlePost", PrimitiveType.Cube, basket.transform, new Vector3(0.5f, 0.22f, 0f), new Vector3(0.05f, 0.5f, 0.05f), dark, false);
        Prim("HandleTop", PrimitiveType.Cube, basket.transform, new Vector3(0.32f, 0.48f, 0f), new Vector3(0.4f, 0.05f, 0.05f), dark, false);

        GameObject down = new GameObject("BasketDownPoint");
        down.transform.SetParent(root.transform, false);
        down.transform.localPosition = new Vector3(0f, 0.46f, 0f);

        ParticleSystem bubbles = Particles("OilBubbles", root.transform, new Vector3(0f, 1.0f, 0f), new Color(1f, 0.8f, 0.35f, 0.6f), 0.06f, 45f, 0.25f, 0.6f, soft);
        ParticleSystem steam = Particles("Steam", root.transform, new Vector3(0f, 1.03f, 0f), new Color(1f, 1f, 1f, 0.18f), 0.1f, 7f, 0.22f, 0.8f, soft);

        GameObject slot = new GameObject("ItemSlot");
        slot.transform.SetParent(root.transform, false);
        slot.transform.localPosition = new Vector3(0f, 1.0f, 0f);

        CookingStationPro st = root.AddComponent<CookingStationPro>();
        st.kind = StationKindPro.Fryer;
        st.displayName = "Deep Fryer";
        st.basket = basket.transform;
        st.basketDownPoint = down.transform;
        st.oilBubbles = bubbles;
        st.steam = steam;
        st.itemSlot = slot.transform;
        st.frySeconds = 9f;

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.55f, 0f);
        box.size = new Vector3(1.25f, 0.95f, 1.25f);
        return root;
    }

    static GameObject MakeBucket(Transform parent, Vector3 pos, Material bucketMat, Material rim, Texture2D soft)
    {
        GameObject root = Group("KFC Bucket", parent, pos);
        Prim("BucketBody", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.58f, 0.2f, 0.58f), bucketMat, false);
        Prim("BucketRim", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.62f, 0.025f, 0.62f), rim, false);
        Prim("BucketBottom", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.02f, 0.5f), rim, false);
        Tmp3D("BucketLabel", "CRISPY\nCHICKEN", root.transform, new Vector3(0f, 0.22f, 0.28f), 2.6f, Color.white, Vector3.one * 0.12f);

        BucketPro bucket = root.AddComponent<BucketPro>();
        bucket.slotPoints = new Transform[4];
        Vector3[] offsets = {
            new Vector3(-0.1f, 0.34f, -0.1f),
            new Vector3(0.1f, 0.34f, -0.1f),
            new Vector3(-0.1f, 0.34f, 0.1f),
            new Vector3(0.1f, 0.34f, 0.1f)
        };
        for (int i = 0; i < 4; i++)
        {
            GameObject s = new GameObject("Slot" + i);
            s.transform.SetParent(root.transform, false);
            s.transform.localPosition = offsets[i];
            bucket.slotPoints[i] = s.transform;
        }

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.22f, 0f);
        box.size = new Vector3(0.62f, 0.46f, 0.62f);

        return root;
    }

    // ────────────────────────────────────────────────────────────
    // CHARACTERS (imported Survivalist models + humanoid animations)
    // ────────────────────────────────────────────────────────────
    // The clip names only have to contain these keywords, so you can drop Mixamo
    // FBX files (Rig = Humanoid) in place of these and change the file names here.
    const string AnimFolder = "Assets/Survivalist/StarterAssets/ThirdPersonController/Character/Animations";
    const string CharacterControllerPath = Root + "/Animations/CharacterLocomotion.controller";

    static readonly string[] CharacterModels =
    {
        "Assets/Survivalist/Prefab/Survivalist (1).prefab",
        "Assets/Survivalist/Prefab/Survivalist (2).prefab",
        "Assets/Survivalist/Prefab/Survivalist (3).prefab",
        "Assets/Survivalist/Prefab/Survivalist (4).prefab",
    };

    static RuntimeAnimatorController characterAnimator;
    static readonly Dictionary<string, Material> characterMaterialCache = new Dictionary<string, Material>();

    static AnimationClip LoadAnimClip(string fileName, string keyword)
    {
        string path = AnimFolder + "/" + fileName;
        foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip clip = obj as AnimationClip;
            if (clip != null && clip.name.ToLowerInvariant().Contains(keyword)) return clip;
        }
        Debug.LogWarning("Animation clip not found in " + path + " (keyword '" + keyword + "')");
        return null;
    }

    static RuntimeAnimatorController CharacterAnimator()
    {
        if (characterAnimator != null) return characterAnimator;

        AnimationClip idle = LoadAnimClip("Stand--Idle.anim.fbx", "idle");
        AnimationClip walk = LoadAnimClip("Locomotion--Walk_N.anim.fbx", "walk");
        AnimationClip run = LoadAnimClip("Locomotion--Run_N.anim.fbx", "run");
        AnimationClip air = LoadAnimClip("Jump--InAir.anim.fbx", "inair");
        if (idle == null || walk == null || run == null) return null;

        // Always rebuild so the generated controller matches this script.
        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterControllerPath) != null)
            AssetDatabase.DeleteAsset(CharacterControllerPath);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(CharacterControllerPath);
        if (ctrl == null) return null;

        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState loco = sm.AddState("Locomotion", new Vector3(320f, 60f, 0f));
        BlendTree tree = new BlendTree
        {
            name = "IdleWalkRun",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };
        AssetDatabase.AddObjectToAsset(tree, ctrl);
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 0.5f);
        tree.AddChild(run, 1f);
        loco.motion = tree;
        // Unity's foot IK keeps the soles on the floor instead of letting the retargeted
        // stride push them through it.
        loco.iKOnFeet = true;

        // A state never restarts its own cycle: when the blend tree reaches the end it
        // stays on the last pose - the character freezes mid-step and slides, and only a
        // state change (like landing a jump) makes it walk again for one more cycle.
        // Two identical locomotion states that ping-pong at the end of every cycle keep
        // the legs running, whatever the clips' import settings / Loop Time say.
        AnimatorState locoLoop = sm.AddState("Locomotion Loop", new Vector3(560f, 60f, 0f));
        locoLoop.motion = tree;
        locoLoop.iKOnFeet = true;

        AnimatorStateTransition toLoop = loco.AddTransition(locoLoop);
        toLoop.hasExitTime = true;
        toLoop.exitTime = 1f;
        toLoop.duration = 0f;
        toLoop.hasFixedDuration = true;

        AnimatorStateTransition fromLoop = locoLoop.AddTransition(loco);
        fromLoop.hasExitTime = true;
        fromLoop.exitTime = 1f;
        fromLoop.duration = 0f;
        fromLoop.hasFixedDuration = true;

        sm.defaultState = loco;

        if (air != null)
        {
            AnimatorState jump = sm.AddState("Jump", new Vector3(320f, 220f, 0f));
            jump.motion = air;

            AnimatorStateTransition toJump = sm.AddAnyStateTransition(jump);
            toJump.hasExitTime = false;
            toJump.duration = 0.08f;
            toJump.canTransitionToSelf = false;
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            // Land: the moment the feet touch the floor again.
            AnimatorStateTransition land = jump.AddTransition(loco);
            land.hasExitTime = false;
            land.duration = 0.15f;
            land.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            // Safety net: never get stuck in the jump pose, even if "Grounded" is lost.
            AnimatorStateTransition recover = jump.AddTransition(loco);
            recover.hasExitTime = true;
            recover.exitTime = 0.9f;
            recover.duration = 0.15f;
        }

        AssetDatabase.SaveAssets();
        characterAnimator = ctrl;
        return ctrl;
    }


    /// <summary>Instantiates one of the Survivalist characters with locomotion animation.</summary>
    static GameObject SpawnMouse(Transform parent)
    {
        GameObject go;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RatPrefabPath);
        if (prefab != null)
        {
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "Mouse";
            go.transform.localPosition = new Vector3(0f, 0f, -5f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.5f;
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Mouse";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.1f, -5f);
            go.transform.localScale = Vector3.one * 0.2f;
        }

        // Remove any physics from the prefab.
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);

        // Keep it out of the baked NavMesh.
        NavMeshModifier mod = go.AddComponent<NavMeshModifier>();
        mod.overrideArea = true;
        mod.area = 1; // Not Walkable

        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent == null) agent = go.AddComponent<NavMeshAgent>();
        agent.radius = 0.15f;
        agent.height = 0.2f;
        agent.speed = 2f;
        agent.angularSpeed = 720f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.4f;

        if (go.GetComponent<MouseAI>() == null) go.AddComponent<MouseAI>();

        Debug.Log("Mouse spawned at " + go.transform.position);
        return go;
    }

    static GameObject SpawnCharacter(string name, Transform parent, Vector3 localPos, float yaw, int variant)
    {
        string path = CharacterModels[Mathf.Clamp(variant, 0, CharacterModels.Length - 1)];
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("Character model missing: " + path);
            return null;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one;

        // Movement comes from the CharacterController / code, so the model needs no physics.
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);

        // The pack keeps the Animator (plus its humanoid Avatar) on the mesh child, not on the
        // prefab root - without that Avatar the humanoid clips would play as a T-pose.
        Animator animator = go.GetComponentInChildren<Animator>(true);
        if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = CharacterAnimator();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Feet are kept on the floor at runtime by CharacterRigPro (measures the real mesh
        // bounds every frame), so nothing is baked into the model position here.

        // Different clothing skins so the chef and the two customers don't look identical.
        ApplyCharacterMaterials(go, Mathf.Clamp(variant + 1, 1, 4));

        CharacterRigPro rig = go.GetComponent<CharacterRigPro>();
        if (rig == null) rig = go.AddComponent<CharacterRigPro>();
        rig.animator = animator;

        // Keep characters out of the baked NavMesh (obstacles, not walkable surfaces).
        NavMeshModifier charMod = go.AddComponent<NavMeshModifier>();
        charMod.overrideArea = true;
        charMod.area = 1; // Not Walkable
        return go;
    }

    static void ApplyCharacterMaterials(GameObject go, int skin)
    {
        foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = CharacterMaterial(mats[i], skin);
            renderer.sharedMaterials = mats;
        }
    }

    static Material CharacterMaterial(Material embedded, int skin)
    {
        if (embedded == null) return null;
        if (embedded.shader != null && embedded.shader.name.Contains("Universal")) return embedded;

        string cacheKey = skin + "#" + embedded.name;
        if (characterMaterialCache.TryGetValue(cacheKey, out Material cached) && cached != null) return cached;

        // Pack material names look like Shirt3_Skin2, so the skin suffix picks the colour variant.
        Material source = FindPackMaterial(embedded.name, skin);
        Material look = source != null ? source : embedded;
        string baseName = "Mil_" + OnlyLetters(look.name.Replace("Mat_Military_", ""));
        if (baseName.Length <= 4) baseName = "Mil_Character";
        string path = Root + "/Materials/" + baseName + ".mat";

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader) { name = baseName };
            AssetDatabase.CreateAsset(mat, path);
        }

        // The pack's own materials use the built-in pipeline; reuse their maps on URP Lit.
        Texture albedo = MaterialTexture(source, "_MainTex");
        if (albedo == null) albedo = MaterialTexture(embedded, "_MainTex");
        Texture normal = MaterialTexture(source, "_BumpMap");
        if (normal == null) normal = MaterialTexture(embedded, "_BumpMap");

        if (albedo != null) mat.SetTexture("_BaseMap", albedo);
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (look.HasProperty("_Color")) mat.SetColor("_BaseColor", look.GetColor("_Color"));
        mat.SetFloat("_Smoothness", look.HasProperty("_Glossiness") ? look.GetFloat("_Glossiness") : 0.35f);
        EditorUtility.SetDirty(mat);

        characterMaterialCache[cacheKey] = mat;
        return mat;
    }

    static Texture MaterialTexture(Material m, string property)
    {
        return m != null && m.HasProperty(property) ? m.GetTexture(property) : null;
    }

    static string StripSkin(string name)
    {
        int i = name.LastIndexOf("_Skin", StringComparison.OrdinalIgnoreCase);
        return i > 0 ? name.Substring(0, i) : name;
    }

    static Material FindPackMaterial(string embeddedName, int skin)
    {
        string key = OnlyLetters(StripSkin(embeddedName.Replace("Mat_Military_", "")));
        if (key.Length == 0) return null;

        Material first = null;
        Material exact = null;
        Material fallback = null;
        string wanted = "skin" + skin;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Survivalist/Materials" }))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null) continue;
            string n = OnlyLetters(m.name);
            if (!n.StartsWith(key)) continue;
            if (first == null) first = m;
            if (n.EndsWith(wanted)) exact = m;
            if (n.EndsWith("skin1")) fallback = m;
        }
        if (exact != null) return exact;
        if (fallback != null) return fallback;
        return first;
    }

    static string OnlyLetters(string s)
    {
        string result = "";
        foreach (char c in s.ToLowerInvariant())
            if (char.IsLetterOrDigit(c)) result += c;
        return result;
    }

    static GameObject MakeCustomer(string name, Transform parent, Vector3 startPosition, Vector3 counterPosition, int variant)
    {
        GameObject root = Group(name, parent, startPosition);
        CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
        cap.height = 1.75f;
        cap.radius = 0.28f;
        cap.center = new Vector3(0f, 0.88f, 0f);

        // Real imported character (idle + walk animation come from its Animator).
        SpawnCharacter("Model", root.transform, Vector3.zero, 0f, variant);

        GameObject bubbleGo = Tmp3D("SpeechBubble", "Hello! I would like one bucket of fried chicken, please!", root.transform, new Vector3(0f, 2.05f, 0.15f), 2.6f, new Color(0.05f, 0.05f, 0.05f), Vector3.one * 0.12f);
        TextMeshPro bubble = bubbleGo.GetComponent<TextMeshPro>();

        Transform counterPoint = new GameObject("CounterPoint").transform;
        counterPoint.SetParent(root.transform.parent, false);
        counterPoint.position = counterPosition;

        CustomerPro cp = root.AddComponent<CustomerPro>();
        cp.startPoint = null;
        cp.counterPoint = counterPoint;
        cp.speechBubble = bubble;
        cp.rig = root.GetComponentInChildren<CharacterRigPro>(true);

        GameObject startMarker = new GameObject(name + "Start");
        startMarker.transform.SetParent(parent, false);
        startMarker.transform.position = startPosition;
        return root;
    }

    // ─────────────────────────────────────────────────────────────
    // PREFAB
    // ─────────────────────────────────────────────────────────────
    static GameObject BuildChickenPrefab(Texture2D friedTex, out Material raw, out Material floured, out Material mixture, out Material coated, out Material fried)
    {
        raw = Mat("Chicken_Raw", new Color(0.96f, 0.62f, 0.60f), 0.05f, 0.6f);
        floured = Mat("Chicken_Floured", new Color(0.97f, 0.95f, 0.91f), 0f, 0.25f);
        mixture = Mat("Chicken_Mixture", new Color(0.92f, 0.84f, 0.58f), 0.05f, 0.8f);
        coated = Mat("Chicken_Coated", new Color(0.93f, 0.82f, 0.60f), 0f, 0.3f);
        fried = Mat("Chicken_Fried", new Color(0.66f, 0.32f, 0.06f), 0f, 0.42f, friedTex);

        string[] candidates = { "Assets/Prefab/poulet.glb", "Assets/poulet.glb" };
        GameObject model = null;
        foreach (string p in candidates)
        {
            model = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (model != null) break;
        }

        GameObject root;
        if (model != null)
        {
            root = UnityEngine.Object.Instantiate(model);
            root.name = "ChickenPiece";
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (Renderer r in rends) b.Encapsulate(r.bounds);
                float h = Mathf.Max(0.01f, b.size.y);
                float s = 0.42f / h;
                root.transform.localScale = root.transform.localScale * s;
            }
        }
        else
        {
            root = new GameObject("ChickenPiece");
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.18f, 0.22f, 0.18f);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            GameObject bone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bone.name = "Bone";
            bone.transform.SetParent(root.transform, false);
            bone.transform.localPosition = new Vector3(0.16f, 0.1f, 0f);
            bone.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            bone.transform.localScale = new Vector3(0.05f, 0.12f, 0.05f);
            UnityEngine.Object.DestroyImmediate(bone.GetComponent<Collider>());
        }

        root.tag = "Chicken";

        Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(root.transform.position, Vector3.one * 0.2f);
        if (all.Length > 0)
        {
            bounds = all[0].bounds;
            foreach (Renderer r in all) bounds.Encapsulate(r.bounds);
        }

        BoxCollider box = root.GetComponent<BoxCollider>();
        if (box == null) box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(bounds.center);
        box.size = bounds.size / Mathf.Max(0.001f, root.transform.lossyScale.x);

        ChickenPro cp = root.GetComponent<ChickenPro>();
        if (cp == null) cp = root.AddComponent<ChickenPro>();
        cp.rawMat = raw;
        cp.flouredMat = floured;
        cp.mixtureMat = mixture;
        cp.coatedMat = coated;
        cp.friedMat = fried;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ChickenPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    // ─────────────────────────────────────────────────────────────
    // UI
    // ─────────────────────────────────────────────────────────────
    static TextMeshProUGUI Text(Transform parent, string name, string content, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        if (font != null) t.font = font;
        return t;
    }

    static GameObject Panel(Transform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, Color bg, Color fg)
    {
        GameObject go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = bg;
        TextMeshProUGUI txt = Text(go.transform, "Text", label, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 30, fg, TextAlignmentOptions.Center);
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.offsetMin = Vector2.zero;
        txt.rectTransform.offsetMax = Vector2.zero;
        return go.GetComponent<Button>();
    }

    static void AddListener(Button b, UnityEngine.Events.UnityAction action)
    {
        UnityEventTools.AddPersistentListener(b.onClick, action);
    }

    // ─────────────────────────────────────────────────────────────
    // BUILD
    // ─────────────────────────────────────────────────────────────
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode before building the restaurant.");
            return;
        }

        EnsureFolders();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        Texture2D tile = SaveTexture("Tile", 256, 256, (x, y) =>
        {
            int gx = x / 32, gy = y / 32;
            bool grout = (x % 32 < 2) || (y % 32 < 2);
            if (grout) return new Color(0.42f, 0.43f, 0.44f);
            bool alt = ((gx + gy) % 2) == 0;
            return alt ? new Color(0.72f, 0.73f, 0.74f) : new Color(0.64f, 0.65f, 0.66f);
        });
        Texture2D stripes = SaveTexture("BucketStripes", 256, 256, (x, y) =>
        {
            if (y > 235) return new Color(0.96f, 0.96f, 0.94f);
            int band = x / 32;
            return band % 2 == 0 ? new Color(0.72f, 0.05f, 0.05f) : new Color(0.96f, 0.95f, 0.92f);
        });
        Texture2D soft = SaveTexture("SoftCircle", 64, 64, (x, y) =>
        {
            float dx = (x - 31.5f) / 32f;
            float dy = (y - 31.5f) / 32f;
            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            return new Color(1f, 1f, 1f, d * d);
        });
        Texture2D friedTex = SaveTexture("FriedBreading", 128, 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.22f, y * 0.22f);
            float n2 = Mathf.PerlinNoise(x * 0.07f + 11f, y * 0.07f + 7f);
            float v = Mathf.Lerp(0.55f, 1f, n * 0.65f + n2 * 0.35f);
            return new Color(0.66f * v, 0.32f * v, 0.07f * v);
        });

        Material floorMat = Mat("FloorTile", Color.white, 0.1f, 0.55f, tile);
        Material wallMat = Mat("Wall", new Color(0.86f, 0.83f, 0.78f), 0f, 0.2f);
        Material steel = Mat("StainlessSteel", new Color(0.72f, 0.74f, 0.77f), 0.9f, 0.85f);
        Material steelDark = Mat("StainlessDark", new Color(0.35f, 0.36f, 0.38f), 0.85f, 0.7f);
        Material dark = Mat("DarkMetal", new Color(0.14f, 0.14f, 0.15f), 0.8f, 0.65f);
        Material oilMat = Mat("HotOil", new Color(0.62f, 0.35f, 0.06f), 0.15f, 0.95f);
        Material redMat = Mat("BrandRed", new Color(0.72f, 0.05f, 0.05f), 0.05f, 0.5f);
        Material bucketMat = Mat("BucketPaper", Color.white, 0f, 0.35f, stripes);
        Material flourMat = Mat("Flour", new Color(0.97f, 0.96f, 0.93f), 0f, 0.25f);
        Material seasonedMat = Mat("SeasonedFlour", new Color(0.9f, 0.8f, 0.58f), 0f, 0.3f);
        Material mixtureMat = Mat("IngredientMixture", new Color(0.9f, 0.78f, 0.42f), 0.1f, 0.85f);
        Material skin = Mat("Skin", new Color(0.85f, 0.62f, 0.48f), 0f, 0.45f);
        Material hair = Mat("Hair", new Color(0.12f, 0.08f, 0.06f), 0f, 0.4f);
        Material shirt1 = Mat("ShirtBlue", new Color(0.16f, 0.32f, 0.52f), 0f, 0.4f);
        Material shirt2 = Mat("ShirtGreen", new Color(0.18f, 0.42f, 0.28f), 0f, 0.4f);
        Material pants = Mat("Pants", new Color(0.15f, 0.15f, 0.18f), 0f, 0.4f);
        Material darkFace = Mat("DarkFace", new Color(0.05f, 0.05f, 0.05f), 0f, 0.3f);

        GameObject chickenPrefab = BuildChickenPrefab(friedTex, out Material rawMat, out Material flouredMat, out Material mixtureChickenMat, out Material coatedMat, out Material friedMat);

        // Fresh scene
        Scene activeBeforeBuild = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(activeBeforeBuild.path) && activeBeforeBuild.isDirty)
            EditorSceneManager.SaveScene(activeBeforeBuild);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.5f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = false;

        GameObject env = new GameObject("RESTAURANT");
        GameObject buildTag = new GameObject(SceneBuildTag);
        buildTag.transform.SetParent(env.transform, false);
        GameObject floor = Prim("Floor", PrimitiveType.Cube, env.transform, new Vector3(0f, -0.1f, 0f), new Vector3(18f, 0.2f, 14f), floorMat, true, true);
        Prim("Ceiling", PrimitiveType.Cube, env.transform, new Vector3(0f, 4.2f, 0f), new Vector3(18f, 0.2f, 14f), wallMat, false);
        Prim("WallBack", PrimitiveType.Cube, env.transform, new Vector3(0f, 2.1f, 7f), new Vector3(18f, 4.2f, 0.2f), wallMat, true);
        Prim("WallFront", PrimitiveType.Cube, env.transform, new Vector3(0f, 2.1f, -7f), new Vector3(18f, 4.2f, 0.2f), wallMat, true);
        Prim("WallLeft", PrimitiveType.Cube, env.transform, new Vector3(-9f, 2.1f, 0f), new Vector3(0.2f, 4.2f, 14f), wallMat, true);
        Prim("WallRight", PrimitiveType.Cube, env.transform, new Vector3(9f, 2.1f, 0f), new Vector3(0.2f, 4.2f, 14f), wallMat, true);

        // prep table
        GameObject prep = Group("Prep Table", env.transform, new Vector3(-2.5f, 0f, 1.6f));
        Prim("Top", PrimitiveType.Cube, prep.transform, new Vector3(0f, 1.0f, 0f), new Vector3(7.3f, 0.12f, 1.3f), steel, true);
        Prim("Leg1", PrimitiveType.Cube, prep.transform, new Vector3(-3.4f, 0.5f, -0.5f), new Vector3(0.1f, 1f, 0.1f), steelDark, true);
        Prim("Leg2", PrimitiveType.Cube, prep.transform, new Vector3(3.4f, 0.5f, -0.5f), new Vector3(0.1f, 1f, 0.1f), steelDark, true);
        Prim("Leg3", PrimitiveType.Cube, prep.transform, new Vector3(-3.4f, 0.5f, 0.5f), new Vector3(0.1f, 1f, 0.1f), steelDark, true);
        Prim("Leg4", PrimitiveType.Cube, prep.transform, new Vector3(3.4f, 0.5f, 0.5f), new Vector3(0.1f, 1f, 0.1f), steelDark, true);
        Prim("Shelf", PrimitiveType.Cube, prep.transform, new Vector3(0f, 0.45f, 0f), new Vector3(6.9f, 0.06f, 1.1f), steelDark, false);

        // raw tray
        GameObject rawTray = Group("Raw Chicken Tray", env.transform, new Vector3(-4.8f, 1.08f, 1.6f));
        Prim("Tray", PrimitiveType.Cube, rawTray.transform, Vector3.zero, new Vector3(1.6f, 0.06f, 1.3f), steel, true);
        Prim("TrayRim", PrimitiveType.Cube, rawTray.transform, new Vector3(0f, 0.06f, 0f), new Vector3(1.64f, 0.02f, 1.34f), steelDark, false);
        Tmp3D("Label", "RAW CHICKEN", rawTray.transform, new Vector3(0f, 0.5f, 0f), 3.2f, new Color(0.1f, 0.1f, 0.1f), Vector3.one * 0.16f);

        if (UnityEngine.Object.FindAnyObjectByType<TrashBinPro>() == null)
            MakeTrashBin(env.transform, new Vector3(5.2f, 0f, 2.4f));

        // stations
        MakeBowl("Flour Bowl", env.transform, new Vector3(-3.0f, 1.06f, 1.6f), steel, flourMat, StationKindPro.FlourBowl, "Flour Bowl");
        MakeBowl("Ingredient Mixture Bowl", env.transform, new Vector3(-1.4f, 1.06f, 1.6f), steel, mixtureMat, StationKindPro.MixtureBowl, "Ingredient Mixture");
        MakeBowl("Seasoned Flour Bowl", env.transform, new Vector3(0.2f, 1.06f, 1.6f), steel, seasonedMat, StationKindPro.SeasonedFlourBowl, "Seasoned Flour");
        MakeFryer(env.transform, new Vector3(3.0f, 0f, 1.6f), steel, dark, oilMat, soft);

        // drainage tray
        GameObject drain = Group("Drainage Tray", env.transform, new Vector3(3.0f, 1.04f, 0.2f));
        Prim("Tray", PrimitiveType.Cube, drain.transform, Vector3.zero, new Vector3(0.9f, 0.06f, 0.7f), steel, true);
        Prim("Grate", PrimitiveType.Cube, drain.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.8f, 0.02f, 0.6f), steelDark, false);
        Tmp3D("Label", "DRAINAGE", drain.transform, new Vector3(0f, 0.45f, 0f), 3.2f, new Color(0.1f, 0.1f, 0.1f), Vector3.one * 0.16f);

        // service counter
        GameObject service = Group("Service Counter", env.transform, new Vector3(0f, 0f, -2.4f));
        Prim("CounterTop", PrimitiveType.Cube, service.transform, new Vector3(0f, 1.05f, 0f), new Vector3(9f, 0.12f, 1.1f), steel, true);
        Prim("CounterFront", PrimitiveType.Cube, service.transform, new Vector3(0f, 0.52f, -0.5f), new Vector3(9f, 1.04f, 0.08f), redMat, true);
        Tmp3D("Sign", "FRESH FRIED CHICKEN", service.transform, new Vector3(0f, 2.9f, -0.56f), 2.2f, new Color(0.85f, 0.1f, 0.1f), Vector3.one * 0.25f);

        // cash register
        GameObject reg = Group("Cash Register", env.transform, new Vector3(3.6f, 1.12f, -2.4f));
        Prim("Base", PrimitiveType.Cube, reg.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.24f, 0.4f), dark, true);
        Prim("Screen", PrimitiveType.Cube, reg.transform, new Vector3(0f, 0.34f, 0.06f), new Vector3(0.38f, 0.22f, 0.05f), steelDark, false);
        Prim("ScreenGlow", PrimitiveType.Cube, reg.transform, new Vector3(0f, 0.34f, 0.09f), new Vector3(0.3f, 0.14f, 0.01f), Emissive("RegisterScreen", new Color(0.3f, 0.8f, 0.5f), 1.5f), false);
        Tmp3D("RegisterLabel", "REGISTER", reg.transform, new Vector3(0f, 0.55f, 0f), 2.5f, Color.black, Vector3.one * 0.1f);

        // bucket
        GameObject bucket = MakeBucket(env.transform, new Vector3(-1.0f, 1.13f, -2.05f), bucketMat, steelDark, soft);

        // shelves + props
        for (int s = 0; s < 3; s++)
        {
            GameObject shelf = Group("WallShelf" + s, env.transform, new Vector3(-6f, 1.2f + s * 0.75f, 6.75f));
            Prim("Shelf", PrimitiveType.Cube, shelf.transform, Vector3.zero, new Vector3(4f, 0.06f, 0.35f), steelDark, true);
            for (int k = 0; k < 6; k++)
            {
                GameObject box = Prim("Container" + k, PrimitiveType.Cube, shelf.transform, new Vector3(-1.6f + k * 0.65f, 0.17f, 0f), new Vector3(0.35f, 0.28f, 0.3f), k % 2 == 0 ? redMat : steel, false);
                box.transform.localRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(-8f, 8f), 0f);
            }
        }

        for (int i = 0; i < 4; i++)
        {
            GameObject pot = Prim("StoragePot" + i, PrimitiveType.Cylinder, env.transform, new Vector3(5.8f + (i % 2) * 0.55f, 0.28f, 4.5f + (i / 2) * 0.55f), new Vector3(0.42f, 0.28f, 0.42f), steel, true);
            Prim("Lid" + i, PrimitiveType.Cylinder, pot.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.02f, 0.04f, 1.02f), steelDark, false);
        }

        // ceiling lights
        for (int i = -1; i <= 1; i++)
        {
            GameObject lamp = new GameObject("CeilingLight" + i);
            lamp.transform.SetParent(env.transform, false);
            lamp.transform.localPosition = new Vector3(i * 4.5f, 3.9f, 0f);
            Light l = lamp.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = 2.2f;
            l.color = new Color(1f, 0.88f, 0.72f);
            Prim("LampShade", PrimitiveType.Cylinder, lamp.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.08f, 0.45f), steelDark, false);
        }

        GameObject sunGo = new GameObject("Directional Light");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.0f;
        sun.color = new Color(1f, 0.95f, 0.85f);
        sunGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        // raw chickens on tray (8 pieces = enough for two orders)
        for (int i = 0; i < 8; i++)
        {
            GameObject ch = (GameObject)PrefabUtility.InstantiatePrefab(chickenPrefab);
            ch.transform.SetParent(rawTray.transform, false);
            ch.transform.localPosition = new Vector3(-0.54f + (i % 4) * 0.36f, 0.12f, -0.28f + (i / 4) * 0.56f);
            ch.transform.localRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            ChickenPro cpHome = ch.GetComponent<ChickenPro>();
            if (cpHome != null) cpHome.CaptureHomeHere();
        }

        // player
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(-1.5f, 0f, 4.2f);
        player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.9f, 0f);

        GameObject pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(player.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot.transform, false);
        camGo.transform.localPosition = Vector3.zero;
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        camGo.AddComponent<AudioListener>();

        GameObject hold = new GameObject("HoldPoint");
        hold.transform.SetParent(camGo.transform, false);
        hold.transform.localPosition = Vector3.zero;

        PlayerControllerPro pc = player.AddComponent<PlayerControllerPro>();
        pc.cameraPivot = pivot.transform;
        PlayerInteractorPro pi = player.AddComponent<PlayerInteractorPro>();
        pi.playerCamera = cam;
        pi.holdPoint = hold.transform;

        // chef body: real imported character with idle / walk / run / jump animation
        GameObject chefModel = SpawnCharacter("Chef Model", player.transform, Vector3.zero, 0f, 0);
        ChefPro chef = player.AddComponent<ChefPro>();
        chef.rig = chefModel != null ? chefModel.GetComponent<CharacterRigPro>() : null;

        // customers
        Transform customersRoot = new GameObject("Customers").transform;
        customersRoot.SetParent(env.transform, false);

        CustomerPro c1 = MakeCustomer("Customer 1", customersRoot, new Vector3(-2.4f, 0f, -6.2f), new Vector3(-2.4f, 0f, -3.35f), 1).GetComponent<CustomerPro>();
        CustomerPro c2 = MakeCustomer("Customer 2", customersRoot, new Vector3(2.4f, 0f, -6.2f), new Vector3(2.4f, 0f, -3.35f), 2).GetComponent<CustomerPro>();

        GameObject cs1 = customersRoot.Find("Customer 1Start").gameObject;
        GameObject cs2 = customersRoot.Find("Customer 2Start").gameObject;
        c1.startPoint = cs1.transform;
        c2.startPoint = cs2.transform;
        c1.gameObject.SetActive(false);
        c2.gameObject.SetActive(false);

        // manager
        GameObject gmGo = new GameObject("GameManager");
        GameManagerPro gm = gmGo.AddComponent<GameManagerPro>();
        gm.bucket = bucket.GetComponent<BucketPro>();
        gm.customers = new CustomerPro[] { c1, c2 };
        gm.gameSceneName = "FriedChickenRestaurant";

        GameObject audioGo = new GameObject("AudioManager");
        audioGo.AddComponent<AudioPro>();

        // Canvas + UI
        GameObject canvasGo = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject uiRoot = new GameObject("GameUI", typeof(RectTransform));
        uiRoot.transform.SetParent(canvasGo.transform, false);
        GameUIPro ui = uiRoot.AddComponent<GameUIPro>();

        // HUD panel
        GameObject hud = Panel(canvasGo.transform, "HUD", new Color(0.05f, 0.05f, 0.06f, 0.78f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(430, 250));
        RectTransform hudRt = hud.GetComponent<RectTransform>();
        hudRt.pivot = new Vector2(0, 1);

        Color gold = new Color(1f, 0.78f, 0.25f);
        Color white = new Color(0.96f, 0.95f, 0.92f);

        ui.moneyText = Text(hud.transform, "MoneyText", "MONEY: $0", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -16), new Vector2(380, 38), 30, gold, TextAlignmentOptions.Left);
        ui.customerText = Text(hud.transform, "CustomerText", "CUSTOMER: 1/2", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -58), new Vector2(380, 30), 24, white, TextAlignmentOptions.Left);
        ui.preparedText = Text(hud.transform, "PreparedText", "CHICKEN PREPARED: 0/4", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -92), new Vector2(380, 30), 24, white, TextAlignmentOptions.Left);
        ui.bucketText = Text(hud.transform, "BucketText", "BUCKET: 0/4", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -126), new Vector2(380, 30), 24, white, TextAlignmentOptions.Left);
        ui.objectiveText = Text(hud.transform, "ObjectiveText", "OBJECTIVE: Prepare 4 crispy chicken pieces.", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -168), new Vector2(390, 66), 19, new Color(0.85f, 0.85f, 0.85f), TextAlignmentOptions.Left);
        ui.objectiveText.textWrappingMode = TextWrappingModes.Normal;

        ui.promptText = Text(canvasGo.transform, "PromptText", "", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1000, 64), 28, white, TextAlignmentOptions.Center);
        ui.promptText.outlineWidth = 0.22f;
        ui.promptText.outlineColor = new Color(0, 0, 0, 0.8f);

        ui.notificationText = Text(canvasGo.transform, "NotificationText", "", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(1200, 70), 32, gold, TextAlignmentOptions.Center);
        ui.notificationText.outlineWidth = 0.2f;
        ui.notificationText.outlineColor = new Color(0, 0, 0, 0.8f);

        // pause panel
        GameObject pause = Panel(canvasGo.transform, "PausePanel", new Color(0.03f, 0.03f, 0.04f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Text(pause.transform, "PauseTitle", "PAUSED", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(600, 100), 64, gold, TextAlignmentOptions.Center);
        Button resume = MakeButton(pause.transform, "RESUME", new Vector2(0, 110), new Vector2(360, 72), redMat.color, Color.white);
        Button restart = MakeButton(pause.transform, "RESTART LEVEL", new Vector2(0, 20), new Vector2(360, 72), new Color(0.15f, 0.15f, 0.17f), Color.white);
        Button quit = MakeButton(pause.transform, "QUIT", new Vector2(0, -70), new Vector2(360, 72), new Color(0.15f, 0.15f, 0.17f), Color.white);
        AddListener(resume, ui.ResumeGame);
        AddListener(restart, ui.RestartLevel);
        AddListener(quit, ui.QuitGame);
        ui.pausePanel = pause;

        // victory panel
        GameObject victory = Panel(canvasGo.transform, "VictoryPanel", new Color(0.02f, 0.02f, 0.03f, 0.94f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Text(victory.transform, "VictoryTitle", "LEVEL COMPLETED!", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 130), 76, gold, TextAlignmentOptions.Center);
        ui.victorySubText = Text(victory.transform, "VictorySub", "Congratulations! You successfully served both customers.", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(1400, 90), 34, white, TextAlignmentOptions.Center);
        ui.victoryMoneyText = Text(victory.transform, "VictoryMoney", "Total money earned: $40", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 70), 30, new Color(0.6f, 0.9f, 0.6f), TextAlignmentOptions.Center);
        Button again = MakeButton(victory.transform, "PLAY AGAIN", new Vector2(0, -80), new Vector2(380, 78), redMat.color, Color.white);
        Button main = MakeButton(victory.transform, "MAIN MENU", new Vector2(0, -180), new Vector2(380, 78), new Color(0.15f, 0.15f, 0.17f), Color.white);
        AddListener(again, ui.PlayAgain);
        AddListener(main, ui.MainMenu);
        ui.victoryPanel = victory;

        ui.pausePanel.SetActive(false);
        ui.victoryPanel.SetActive(false);

        // Bake a NavMesh on the floor so the mouse (and any AI agent) can walk on it.
        NavMeshSurface surface = env.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.BuildNavMesh();

        // Mouse (AI agent) that wanders to random spots on the baked NavMesh.
        SpawnMouse(env.transform);

        // EventSystem
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        // build settings (scene GUID only exists after the scene asset is imported)
        string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
        var scenes = new List<EditorBuildSettingsScene>();
        AddSceneIfExists(scenes, "Assets/Game/Scenes/XR Menu.unity");
        AddSceneIfExists(scenes, "Assets/Game/Scenes/vr game.unity");
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true) { guid = string.IsNullOrEmpty(sceneGuid) ? default : new GUID(sceneGuid) });
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();

        EditorPrefs.SetBool(SetupPrefsKey, true);
        Debug.Log("<b>FRIED CHICKEN GAME BUILT</b> scene=" + ScenePath +
                  " chickenPrefab=" + ChickenPrefabPath +
                  " stations=4 bucket=1 customers=2 UI=ok guid=" + sceneGuid);
    }


}
