using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

public static class SandwichIntegrationSetup
{
    const string VrScenePath = "Assets/Game/Scenes/SandwichWrap_VR.unity";
    const string MeatPrefabPath = "Assets/Food/Meat_Prefab.prefab";
    const string EmptyWrapPrefabPath = "Assets/Food/EmptyWrap_Prefab.prefab";
    const string VeggieCube1Path = "Assets/Food/Cube.prefab";
    const string VeggieCube2Path = "Assets/Food/Cube 1.prefab";
    const string PanPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Pan_03a.prefab";
    const string BoardPrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/CuttingBoard_01.prefab";
    const string Veg1PrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Vegetables_01.prefab";
    const string Veg2PrefabPath = "Assets/CuteMagic_Room/CuteMagic_Room_Kitchen/Prefab/Vegetables_02.prefab";

    [MenuItem("Tools/Replace Fried Chicken With Sandwich Dish")]
    public static void ReplaceFriedChicken()
    {
        Scene scene = EditorSceneManager.OpenScene(VrScenePath);

        // 1. Adjust VR player height via CameraFloorOffsetObject so both head & hands are at standing height
        var origin = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (origin != null && origin.CameraFloorOffsetObject != null)
        {
            Vector3 p = origin.CameraFloorOffsetObject.transform.localPosition;
            p.y = 1.45f;
            origin.CameraFloorOffsetObject.transform.localPosition = p;
            EditorUtility.SetDirty(origin.CameraFloorOffsetObject);
        }
        var camHeight = Object.FindAnyObjectByType<KitchenVR.VRCameraHeightPro>();
        if (camHeight != null)
        {
            camHeight.extraHeight = 1.45f;
            EditorUtility.SetDirty(camHeight);
        }

        // Find actual Prep Table bounds in the scene so nothing can ever be off-table
        float counterY = 1.06f;
        float minX = -5.5f, maxX = 0.5f, centerZ = 1.6f;
        GameObject prepTable = GameObject.Find("Prep Table");
        if (prepTable != null)
        {
            Collider[] cols = prepTable.GetComponentsInChildren<Collider>();
            Collider topCol = null;
            float bestTop = float.MinValue;
            foreach (var c in cols)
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
                minX = topCol.bounds.min.x + 0.6f;
                maxX = topCol.bounds.max.x - 0.6f;
                centerZ = topCol.bounds.center.z;
                Debug.Log($"[SandwichSetup] Found Prep Table: X=[{minX:F2}, {maxX:F2}], Y={counterY:F2}, Z={centerZ:F2}");
            }
        }

        // 2. Remove all fried chicken gameplay objects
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

        // 3. Remove or update any static "how to make fried chicken" signs/text in scene
        GameUIPro ui = Object.FindAnyObjectByType<GameUIPro>();
        foreach (var tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp == null) continue;
            if (ui != null && (tmp == ui.objectiveText || tmp == ui.preparedText || tmp == ui.bucketText || tmp == ui.moneyText || tmp == ui.customerText || tmp == ui.promptText || tmp == ui.notificationText))
                continue;

