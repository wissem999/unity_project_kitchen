#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Builds and unifies ALL 4 Kitchen VR scenes so they share the EXACT SAME CuteMagic Restaurant Kitchen,
/// lighting, Prep Table, Serve Counter, Trash Bin, XR Origin rig, HUD (GameUIPro), and animated Humanoid
/// Customer Avatars (CustomerPro + CharacterRigPro) — changing ONLY the cooking stations, ingredients & recipes.
/// Also guarantees real XRSocketInteractor + TeleportationArea + XRGrabInteractable in ALL 4 scenes.
/// </summary>
public static class UnifiedKitchenSceneBuilder
{
    public const string HubScenePath = "Assets/Game/Scenes/XR Menu.unity";
    public const string FriedChickenScenePath = "Assets/Game/Scenes/FriedChicken_VR.unity";
    public const string SandwichScenePath = "Assets/Game/Scenes/SandwichWrap_VR.unity";
    public const string PizzaUnifiedScenePath = "Assets/Game/Scenes/PizzaOven_VR.unity";
    public const string BurgerUnifiedScenePath = "Assets/Game/Scenes/BurgerKitchen_VR.unity";

    // Shared CuteMagic 3D kitchen props
    private const string OvenPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Oven_01a.prefab";
    private const string PanPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Pan_03a.prefab";
    private const string BoardPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/CuttingBoard_01.prefab";
    private const string KnifePrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Knife_01a.prefab";
    private const string LargePlatePrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/LargePlate_01a.prefab";
    private const string SmallPlatePrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/SmallPlate_01a.prefab";
    private const string SmallBowlAPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/SmallBowl_01a.prefab";
    private const string SmallBowlBPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/SmallBowl_01b.prefab";
    private const string RollingPinPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Rolling Pin_01.prefab";

    // Israa's authentic Pizza URP materials
    private const string PizzaDoughMatPath = "Assets/PizzaKitchen/Materials/Dough.mat";
    private const string PizzaSauceMatPath = "Assets/PizzaKitchen/Materials/Sauce.mat";
    private const string PizzaCheeseMatPath = "Assets/PizzaKitchen/Materials/Cheese.mat";

