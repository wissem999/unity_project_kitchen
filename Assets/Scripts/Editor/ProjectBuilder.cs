#if UNITY_EDITOR
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Construit TOUTE la scene "Kitchen" automatiquement (cuisine, chef, four, comptoirs, clients, interface).
// Se lance seul a la premiere ouverture du projet, ou via le menu  Pizza > Construire la scene.
public static class ProjectBuilder
{
    private const string ScenePath = "Assets/Scenes/Kitchen.unity";
    private const string MatDir = "Assets/Materials";
    private const string PrefabDir = "Assets/Prefabs";

    [InitializeOnLoadMethod]
    private static void AutoRun()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!File.Exists(ScenePath)) Build();
            else if (string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path))
                EditorSceneManager.OpenScene(ScenePath);
        };
    }

    [MenuItem("Pizza/Construire la scene")]
    public static void Build()
    {
        Folder("Assets/Scenes"); Folder(MatDir); Folder(PrefabDir);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ---------- Groupes de la hierarchie ----------
        Transform world = Group("_World");
        Transform kitchen = Group("Kitchen", world);
        Transform managers = Group("_Managers");
        Transform player = Group("_Player");
        Transform ui = Group("_UI");
        Transform lighting = Group("_Lighting");

        MoveIn("Directional Light", lighting);

        // ---------- Materiaux ----------
        Material mFloor = Mat("Floor", new Color(0.82f, 0.78f, 0.7f));
        Material mWall = Mat("Wall", new Color(0.93f, 0.93f, 0.88f));
        Material mCounter = Mat("Counter", new Color(0.55f, 0.36f, 0.2f));
        Material mBar = Mat("Bar", new Color(0.35f, 0.2f, 0.12f));
        Material mMetal = Mat("OvenMetal", new Color(0.3f, 0.3f, 0.33f));
        Material mDoor = Mat("OvenDoor", new Color(0.15f, 0.15f, 0.18f));
        Material mPlate = Mat("Plate", Color.white);
        Material mDough = Mat("Dough", new Color(0.96f, 0.85f, 0.6f));
        Material mSauce = Mat("Sauce", new Color(0.8f, 0.1f, 0.05f));
        Material mCheese = Mat("Cheese", new Color(1f, 0.85f, 0.2f));
        Material mChef = Mat("ChefBody", new Color(0.95f, 0.95f, 0.95f));
        Material mCustomer = Mat("CustomerBody", Color.white);
        Material mSkin = Mat("CustomerSkin", new Color(1f, 0.8f, 0.65f));
        Material mBarUnlit = Mat("PatienceBar", Color.green, "Unlit/Color");

        // ---------- Decor ----------
        Prim(PrimitiveType.Cube, "Floor", kitchen, new Vector3(0, -0.1f, 1.5f), new Vector3(20, 0.2f, 22), mFloor);
        Prim(PrimitiveType.Cube, "Wall_Back", kitchen, new Vector3(0, 2, -9.5f), new Vector3(20, 4, 0.3f), mWall);
        Prim(PrimitiveType.Cube, "Wall_Front", kitchen, new Vector3(0, 2, 12.5f), new Vector3(20, 4, 0.3f), mWall);
        Prim(PrimitiveType.Cube, "Wall_Left", kitchen, new Vector3(-10, 2, 1.5f), new Vector3(0.3f, 4, 22), mWall);
        Prim(PrimitiveType.Cube, "Wall_Right", kitchen, new Vector3(10, 2, 1.5f), new Vector3(0.3f, 4, 22), mWall);

        // Plan de travail du chef + assiette
        Prim(PrimitiveType.Cube, "PrepCounter", kitchen, new Vector3(0, 0.5f, 0), new Vector3(4, 1, 1.5f), mCounter);
        GameObject plate = Prim(PrimitiveType.Cylinder, "Plate", kitchen, new Vector3(0, 1.01f, 0), new Vector3(0.7f, 0.01f, 0.7f), mPlate);
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        Transform platePoint = Empty("PlatePoint", kitchen, new Vector3(0, 1.02f, 0));
        Transform spawnPoint = Empty("IngredientSpawnPoint", kitchen, new Vector3(-1.5f, 1.6f, 0));

        // Comptoir de service (cote clients)
        Prim(PrimitiveType.Cube, "ServiceBar", kitchen, new Vector3(0, 0.55f, 3), new Vector3(12, 1.1f, 0.6f), mBar);

        // Four : corps + porte articulee (pivot en bas)
        Transform oven = Group("Oven", kitchen);
        Prim(PrimitiveType.Cube, "OvenBody", oven, new Vector3(5, 0.7f, -6), new Vector3(1.8f, 1.4f, 1.4f), mMetal);
        GameObject pivot = new GameObject("OvenDoorPivot");
        pivot.transform.SetParent(oven, false);
        pivot.transform.position = new Vector3(5, 0.25f, -5.33f);
        GameObject door = Prim(PrimitiveType.Cube, "Door", pivot.transform, Vector3.zero, new Vector3(1.4f, 0.8f, 0.06f), mDoor);
        door.transform.localPosition = new Vector3(0, 0.4f, 0);
        door.GetComponent<BoxCollider>().isTrigger = true; // le chef ne bute pas dessus, mais le clic fonctionne
        OvenDoor ovenDoor = pivot.AddComponent<OvenDoor>();

        GameObject lightObj = new GameObject("OvenLight");
        lightObj.transform.SetParent(oven, false);
        lightObj.transform.position = new Vector3(5, 0.8f, -5f);
        Light ovenLight = lightObj.AddComponent<Light>();
        ovenLight.type = LightType.Point;
        ovenLight.color = new Color(1f, 0.5f, 0.1f);
        ovenLight.range = 3.5f;
        ovenLight.intensity = 2f;
        ovenLight.enabled = false;

        // Zone physique du four (trigger) sur la couche "Ignore Raycast" pour ne pas bloquer les clics
        GameObject zone = new GameObject("OvenZone");
        zone.transform.SetParent(oven, false);
        zone.transform.position = new Vector3(5, 1.5f, -3.8f);
        zone.layer = 2;
        BoxCollider zb = zone.AddComponent<BoxCollider>();
        zb.isTrigger = true;
        zb.size = new Vector3(5, 3, 3.4f);

        // Lumiere de la cuisine
        GameObject lamp = new GameObject("KitchenLamp");
        lamp.transform.SetParent(lighting, false);
        lamp.transform.position = new Vector3(0, 3.5f, 0);
        Light l = lamp.AddComponent<Light>();
        l.type = LightType.Point; l.range = 12f; l.intensity = 1.2f; l.color = new Color(1f, 0.95f, 0.85f);

        // ---------- NavMesh (avant le chef, pour ne pas creuser un trou sous lui) ----------
        GameObject navObj = new GameObject("NavMesh");
        navObj.transform.SetParent(world, false);
        NavMeshSurface surface = navObj.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~(1 << 2);
        surface.BuildNavMesh();

        // ---------- Systeme clients ----------
        Transform sys = Group("CustomerSystem", managers);
        Transform tService = Empty("ServicePoint", sys, Snap(new Vector3(0, 0, 4.4f)));
        Transform tSpawn = Empty("CustomerSpawn", sys, Snap(new Vector3(8, 0, 11)));
        Transform tExit = Empty("CustomerExit", sys, Snap(new Vector3(-8, 0, 11)));

        // ---------- Chef ----------
        GameObject chef = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        chef.name = "Chef";
        chef.transform.SetParent(player, false);
        chef.transform.position = new Vector3(0, 1, -3);
        chef.layer = 2;
        chef.GetComponent<MeshRenderer>().sharedMaterial = mChef;
        Rigidbody chefRb = chef.AddComponent<Rigidbody>();
        chefRb.mass = 70f;
        chef.AddComponent<ChefController>();
        GameObject hat = Prim(PrimitiveType.Cylinder, "ChefHat", chef.transform, Vector3.zero, new Vector3(0.55f, 0.18f, 0.55f), mChef);
        hat.transform.localPosition = new Vector3(0, 1.15f, 0);
        Object.DestroyImmediate(hat.GetComponent<Collider>());

        Camera cam = Camera.main;
        cam.transform.SetParent(chef.transform, false);
        cam.transform.localPosition = new Vector3(0, 0.8f, 0);
        cam.transform.localRotation = Quaternion.Euler(15, 0, 0);
        ChefHeadBob bob = cam.gameObject.AddComponent<ChefHeadBob>();
        bob.body = chefRb;
        CameraSwitcher sw = cam.gameObject.AddComponent<CameraSwitcher>();
        sw.headBob = bob;

        // ---------- Interface ----------
        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(ui, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);

        Text recipeText = MakeText(canvasGo.transform, "RecipeText", new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(1400, 60), 38, TextAnchor.UpperCenter, "");
        Text infoText = MakeText(canvasGo.transform, "InfoText", new Vector2(0, 1), new Vector2(30, -50), new Vector2(900, 50), 28, TextAnchor.UpperLeft, "");
        infoText.rectTransform.pivot = new Vector2(0, 1);
        Text hintText = MakeText(canvasGo.transform, "HintText", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1400, 60), 34, TextAnchor.LowerCenter, "");
        Text controls = MakeText(canvasGo.transform, "ControlsText", new Vector2(0, 0), new Vector2(30, 20), new Vector2(1800, 40), 22, TextAnchor.LowerLeft,
            "WASD : bouger | Q/E : tourner | Espace : sauter | 1-2-3 : ingredients | Clic-glisser : poser | C : vue | F : cuire | Echap : pause");
        controls.rectTransform.pivot = new Vector2(0, 0);
        Text pauseText = MakeText(canvasGo.transform, "PauseText", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 300), 80, TextAnchor.MiddleCenter, "PAUSE\nEchap pour reprendre");
        pauseText.gameObject.SetActive(false);

        // ---------- GameManager ----------
        GameObject gm = new GameObject("GameManager");
        gm.transform.SetParent(managers, false);

        RecipeManager rm = gm.AddComponent<RecipeManager>();
        rm.recipeText = recipeText;
        rm.plate = platePoint;

        IngredientSpawner sp = gm.AddComponent<IngredientSpawner>();
        sp.spawnPoint = spawnPoint;
        sp.doughMat = mDough; sp.sauceMat = mSauce; sp.cheeseMat = mCheese;

        GameSession gs = gm.AddComponent<GameSession>();
        gs.pausePanel = pauseText.gameObject;

        CreateAnimatorController();
        CustomerAI prefab = CreateCustomerPrefab(mCustomer, mSkin, mBarUnlit);

        CustomerManager cm = gm.AddComponent<CustomerManager>();
        cm.customerPrefab = prefab;
        cm.spawnPoint = tSpawn;
        cm.servicePoint = tService;
        cm.exitPoint = tExit;
        cm.queueDirection = Vector3.forward;
        cm.infoText = infoText;

        OvenController oc = zone.AddComponent<OvenController>();
        oc.door = ovenDoor;
        oc.bakeLight = ovenLight;
        oc.hintText = hintText;

        // ---------- Sauvegarde ----------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Pizza : scene 'Kitchen' construite. Appuyez sur Play !");
    }

    // ---------------------------------------------------------------- outils
    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace("\\", "/"), Path.GetFileName(path));
    }

    private static Transform Group(string name, Transform parent = null)
    {
        GameObject g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static void MoveIn(string name, Transform parent)
    {
        GameObject g = GameObject.Find(name);
        if (g != null) g.transform.SetParent(parent, true);
    }

    private static Transform Empty(string name, Transform parent, Vector3 pos)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        return g.transform;
    }

    private static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    private static Vector3 Snap(Vector3 p)
    {
        if (NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, NavMesh.AllAreas)) return hit.position;
        return p;
    }

    private static Material Mat(string name, Color c, string shader = "Standard")
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Shader s = Shader.Find(shader);
        if (s == null) s = Shader.Find("Standard");
        m = new Material(s);
        m.color = c;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, string content)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor;
        rt.pivot = new Vector2(anchor.x, anchor.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.text = content;
        t.raycastTarget = false;
        Shadow sh = go.AddComponent<Shadow>();
        sh.effectDistance = new Vector2(2, -2);
        return t;
    }

    private static void CreateAnimatorController()
    {
        string path = PrefabDir + "/CharacterAnimator.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) return;

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Served", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Angry", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        AnimatorState walk = sm.AddState("Walk");
        AnimatorState happy = sm.AddState("Happy");
        AnimatorState angry = sm.AddState("Angry");
        sm.defaultState = idle;

        AnimatorStateTransition t1 = idle.AddTransition(walk);
        t1.hasExitTime = false; t1.duration = 0.15f;
        t1.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        AnimatorStateTransition t2 = walk.AddTransition(idle);
        t2.hasExitTime = false; t2.duration = 0.15f;
        t2.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
        AnimatorStateTransition t3 = sm.AddAnyStateTransition(happy);
        t3.hasExitTime = false; t3.duration = 0.1f;
        t3.AddCondition(AnimatorConditionMode.If, 0, "Served");
        AnimatorStateTransition t4 = sm.AddAnyStateTransition(angry);
        t4.hasExitTime = false; t4.duration = 0.1f;
        t4.AddCondition(AnimatorConditionMode.If, 0, "Angry");
        AnimatorStateTransition t5 = happy.AddTransition(idle);
        t5.hasExitTime = true; t5.exitTime = 0.9f; t5.duration = 0.15f;
        AnimatorStateTransition t6 = angry.AddTransition(idle);
        t6.hasExitTime = true; t6.exitTime = 0.9f; t6.duration = 0.15f;
        EditorUtility.SetDirty(ctrl);
    }

    private static CustomerAI CreateCustomerPrefab(Material bodyMat, Material skinMat, Material barMat)
    {
        string path = PrefabDir + "/Customer.prefab";

        GameObject root = new GameObject("Customer");
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(visual.transform, false);
        body.transform.localPosition = new Vector3(0, 0.8f, 0);
        body.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        body.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        Object.DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(visual.transform, false);
        head.transform.localPosition = new Vector3(0, 1.85f, 0);
        head.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        head.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f; agent.height = 2f; agent.speed = 2.5f;
        agent.angularSpeed = 360f; agent.acceleration = 8f; agent.stoppingDistance = 0.1f;

        CustomerAI ai = root.AddComponent<CustomerAI>();
        ai.bodyRenderer = body.GetComponent<MeshRenderer>();
        ai.barMaterial = barMat;

        CharacterAnimationDriver drv = root.AddComponent<CharacterAnimationDriver>();
        drv.visual = visual.transform;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved.GetComponent<CustomerAI>();
    }
}
#endif