            string lower = (tmp.text ?? "").ToLowerInvariant();
            if (lower.Contains("chicken") || lower.Contains("flour") || lower.Contains("breadcrumb") || lower.Contains("fryer") || lower.Contains("bucket") || lower.Contains("crispy"))
            {
                tmp.text = "SANDWICH STATION:\n1. Cook Meat in Pan\n2. Cut Meat & Veggies on Board\n3. Drop 2 Veggies + 2 Meat on Wrap\n4. Serve Sandwich to Customer!";
            }
        }

        // 4. Clean up previous SandwichDish_Root and root food items if re-running
        GameObject oldRoot = GameObject.Find("SandwichDish_Root");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);
        foreach (string n in new[] { "RawMeat_1", "RawMeat_2", "Veggie_1", "Veggie_2" })
        {
            GameObject oldItem = GameObject.Find(n);
            if (oldItem != null) Object.DestroyImmediate(oldItem);
        }

        GameObject root = new GameObject("SandwichDish_Root");

        Vector3 panPos = new Vector3(Mathf.Lerp(minX, maxX, 0.05f), counterY, centerZ);
        Vector3 boardPos = new Vector3(Mathf.Lerp(minX, maxX, 0.50f), counterY, centerZ);
        Vector3 wrapPos = new Vector3(Mathf.Lerp(minX, maxX, 0.92f), counterY, centerZ);

        // 5. Spawn Pan (Pan_03a) lying flat on the counter with handle pointing along the table
        GameObject pan = InstantiatePrefabOrPrimitive(PanPrefabPath, PrimitiveType.Cylinder, "Sandwich_Pan", panPos, root.transform);
        Renderer panRend = pan.GetComponentInChildren<Renderer>();
        if (panRend != null && panRend.bounds.size.y > panRend.bounds.size.z)
        {
            pan.transform.rotation = Quaternion.Euler(-90f, 90f, 0f);
            Physics.SyncTransforms();
        }
        else
        {
            pan.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Physics.SyncTransforms();
        }
        if (panRend != null)
        {
            pan.transform.position += Vector3.up * (counterY - panRend.bounds.min.y);
        }
        // Give the pan a thin floor collider at the bottom of the pan so meat drops inside it
        foreach (var c in pan.GetComponents<Collider>()) Object.DestroyImmediate(c);
        GameObject panFloor = new GameObject("PanFloor");
        panFloor.transform.position = new Vector3(panRend != null ? panRend.bounds.center.x : panPos.x, counterY + 0.02f, panRend != null ? panRend.bounds.center.z : panPos.z);
        panFloor.transform.SetParent(pan.transform, true);
        BoxCollider floorCol = panFloor.AddComponent<BoxCollider>();
        floorCol.size = new Vector3(0.45f, 0.04f, 0.45f);

        PanCooking pc = pan.GetComponent<PanCooking>();
        if (pc == null) pc = pan.AddComponent<PanCooking>();
        pc.cookingRadius = 0.85f;

        // 6. Spawn Cutting Board with FoodCutting
        GameObject board = InstantiatePrefabOrPrimitive(BoardPrefabPath, PrimitiveType.Cube, "Sandwich_CuttingBoard", boardPos, root.transform);
        if (board.GetComponent<Collider>() == null) board.AddComponent<BoxCollider>();
        if (board.GetComponent<FoodCutting>() == null) board.AddComponent<FoodCutting>();

        // 7. Spawn EmptyWrap_Prefab (already has WrapAssembly)
        GameObject wrapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EmptyWrapPrefabPath);
        if (wrapPrefab != null)
        {
            GameObject wrap = (GameObject)PrefabUtility.InstantiatePrefab(wrapPrefab, root.transform);
            wrap.name = "EmptyWrap_Station";
            wrap.transform.position = wrapPos + Vector3.up * 0.03f;
            var wa = wrap.GetComponent<WrapAssembly>();
            if (wa != null) wa.absorbRadius = 0.6f;

            GameManagerPro gm = Object.FindAnyObjectByType<GameManagerPro>();
            if (gm != null)
            {
                gm.emptyWrapPrefab = wrapPrefab;
                gm.wrapSpawnPosition = wrap.transform.position;
                EditorUtility.SetDirty(gm);
            }
        }
        else
        {
            Debug.LogWarning("[SandwichSetup] Missing prefab: " + EmptyWrapPrefabPath);
        }

        // 8. Spawn 2 Raw Meats with NO parent (PanCooking checks transform.parent == null)
        GameObject meatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeatPrefabPath);
        if (meatPrefab != null)
        {
            for (int i = 0; i < 2; i++)
            {
                GameObject meat = (GameObject)PrefabUtility.InstantiatePrefab(meatPrefab);
                meat.name = "RawMeat_" + (i + 1);
                meat.transform.position = new Vector3(Mathf.Lerp(minX, maxX, 0.25f + i * 0.07f), counterY + 0.05f, centerZ);
                EnsureXRGrabbable(meat);
            }
        }
        else
        {
            Debug.LogWarning("[SandwichSetup] Missing prefab: " + MeatPrefabPath);
        }

        // 9. Spawn 2 Veggies with NO parent (>0.8m from board & wrap)
        GameObject cube1 = AssetDatabase.LoadAssetAtPath<GameObject>(VeggieCube1Path);
        GameObject cube2 = AssetDatabase.LoadAssetAtPath<GameObject>(VeggieCube2Path);

        SpawnVeggie("Veggie_1", Veg1PrefabPath, cube1, new Vector3(Mathf.Lerp(minX, maxX, 0.68f), counterY + 0.06f, centerZ), null);
        SpawnVeggie("Veggie_2", Veg2PrefabPath, cube2 != null ? cube2 : cube1, new Vector3(Mathf.Lerp(minX, maxX, 0.75f), counterY + 0.06f, centerZ), null);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[SandwichSetup] Fried chicken removed and Sandwich dish placed in vr game.unity!");
        EditorUtility.DisplayDialog("Sandwich Dish Setup Complete",
            "Fried chicken objects removed and your Sandwich/Wrap dish has been placed on the kitchen counter in 'vr game.unity'.\n\nSave/Play to test!",
            "OK");
    }

    static GameObject InstantiatePrefabOrPrimitive(string path, PrimitiveType fallback, string name, Vector3 pos, Transform parent)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject go;
        if (prefab != null)
        {
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }
        else
        {
            go = GameObject.CreatePrimitive(fallback);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(0.45f, 0.05f, 0.45f);
        }
        go.name = name;
        go.transform.position = pos;
        return go;
    }

    static void SpawnVeggie(string name, string prefabPath, GameObject choppedCubePrefab, Vector3 pos, Transform parent)
    {
        GameObject veg = InstantiatePrefabOrPrimitive(prefabPath, PrimitiveType.Sphere, name, pos, parent);
        veg.tag = "food";
        if (veg.GetComponent<Collider>() == null) veg.AddComponent<BoxCollider>();

        FoodItem fi = veg.GetComponent<FoodItem>();
        if (fi == null) fi = veg.AddComponent<FoodItem>();
        fi.choppedVersionPrefab = choppedCubePrefab;
        fi.pieceCount = 5;

        EnsureXRGrabbable(veg);
    }

    static void EnsureXRGrabbable(GameObject go)
    {
        if (go == null) return;
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (go.GetComponent<XRGrabInteractable>() == null)
            go.AddComponent<XRGrabInteractable>();
        if (go.GetComponent<XRFoodItem>() == null)
            go.AddComponent<XRFoodItem>();
    }
}
