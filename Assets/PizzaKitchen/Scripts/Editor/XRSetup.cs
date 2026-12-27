#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Menu : Pizza > Installer XR (Suivi 3)
// Transforme la scene "Kitchen" (bureau) en scene VR sauvegardee sous Assets/Scenes/Kitchen_XR.unity :
// XR Origin + manettes, saisie des ingredients, socket sur l'assiette, bacs, porte et bouton du four,
// teleportation, representation de l'utilisateur, interface en espace monde.
// La scene d'origine (Kitchen.unity) n'est PAS modifiee.
public static class XRSetup
{
    private const string XRScenePath = "Assets/PizzaKitchen/Scenes/Kitchen_XR.unity";

    [MenuItem("Pizza/Installer XR (Suivi 3)")]
    public static void Install()
    {
        // ---------- Verifications ----------
        GameObject gm = GameObject.Find("GameManager");
        GameObject floor = GameObject.Find("Floor");
        GameObject platePoint = GameObject.Find("PlatePoint");
        if (gm == null || floor == null || platePoint == null)
        {
            EditorUtility.DisplayDialog("Pizza XR", "Ouvrez d'abord la scene Assets/Scenes/Kitchen.unity (construite par Pizza > Construire la scene).", "OK");
            return;
        }

        Type xrOriginType = FindType("XROrigin");
        if (xrOriginType == null)
        {
            EditorUtility.DisplayDialog("Pizza XR", "XR Interaction Toolkit semble absent (type XROrigin introuvable). Installez-le dans le Package Manager.", "OK");
            return;
        }

        Transform player = FindOrCreateRoot("_Player");
        Transform ui = FindOrCreateRoot("_UI");
        Transform kitchen = GameObject.Find("Kitchen") != null ? GameObject.Find("Kitchen").transform : null;

        // ---------- 1. XR Origin (avec Camera Offset > Main Camera et les 2 manettes) ----------
        Object existing = Object.FindFirstObjectByType(xrOriginType);
        GameObject rig = null;
        if (existing != null)
        {
            rig = ((Component)existing).gameObject;
        }
        else
        {
            GameObject prefab = FindPrefab(new[] { "XR Origin (XR Rig)", "Complete XR Origin Set Up", "XR Origin Hands (XR Rig)" }, "Starter Assets");
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Pizza XR",
                    "Prefab 'XR Origin (XR Rig)' introuvable. Importez l'exemple 'Starter Assets' (Package Manager > XR Interaction Toolkit > Samples), puis relancez.", "OK");
                return;
            }
            rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.SetParent(player, false);
            rig.transform.position = new Vector3(0f, 0f, -1.6f);   // devant le plan de travail
            rig.transform.rotation = Quaternion.identity;
        }

        // Repere de suivi : sol (Floor) -> la hauteur reelle du joueur est utilisee
        Component originComp = rig.GetComponentInChildren(xrOriginType, true);
        SetEnumProperty(originComp, "RequestedTrackingOriginMode", "Floor");

        if (rig.GetComponent<PlayerMarker>() == null) rig.AddComponent<PlayerMarker>();

        // XR Interaction Manager (cree s'il n'existe pas)
        Type managerType = FindType("XRInteractionManager");
        if (managerType != null && Object.FindFirstObjectByType(managerType) == null)
            new GameObject("XR Interaction Manager", managerType);

        // Simulateur (test sans casque) : a desactiver si vous utilisez un vrai casque
        if (GameObject.Find("XR Device Simulator") == null)
        {
            GameObject sim = FindPrefab(new[] { "XR Device Simulator" }, "XR Interaction Simulator");
            if (sim != null)
            {
                GameObject s = (GameObject)PrefabUtility.InstantiatePrefab(sim);
                s.transform.SetParent(player, false);
            }
            else Debug.LogWarning("Prefab 'XR Device Simulator' introuvable : importez l'exemple 'XR Interaction Simulator'.");
        }

        // ---------- 2. On coupe le chef du mode bureau (sa camera aussi) ----------
        GameObject chef = GameObject.Find("Chef");
        if (chef != null) chef.SetActive(false);

        // ---------- 3. Ingredients : mode VR ----------
        IngredientSpawner spawner = gm.GetComponent<IngredientSpawner>();
        if (spawner != null) { spawner.xrMode = true; EditorUtility.SetDirty(spawner); }

        // ---------- 4. Socket sur l'assiette (ancrage / emboitement) ----------
        if (GameObject.Find("PlateSocket") == null)
        {
            GameObject sk = new GameObject("PlateSocket");
            sk.transform.SetParent(kitchen != null ? kitchen : null, false);
            sk.transform.position = platePoint.transform.position + Vector3.up * 0.05f;
            SphereCollider sc = sk.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.2f;
            sk.AddComponent<PlateSocket>();   // ajoute aussi XR Socket Interactor (RequireComponent)
        }

        // ---------- 5. Bacs d'ingredients (a viser / toucher pour faire apparaitre) ----------
        Material mDough = LoadMat("Dough"), mSauce = LoadMat("Sauce"), mCheese = LoadMat("Cheese"), mMetal = LoadMat("OvenMetal");
        if (GameObject.Find("Bin_Pate") == null)
        {
            MakeBin("Bin_Pate", "PATE", new Vector3(-1.6f, 1.1f, -0.45f), mDough, XRPressable.PressAction.SpawnDough, kitchen);
            MakeBin("Bin_Sauce", "SAUCE", new Vector3(-1.1f, 1.1f, -0.45f), mSauce, XRPressable.PressAction.SpawnSauce, kitchen);
            MakeBin("Bin_Fromage", "FROMAGE", new Vector3(-0.6f, 1.1f, -0.45f), mCheese, XRPressable.PressAction.SpawnCheese, kitchen);
        }

        // ---------- 6. Four : porte interactive + bouton CUIRE ----------
        GameObject door = GameObject.Find("Door");
        if (door != null)
        {
            Collider dc = door.GetComponent<Collider>();
            if (dc != null) dc.isTrigger = false;   // le rayon XR ignore les triggers par defaut
            XRPressable p = door.GetComponent<XRPressable>();
            if (p == null) p = door.AddComponent<XRPressable>();
            p.action = XRPressable.PressAction.ToggleOvenDoor;
        }

        if (GameObject.Find("BakeButton") == null)
        {
            Transform oven = GameObject.Find("Oven") != null ? GameObject.Find("Oven").transform : kitchen;
            GameObject stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "ButtonStand";
            stand.transform.SetParent(oven, false);
            stand.transform.position = new Vector3(6.5f, 0.45f, -5.6f);
            stand.transform.localScale = new Vector3(0.3f, 0.9f, 0.3f);
            if (mMetal != null) stand.GetComponent<MeshRenderer>().sharedMaterial = mMetal;

            Material red = GetOrCreateMat("BakeButton", new Color(0.85f, 0.1f, 0.1f));
            GameObject btn = GameObject.CreatePrimitive(PrimitiveType.Cube);
            btn.name = "BakeButton";
            btn.transform.SetParent(oven, false);
            btn.transform.position = new Vector3(6.5f, 0.96f, -5.6f);
            btn.transform.localScale = new Vector3(0.28f, 0.12f, 0.28f);
            btn.GetComponent<MeshRenderer>().sharedMaterial = red;
            btn.AddComponent<XRPressable>().action = XRPressable.PressAction.Bake;

            MakeLabel("Label_Cuire", "CUIRE", new Vector3(6.5f, 1.25f, -5.6f), new Vector3(0, 180, 0), oven);
        }

        // ---------- 7. Teleportation sur le sol ----------
        AddTeleportation(floor);

        // ---------- 8. Representation de l'utilisateur ----------
        if (Object.FindFirstObjectByType<VRAvatar>() == null)
        {
            GameObject av = new GameObject("VRAvatar");
            av.transform.SetParent(player, false);
            av.AddComponent<VRAvatar>();
        }

        // ---------- 9. Interface en espace monde (un Canvas "ecran" n'existe pas en VR) ----------
        SetupWorldUI(ui);

        // ---------- 10. Sauvegarde dans une NOUVELLE scene ----------
        Folder("Assets/Scenes");
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene, XRScenePath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == XRScenePath)) list.Add(new EditorBuildSettingsScene(XRScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();

        Debug.Log("Pizza XR : installation terminee. Scene : " + XRScenePath);
        EditorUtility.DisplayDialog("Pizza XR",
            "Installation XR terminee !\nScene : Kitchen_XR.unity\n\nSans casque : lancez Play et utilisez le XR Device Simulator (voir le guide).",
            "OK");
    }

    // ----------------------------------------------------------------- UI
    private static void SetupWorldUI(Transform ui)
    {
        GameObject oldCanvas = GameObject.Find("Canvas");
        if (oldCanvas == null) return;

        Text recipe = FindChildText(oldCanvas, "RecipeText");
        Text info = FindChildText(oldCanvas, "InfoText");
        Text hint = FindChildText(oldCanvas, "HintText");

        if (GameObject.Find("VR_HUD") == null && (recipe != null || info != null))
        {
            GameObject hud = MakeWorldCanvas("VR_HUD", new Vector3(0f, 2.65f, 3.0f), Vector3.zero, new Vector2(1200, 300), 0.002f, ui);
            Place(recipe, hud.transform, new Vector2(0, 60), new Vector2(1150, 110), 56);
            Place(info, hud.transform, new Vector2(0, -75), new Vector2(1150, 90), 42);
        }
        if (GameObject.Find("VR_OvenHint") == null && hint != null)
        {
            GameObject oh = MakeWorldCanvas("VR_OvenHint", new Vector3(5f, 2.3f, -5.2f), new Vector3(0, 180, 0), new Vector2(900, 160), 0.002f, ui);
            Place(hint, oh.transform, Vector2.zero, new Vector2(860, 130), 60);
        }

        oldCanvas.SetActive(false);   // le Canvas "ecran" n'est pas visible dans un casque
    }

    private static GameObject MakeWorldCanvas(string name, Vector3 pos, Vector3 euler, Vector2 size, float scale, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(Canvas));
        go.transform.SetParent(parent, false);
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(euler);
        go.transform.localScale = Vector3.one * scale;
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        bg.raycastTarget = false;
        return go;
    }

    private static void Place(Text t, Transform parent, Vector2 pos, Vector2 size, int fontSize)
    {
        if (t == null) return;
        t.transform.SetParent(parent, false);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
    }

    private static Text FindChildText(GameObject canvas, string name)
    {
        Transform t = canvas.transform.Find(name);
        return t != null ? t.GetComponent<Text>() : null;
    }

    // ----------------------------------------------------------------- Objets
    private static void MakeBin(string name, string label, Vector3 pos, Material mat, XRPressable.PressAction action, Transform parent)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        if (parent != null) b.transform.SetParent(parent, false);
        b.transform.position = pos;
        b.transform.localScale = new Vector3(0.35f, 0.2f, 0.3f);
        if (mat != null) b.GetComponent<MeshRenderer>().sharedMaterial = mat;
        b.AddComponent<XRPressable>().action = action;   // ajoute XR Simple Interactable
        MakeLabel("Label_" + label, label, pos + Vector3.up * 0.28f, Vector3.zero, parent);
    }

    private static void MakeLabel(string name, string text, Vector3 pos, Vector3 euler, Transform parent)
    {
        GameObject g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(euler);
        TextMesh tm = g.AddComponent<TextMesh>();
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = f;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = 0.04f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
    }

    private static void AddTeleportation(GameObject floor)
    {
        Type areaType = FindType("TeleportationArea");
        if (areaType == null) { Debug.LogWarning("TeleportationArea introuvable."); return; }
        if (floor.GetComponent(areaType) != null) return;

        Component area = floor.AddComponent(areaType);

        // Couche d'interaction "Teleport" (reglee par Project Validation > Fix All), si elle existe
        try
        {
            Type maskType = FindType("InteractionLayerMask");
            MethodInfo getMask = maskType.GetMethod("GetMask", new[] { typeof(string[]) });
            int mask = (int)getMask.Invoke(null, new object[] { new[] { "Teleport" } });
            if (mask != 0)
            {
                MethodInfo conv = maskType.GetMethods().First(m => m.Name == "op_Implicit"
                    && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(int));
                PropertyInfo prop = areaType.GetProperty("interactionLayers");
                prop.SetValue(area, conv.Invoke(null, new object[] { mask }));
            }
            else Debug.LogWarning("Couche 'Teleport' absente : faites Edit > Project Settings > XR Plug-in Management > Project Validation > Fix All.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couche d'interaction de TeleportationArea non reglee : " + e.Message);
        }
    }

    // ----------------------------------------------------------------- Outils
    private static Type FindType(string name)
    {
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = a.GetTypes(); } catch { continue; }
            foreach (Type t in types) if (t.Name == name && typeof(Component).IsAssignableFrom(t) || t.Name == name && t.IsValueType) return t;
        }
        return null;
    }

    private static void SetEnumProperty(Component c, string prop, string value)
    {
        if (c == null) return;
        try
        {
            PropertyInfo p = c.GetType().GetProperty(prop);
            if (p != null && p.CanWrite) p.SetValue(c, Enum.Parse(p.PropertyType, value));
            EditorUtility.SetDirty(c);
        }
        catch (Exception e) { Debug.LogWarning("Reglage '" + prop + "' impossible : " + e.Message); }
    }

    private static GameObject FindPrefab(string[] names, string preferredPathPart)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        foreach (string n in names)
        {
            string best = null;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(path) != n) continue;
                if (!(path.StartsWith("Assets/Samples") || path.StartsWith("Packages/"))) continue;
                if (best == null || path.Contains(preferredPathPart)) best = path;
            }
            if (best != null) return AssetDatabase.LoadAssetAtPath<GameObject>(best);
        }
        return null;
    }

    private static Transform FindOrCreateRoot(string name)
    {
        GameObject g = GameObject.Find(name);
        if (g == null) g = new GameObject(name);
        return g.transform;
    }

    private static Material LoadMat(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + name + ".mat");
    }

    private static Material GetOrCreateMat(string name, Color c)
    {
        Material m = LoadMat(name);
        if (m != null) return m;
        Folder("Assets/Materials");
        m = new Material(Shader.Find("Standard"));
        m.color = c;
        AssetDatabase.CreateAsset(m, "Assets/Materials/" + name + ".mat");
        return m;
    }

    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace("\\", "/"), Path.GetFileName(path));
    }
}
#endif