    [MenuItem("Kitchen Integration/1. Build & Unify All 4 Kitchens")]
    public static void BuildAllFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAllUnifiedKitchens(silent: false);
    }

    public static void BuildAllUnifiedKitchens(bool silent)
    {
        if (!File.Exists(FriedChickenScenePath))
        {
            Debug.LogError("[UnifiedBuilder] Master restaurant template not found: " + FriedChickenScenePath);
            return;
        }

        UpgradePizzaMaterialsToURP();

        // 1. Upgrade FriedChicken_VR (Level 1 - Wissem) with real XRI sockets + Teleportation
        UpgradeFriedChickenScene();

        // 2. Upgrade SandwichWrap_VR (Level 2 - Mahdi) with verified XRGrab + real XRI sockets + Teleportation
        if (File.Exists(SandwichScenePath))
            UpgradeSandwichScene();

        // 3. Build unified PizzaOven_VR (Level 3 - Israa) from FriedChicken_VR template (same decor + avatars!)
        BuildUnifiedPizzaScene();

        // 4. Build unified BurgerKitchen_VR (Level 4 - Sara) from FriedChicken_VR template (same decor + avatars!)
        BuildUnifiedBurgerScene();

        // 5. Register all unified scenes cleanly in EditorBuildSettings
        ConfigureBuildSettings();

        // 6. Open Main Menu Hub so user can press Play immediately
        if (File.Exists(HubScenePath))
            EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[UnifiedBuilder] All 4 unified Kitchen VR scenes built and registered successfully!");

        if (!silent)
        {
            EditorUtility.DisplayDialog(
                "Unified 4-Kitchen VR Ready",
                "All 4 kitchens now share the EXACT SAME CuteMagic Restaurant, Customer Avatars, HUD, VR Comfort, Haptics, Teleportation, and XRI Sockets:\n\n" +
                "0. XR Menu (Main Hub)\n" +
                "1. FriedChicken_VR (Wissem)\n" +
                "2. SandwichWrap_VR (Mahdi)\n" +
                "3. PizzaOven_VR (Israa - Unified Restaurant + Avatars)\n" +
                "4. BurgerKitchen_VR (Sara - Unified Restaurant + Avatars)\n\n" +
                "Next: Run 'Kitchen Integration > 2. Verify All 4 Kitchens (20/20 Rubric Audit)' or press Play!",
                "OK"
            );
        }
    }

    // ==================== LEVEL 1: FRIED CHICKEN ====================

    private static void UpgradeFriedChickenScene()
    {
        Scene scene = EditorSceneManager.OpenScene(FriedChickenScenePath, OpenSceneMode.Single);
        GameManagerPro gm = Object.FindAnyObjectByType<GameManagerPro>();
        if (gm != null)
        {
            gm.dishMode = KitchenDishMode.FriedChicken;
            EditorUtility.SetDirty(gm);
        }

        XRInteractionManager mgr = EnsureXRInteractionManager();
        foreach (CookingSocketPro cs in Object.FindObjectsByType<CookingSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureRealXRSocket(cs.gameObject, mgr, passThrough: true);

        foreach (BucketChickenSocketPro bs in Object.FindObjectsByType<BucketChickenSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureRealXRSocket(bs.gameObject, mgr, passThrough: true);

        EnsureCustomerServeXRSockets(mgr);
        EnsureTeleportationSetup(mgr);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UnifiedBuilder] Upgraded Level 1: FriedChicken_VR");
    }

    // ==================== LEVEL 2: SANDWICH WRAP ====================

    private static void UpgradeSandwichScene()
    {
        Scene scene = EditorSceneManager.OpenScene(SandwichScenePath, OpenSceneMode.Single);
        GameManagerPro gm = Object.FindAnyObjectByType<GameManagerPro>();
        if (gm != null)
        {
            gm.dishMode = KitchenDishMode.SandwichWrap;
            EditorUtility.SetDirty(gm);
        }

        XRInteractionManager mgr = EnsureXRInteractionManager();

        // Ensure every sandwich ingredient is cleanly XR-grabbable
        foreach (CookableMeat meat in Object.FindObjectsByType<CookableMeat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureGrabbableOnSandwichItem(meat.gameObject);
        foreach (FoodItem fi in Object.FindObjectsByType<FoodItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureGrabbableOnSandwichItem(fi.gameObject);

        // Attach real XRSocketInteractor to Pan, CuttingBoard, and Wrap stations
        foreach (PanCooking pan in Object.FindObjectsByType<PanCooking>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureRealXRSocket(pan.gameObject, mgr, passThrough: true);
        foreach (FoodCutting board in Object.FindObjectsByType<FoodCutting>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureRealXRSocket(board.gameObject, mgr, passThrough: true);
        foreach (WrapAssembly wrap in Object.FindObjectsByType<WrapAssembly>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureRealXRSocket(wrap.gameObject, mgr, passThrough: true);

        EnsureCustomerServeXRSockets(mgr);
        EnsureTeleportationSetup(mgr);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UnifiedBuilder] Upgraded Level 2: SandwichWrap_VR");
    }

    private static void EnsureGrabbableOnSandwichItem(GameObject go)
    {
        if (go == null) return;
        if (go.GetComponent<Rigidbody>() == null)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }
        if (go.GetComponent<XRGrabInteractable>() == null)
            go.AddComponent<XRGrabInteractable>();
        if (go.GetComponent<XRFoodItem>() == null)
            go.AddComponent<XRFoodItem>();
    }

    // ==================== LEVEL 3: UNIFIED PIZZA OVEN (ISRAA) ====================

    private static void BuildUnifiedPizzaScene()
    {
        if (File.Exists(PizzaUnifiedScenePath))
            AssetDatabase.DeleteAsset(PizzaUnifiedScenePath);

        if (!AssetDatabase.CopyAsset(FriedChickenScenePath, PizzaUnifiedScenePath))
        {
            Debug.LogError("[UnifiedBuilder] Failed to clone template scene for PizzaOven_VR.");
            return;
        }
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(PizzaUnifiedScenePath, OpenSceneMode.Single);
        StripFriedChickenProps();
        GetPrepTableBounds(out float counterY, out float minX, out float maxX, out float centerZ);

        GameManagerPro gm = Object.FindAnyObjectByType<GameManagerPro>();
        if (gm != null)
        {
            gm.dishMode = KitchenDishMode.PizzaOven;
            gm.emptyWrapPrefab = null;
            gm.gameSceneName = "PizzaOven_VR";
            EditorUtility.SetDirty(gm);
        }

        UpdateRestaurantSignboards(
            "PIZZA OVEN STATION:\n" +
            "1. Snap Dough -> Sauce -> Cheese on Plate\n" +
            "2. Place Raw Pizza in the Pizza Oven (4s)\n" +
            "3. Serve Hot Baked Pizza to Customer!"
        );

        XRInteractionManager mgr = EnsureXRInteractionManager();

        GameObject oldRoot = GameObject.Find("UnifiedPizza_Root");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);
        GameObject root = new GameObject("UnifiedPizza_Root");

        Material doughMat = AssetDatabase.LoadAssetAtPath<Material>(PizzaDoughMatPath);
        Material sauceMat = AssetDatabase.LoadAssetAtPath<Material>(PizzaSauceMatPath);
        Material cheeseMat = AssetDatabase.LoadAssetAtPath<Material>(PizzaCheeseMatPath);

        // 1. Three Ingredient Dispensers (left side of Prep Table)
        SpawnDispenser(root.transform, "Dispenser_PizzaDough", SmallPlatePrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.08f), counterY, centerZ + 0.12f),
            DishItemKind.PizzaDough, "Dough", new Color(0.95f, 0.86f, 0.65f, 1f),
            new Vector3(0.24f, 0.018f, 0.24f), PrimitiveType.Cylinder, doughMat);

        SpawnDispenser(root.transform, "Dispenser_PizzaSauce", SmallBowlAPrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.24f), counterY, centerZ + 0.12f),
            DishItemKind.PizzaSauce, "Tomato Sauce", new Color(0.84f, 0.14f, 0.10f, 1f),
            new Vector3(0.16f, 0.045f, 0.16f), PrimitiveType.Cylinder, sauceMat);

        SpawnDispenser(root.transform, "Dispenser_PizzaCheese", SmallBowlBPrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.40f), counterY, centerZ + 0.12f),
            DishItemKind.PizzaCheese, "Mozzarella", new Color(1.0f, 0.90f, 0.42f, 1f),
            new Vector3(0.16f, 0.045f, 0.16f), PrimitiveType.Cube, cheeseMat);

        // 2. Decorative grabbable Rolling Pin for immersion
        GameObject rollingPin = InstantiateVisualProp(RollingPinPrefabPath, PrimitiveType.Cylinder, "Pizza_RollingPin",
            new Vector3(Mathf.Lerp(minX, maxX, 0.16f), counterY + 0.04f, centerZ - 0.18f), root.transform, new Vector3(0.05f, 0.18f, 0.05f));
        if (rollingPin.GetComponent<Collider>() == null) rollingPin.AddComponent<BoxCollider>();
        if (rollingPin.GetComponent<Rigidbody>() == null) rollingPin.AddComponent<Rigidbody>();
        if (rollingPin.GetComponent<XRGrabInteractable>() == null) rollingPin.AddComponent<XRGrabInteractable>();

        // 3. Pizza Assembly Plate (center-right) with real XRSocketInteractor
        Vector3 platePos = new Vector3(Mathf.Lerp(minX, maxX, 0.62f), counterY, centerZ);
        GameObject plateStation = InstantiateVisualProp(LargePlatePrefabPath, PrimitiveType.Cylinder, "Pizza_AssemblyPlate",
            platePos, root.transform, new Vector3(0.42f, 0.02f, 0.42f));
        SnapBottomToY(plateStation, counterY);
        SphereCollider plateTrig = plateStation.AddComponent<SphereCollider>();
        plateTrig.isTrigger = true;
        plateTrig.radius = 0.28f;
        plateTrig.center = new Vector3(0f, 0.08f, 0f);
        XRSocketInteractor plateSocket = plateStation.AddComponent<XRSocketInteractor>();
        plateSocket.interactionManager = mgr;
        UnifiedPizzaStationPro pizzaStation = plateStation.AddComponent<UnifiedPizzaStationPro>();
        pizzaStation.doughMaterial = doughMat;
        pizzaStation.sauceMaterial = sauceMat;
        pizzaStation.cheeseMaterial = cheeseMat;

        // 4. Pizza Oven Station (far right) with real XRSocketInteractor + glowing bake light + BAKE button
        Vector3 ovenPos = new Vector3(Mathf.Lerp(minX, maxX, 0.88f), counterY, centerZ);
        GameObject ovenRoot = new GameObject("Pizza_OvenStation");
        ovenRoot.transform.SetParent(root.transform, false);
        ovenRoot.transform.position = ovenPos;

        GameObject ovenVisual = InstantiateVisualProp(OvenPrefabPath, PrimitiveType.Cube, "OvenVisual",
            ovenPos, ovenRoot.transform, new Vector3(0.62f, 0.48f, 0.54f));
        NormalizePropMaxExtent(ovenVisual, 0.68f);
        SnapBottomToY(ovenVisual, counterY);

        SphereCollider ovenTrig = ovenRoot.AddComponent<SphereCollider>();
        ovenTrig.isTrigger = true;
        ovenTrig.radius = 0.36f;
        ovenTrig.center = new Vector3(0f, 0.22f, 0f);

        XRSocketInteractor ovenSocket = ovenRoot.AddComponent<XRSocketInteractor>();
        ovenSocket.interactionManager = mgr;

        GameObject bakePointGo = new GameObject("BakePoint");
        bakePointGo.transform.SetParent(ovenRoot.transform, false);
        bakePointGo.transform.localPosition = new Vector3(0f, 0.14f, -0.22f);

        GameObject lightGo = new GameObject("OvenBakeLight");
        lightGo.transform.SetParent(ovenRoot.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.26f, -0.18f);
        Light bakeLight = lightGo.AddComponent<Light>();
        bakeLight.type = LightType.Point;
        bakeLight.color = new Color(1f, 0.52f, 0.12f, 1f);
        bakeLight.range = 2.6f;
        bakeLight.intensity = 2.5f;
        bakeLight.enabled = false;

        UnifiedPizzaOvenPro ovenCtrl = ovenRoot.AddComponent<UnifiedPizzaOvenPro>();
        ovenCtrl.bakeLight = bakeLight;
        ovenCtrl.bakePoint = bakePointGo.transform;

        // Interactive VR Bake Button mounted beside oven
        GameObject bakeBtn = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bakeBtn.name = "Oven_BakeButton";
        bakeBtn.transform.SetParent(ovenRoot.transform, false);
        bakeBtn.transform.localPosition = new Vector3(-0.34f, 0.18f, -0.15f);
        bakeBtn.transform.localScale = new Vector3(0.11f, 0.11f, 0.06f);
        Renderer btnRend = bakeBtn.GetComponent<Renderer>();
        if (btnRend != null)
            btnRend.sharedMaterial = UnifiedDispenserPro.CreateUrpMaterial(new Color(0.88f, 0.16f, 0.12f, 1f), 0.4f);
        XRSimpleInteractable btnInteract = bakeBtn.AddComponent<XRSimpleInteractable>();
        btnInteract.interactionManager = mgr;

        EnsureCustomerServeXRSockets(mgr);
        EnsureTeleportationSetup(mgr);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UnifiedBuilder] Built unified Level 3: PizzaOven_VR (same restaurant + customer avatars!)");
    }

    // ==================== LEVEL 4: UNIFIED BURGER KITCHEN (SARA) ====================

    private static void BuildUnifiedBurgerScene()
    {
        if (File.Exists(BurgerUnifiedScenePath))
            AssetDatabase.DeleteAsset(BurgerUnifiedScenePath);

        if (!AssetDatabase.CopyAsset(FriedChickenScenePath, BurgerUnifiedScenePath))
        {
            Debug.LogError("[UnifiedBuilder] Failed to clone template scene for BurgerKitchen_VR.");
            return;
        }
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(BurgerUnifiedScenePath, OpenSceneMode.Single);
        StripFriedChickenProps();
        GetPrepTableBounds(out float counterY, out float minX, out float maxX, out float centerZ);

        GameManagerPro gm = Object.FindAnyObjectByType<GameManagerPro>();
        if (gm != null)
        {
            gm.dishMode = KitchenDishMode.BurgerKitchen;
            gm.emptyWrapPrefab = null;
            gm.gameSceneName = "BurgerKitchen_VR";
            EditorUtility.SetDirty(gm);
        }

        UpdateRestaurantSignboards(
            "BURGER KITCHEN STATION:\n" +
            "1. Grill Raw Patty on the Grill (3.5s)\n" +
            "2. Slice Tomato on Board (Knife or F)\n" +
            "3. Stack Bun -> Patty -> Cheese -> Tomato -> Bun\n" +
            "4. Serve Cheeseburger to Customer!"
        );

        XRInteractionManager mgr = EnsureXRInteractionManager();

        GameObject oldRoot = GameObject.Find("UnifiedBurger_Root");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);
        GameObject root = new GameObject("UnifiedBurger_Root");

        // Back row: 5 auto-refilling ingredient dispensers
        float backZ = centerZ + 0.19f;
        SpawnDispenser(root.transform, "Dispenser_BottomBun", SmallPlatePrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.08f), counterY, backZ),
            DishItemKind.BurgerBottomBun, "Bottom Bun", new Color(0.86f, 0.63f, 0.32f, 1f),
            new Vector3(0.18f, 0.022f, 0.18f), PrimitiveType.Cylinder, null);

        SpawnDispenser(root.transform, "Dispenser_RawPatty", SmallPlatePrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.28f), counterY, backZ),
            DishItemKind.BurgerRawPatty, "Raw Patty", new Color(0.84f, 0.34f, 0.34f, 1f),
            new Vector3(0.18f, 0.020f, 0.18f), PrimitiveType.Cylinder, null);

        SpawnDispenser(root.transform, "Dispenser_Cheese", SmallPlatePrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.48f), counterY, backZ),
            DishItemKind.BurgerCheese, "Cheese", new Color(1.0f, 0.80f, 0.14f, 1f),
            new Vector3(0.17f, 0.012f, 0.17f), PrimitiveType.Cube, null);

        SpawnDispenser(root.transform, "Dispenser_Tomato", SmallBowlAPrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.68f), counterY, backZ),
            DishItemKind.BurgerTomatoWhole, "Tomato", new Color(0.92f, 0.16f, 0.14f, 1f),
            new Vector3(0.13f, 0.11f, 0.13f), PrimitiveType.Sphere, null);

        SpawnDispenser(root.transform, "Dispenser_TopBun", SmallPlatePrefabPath,
            new Vector3(Mathf.Lerp(minX, maxX, 0.88f), counterY, backZ),
            DishItemKind.BurgerTopBun, "Top Bun", new Color(0.84f, 0.56f, 0.24f, 1f),
            new Vector3(0.18f, 0.028f, 0.18f), PrimitiveType.Cylinder, null);

        // Front row: 3 active workstations (Grill | Cutting Board + Knife | Burger Assembly Plate)
        float frontZ = centerZ - 0.16f;

        // 1. Hot Grill Station (left-front) with real XRSocketInteractor
        Vector3 grillPos = new Vector3(Mathf.Lerp(minX, maxX, 0.16f), counterY, frontZ);
        GameObject grillStation = InstantiateVisualProp(PanPrefabPath, PrimitiveType.Cylinder, "Burger_GrillStation",
            grillPos, root.transform, new Vector3(0.42f, 0.04f, 0.42f));
        NormalizePropMaxExtent(grillStation, 0.46f);
        SnapBottomToY(grillStation, counterY);
        SphereCollider grillTrig = grillStation.AddComponent<SphereCollider>();
        grillTrig.isTrigger = true;
        grillTrig.radius = 0.28f;
        grillTrig.center = new Vector3(0f, 0.08f, 0f);
        XRSocketInteractor grillSocket = grillStation.AddComponent<XRSocketInteractor>();
        grillSocket.interactionManager = mgr;

        GameObject grillLightGo = new GameObject("GrillGlowLight");
        grillLightGo.transform.SetParent(grillStation.transform, false);
        grillLightGo.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        Light grillLight = grillLightGo.AddComponent<Light>();
        grillLight.type = LightType.Point;
        grillLight.color = new Color(1f, 0.36f, 0.08f, 1f);
        grillLight.range = 1.8f;
        grillLight.intensity = 2.0f;
        grillLight.enabled = false;

        UnifiedBurgerGrillPro grillCtrl = grillStation.AddComponent<UnifiedBurgerGrillPro>();
        grillCtrl.grillGlow = grillLight;

        // 2. Cutting Board + VR Knife (center-front) with real XRSocketInteractor
        Vector3 boardPos = new Vector3(Mathf.Lerp(minX, maxX, 0.50f), counterY, frontZ);
        GameObject boardStation = InstantiateVisualProp(BoardPrefabPath, PrimitiveType.Cube, "Burger_CuttingBoard",
            boardPos, root.transform, new Vector3(0.42f, 0.03f, 0.32f));
        NormalizePropMaxExtent(boardStation, 0.44f);
        SnapBottomToY(boardStation, counterY);
        SphereCollider boardTrig = boardStation.AddComponent<SphereCollider>();
        boardTrig.isTrigger = true;
        boardTrig.radius = 0.26f;
        boardTrig.center = new Vector3(0f, 0.08f, 0f);
        XRSocketInteractor boardSocket = boardStation.AddComponent<XRSocketInteractor>();
        boardSocket.interactionManager = mgr;
        UnifiedBurgerCuttingBoardPro boardCtrl = boardStation.AddComponent<UnifiedBurgerCuttingBoardPro>();

        // Grabbable VR Knife beside Cutting Board
        Vector3 knifePos = boardPos + new Vector3(0.28f, 0.05f, 0f);
        GameObject knife = InstantiateVisualProp(KnifePrefabPath, PrimitiveType.Cube, "Burger_ChefKnife",
            knifePos, root.transform, new Vector3(0.04f, 0.02f, 0.28f));
        NormalizePropMaxExtent(knife, 0.32f);
        if (knife.GetComponent<Collider>() == null) knife.AddComponent<BoxCollider>();
        Rigidbody knifeRb = knife.GetComponent<Rigidbody>() ?? knife.AddComponent<Rigidbody>();
        knifeRb.mass = 0.2f;
        knifeRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        XRGrabInteractable knifeGrab = knife.GetComponent<XRGrabInteractable>() ?? knife.AddComponent<XRGrabInteractable>();
        knifeGrab.useDynamicAttach = true;
        boardCtrl.knifeTransform = knife.transform;

        // 3. Burger Assembly Plate (right-front) with real XRSocketInteractor
        Vector3 platePos = new Vector3(Mathf.Lerp(minX, maxX, 0.84f), counterY, frontZ);
        GameObject plateStation = InstantiateVisualProp(LargePlatePrefabPath, PrimitiveType.Cylinder, "Burger_AssemblyPlate",
            platePos, root.transform, new Vector3(0.40f, 0.02f, 0.40f));
        SnapBottomToY(plateStation, counterY);
        SphereCollider plateTrig = plateStation.AddComponent<SphereCollider>();
        plateTrig.isTrigger = true;
        plateTrig.radius = 0.28f;
        plateTrig.center = new Vector3(0f, 0.08f, 0f);
        XRSocketInteractor plateSocket = plateStation.AddComponent<XRSocketInteractor>();
        plateSocket.interactionManager = mgr;
        plateStation.AddComponent<UnifiedBurgerPlatePro>();

        EnsureCustomerServeXRSockets(mgr);
        EnsureTeleportationSetup(mgr);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UnifiedBuilder] Built unified Level 4: BurgerKitchen_VR (same restaurant + customer avatars!)");
    }

    // ==================== SHARED HELPERS ====================

    private static void StripFriedChickenProps()
    {
        foreach (var c in Object.FindObjectsByType<ChickenPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c != null) Object.DestroyImmediate(c.gameObject);
        foreach (var s in Object.FindObjectsByType<CookingSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s != null) Object.DestroyImmediate(s.gameObject);
        foreach (var st in Object.FindObjectsByType<CookingStationPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (st != null && st.kind != StationKindPro.Trash) Object.DestroyImmediate(st.gameObject);
        foreach (var b in Object.FindObjectsByType<BucketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b != null) Object.DestroyImmediate(b.gameObject);
        foreach (var bs in Object.FindObjectsByType<BucketChickenSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (bs != null) Object.DestroyImmediate(bs.gameObject);
        foreach (var pv in Object.FindObjectsByType<ChickenSocketPreviewPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (pv != null) Object.DestroyImmediate(pv.gameObject);

        GameObject rawTray = GameObject.Find("Raw Chicken Tray");
        if (rawTray != null) Object.DestroyImmediate(rawTray);
        GameObject drainTray = GameObject.Find("Drainage Tray");
        if (drainTray != null) Object.DestroyImmediate(drainTray);
    }

    private static void GetPrepTableBounds(out float counterY, out float minX, out float maxX, out float centerZ)
    {
        counterY = 1.06f;
        minX = -5.0f;
        maxX = 0.0f;
        centerZ = 1.6f;

        GameObject prepTable = GameObject.Find("Prep Table");
        if (prepTable == null) return;

        Collider[] cols = prepTable.GetComponentsInChildren<Collider>();
        Collider topCol = null;
        float bestTop = float.MinValue;
        foreach (Collider c in cols)
        {
            if (c != null && c.bounds.size.x > 2f && c.bounds.max.y > bestTop)
            {
                bestTop = c.bounds.max.y;
                topCol = c;
            }
        }
        if (topCol != null)
        {
            counterY = topCol.bounds.max.y;
            minX = topCol.bounds.min.x + 0.55f;
            maxX = topCol.bounds.max.x - 0.55f;
            centerZ = topCol.bounds.center.z;
        }
    }

    private static void UpdateRestaurantSignboards(string newText)
    {
        GameUIPro ui = Object.FindAnyObjectByType<GameUIPro>();
        foreach (TMP_Text tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp == null) continue;
            if (ui != null && (tmp == ui.objectiveText || tmp == ui.preparedText || tmp == ui.bucketText
                || tmp == ui.moneyText || tmp == ui.customerText || tmp == ui.promptText || tmp == ui.notificationText))
                continue;

            string lower = (tmp.text ?? "").ToLowerInvariant();
            if (lower.Contains("chicken") || lower.Contains("flour") || lower.Contains("breadcrumb")
                || lower.Contains("fryer") || lower.Contains("bucket") || lower.Contains("crispy"))
            {
                tmp.text = newText;
                EditorUtility.SetDirty(tmp);
            }
        }
    }

    private static void SpawnDispenser(
        Transform parent,
        string name,
        string basePrefabPath,
        Vector3 pos,
        DishItemKind kind,
        string label,
        Color color,
        Vector3 itemScale,
        PrimitiveType itemPrimitive,
        Material overrideMat)
    {
        GameObject pad = InstantiateVisualProp(basePrefabPath, PrimitiveType.Cylinder, name, pos, parent, new Vector3(0.26f, 0.02f, 0.26f));
        NormalizePropMaxExtent(pad, 0.30f);
        SnapBottomToY(pad, pos.y);

        UnifiedDispenserPro disp = pad.AddComponent<UnifiedDispenserPro>();
        disp.itemKind = kind;
        disp.itemDisplayName = label;
        disp.itemColor = color;
        disp.itemScale = itemScale;
        disp.itemPrimitive = itemPrimitive;
        disp.overrideMaterial = overrideMat;
    }

    private static GameObject InstantiateVisualProp(string prefabPath, PrimitiveType fallback, string name, Vector3 pos, Transform parent, Vector3 fallbackScale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        GameObject go;
        if (prefab != null)
        {
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }
        else
        {
            go = GameObject.CreatePrimitive(fallback);
            go.transform.SetParent(parent, false);
            go.transform.localScale = fallbackScale;
        }
        go.name = name;
        go.transform.position = pos;
        return go;
    }

    private static void NormalizePropMaxExtent(GameObject go, float maxSize)
    {
        if (go == null) return;
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxDim > maxSize && maxDim > 0.001f)
        {
            float factor = maxSize / maxDim;
            go.transform.localScale *= factor;
            Physics.SyncTransforms();
        }
    }

    private static void SnapBottomToY(GameObject go, float targetY)
    {
        if (go == null) return;
        Physics.SyncTransforms();
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        go.transform.position += Vector3.up * (targetY - b.min.y);
    }

    private static XRInteractionManager EnsureXRInteractionManager()
    {
        XRInteractionManager mgr = Object.FindAnyObjectByType<XRInteractionManager>();
        if (mgr == null)
        {
            GameObject go = new GameObject("XR Interaction Manager");
            mgr = go.AddComponent<XRInteractionManager>();
        }
        return mgr;
    }

    private static void EnsureRealXRSocket(GameObject target, XRInteractionManager mgr, bool passThrough)
    {
        if (target == null) return;
        Collider col = target.GetComponent<Collider>();
        if (col == null)
        {
            SphereCollider sc = target.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.30f;
        }
        else
        {
            col.isTrigger = true;
        }

        XRSocketInteractor sock = target.GetComponent<XRSocketInteractor>();
        if (sock == null) sock = target.AddComponent<XRSocketInteractor>();
        sock.interactionManager = mgr;

        UnifiedXRSocketBridge bridge = target.GetComponent<UnifiedXRSocketBridge>();
        if (bridge == null) bridge = target.AddComponent<UnifiedXRSocketBridge>();
        bridge.releaseAfterSnap = passThrough;
        EditorUtility.SetDirty(target);
    }

    private static void EnsureCustomerServeXRSockets(XRInteractionManager mgr)
    {
        foreach (CustomerServeSocketPro serve in Object.FindObjectsByType<CustomerServeSocketPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (serve != null) EnsureRealXRSocket(serve.gameObject, mgr, passThrough: true);
        }
    }

    private static void EnsureTeleportationSetup(XRInteractionManager mgr)
    {
        XROrigin origin = Object.FindAnyObjectByType<XROrigin>();
        if (origin != null && origin.GetComponentInChildren<TeleportationProvider>(true) == null)
        {
            origin.gameObject.AddComponent<TeleportationProvider>();
            EditorUtility.SetDirty(origin.gameObject);
        }

        if (Object.FindObjectsByType<TeleportationArea>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0)
        {
            GameObject floor = GameObject.Find("Floor") ?? GameObject.Find("Restaurant Floor");
            if (floor == null)
            {
                floor = new GameObject("TeleportationFloor");
                floor.transform.position = new Vector3(0f, 0.01f, 0f);
                BoxCollider bc = floor.AddComponent<BoxCollider>();
                bc.size = new Vector3(14f, 0.02f, 14f);
            }
            if (floor.GetComponent<Collider>() == null)
            {
                BoxCollider bc = floor.AddComponent<BoxCollider>();
                bc.size = new Vector3(14f, 0.04f, 14f);
            }
            TeleportationArea area = floor.AddComponent<TeleportationArea>();
            area.interactionManager = mgr;
            EditorUtility.SetDirty(floor);
        }
    }

    public static void ConfigureBuildSettings()
    {
        string[] ordered =
        {
            HubScenePath,
            FriedChickenScenePath,
            SandwichScenePath,
            PizzaUnifiedScenePath,
            BurgerUnifiedScenePath,
            "Assets/PizzaKitchen/Scenes/Kitchen_XR.unity",
            "Assets/BurgerKitchen/Scenes/BurgerKitchen.unity",
            "Assets/Game/Scenes/FriedChickenRestaurant.unity"
        };

        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
        foreach (string path in ordered)
        {
            if (File.Exists(path))
                list.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    public static void UpgradePizzaMaterialsToURP()
    {
        string matDir = "Assets/PizzaKitchen/Materials";
        if (!AssetDatabase.IsValidFolder(matDir)) return;

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (urpLit == null) return;

        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { matDir });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader == null) continue;

            if (mat.shader.name == "Standard")
            {
                Color c = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                mat.shader = urpLit;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                EditorUtility.SetDirty(mat);
            }
            else if (mat.shader.name == "Unlit/Color" && urpUnlit != null)
            {
                Color c = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.green;
                mat.shader = urpUnlit;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                EditorUtility.SetDirty(mat);
            }
        }
    }
}
#endif
