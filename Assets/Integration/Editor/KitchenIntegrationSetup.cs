#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-time automatic & menu-driven integration setup for the unified 4-project Kitchen VR repo.
/// - Builds BurgerKitchen.unity + prefabs + materials + animations + VR setup if not yet generated.
/// - Upgrades any Built-in Standard materials in Assets/PizzaKitchen/Materials to URP/Lit if needed.
/// - Registers all integrated scenes in EditorBuildSettings in the exact level order.
/// </summary>
public static class KitchenIntegrationSetup
{
    private const string SessionKey = "KitchenIntegrationSetup_AutoRan_v1";

    private const string HubScene = "Assets/Game/Scenes/XR Menu.unity";
    private const string FriedChickenScene = "Assets/Game/Scenes/FriedChicken_VR.unity";
    private const string SandwichScene = "Assets/Game/Scenes/SandwichWrap_VR.unity";
    private const string PizzaXRScene = "Assets/PizzaKitchen/Scenes/Kitchen_XR.unity";
    private const string BurgerScene = "Assets/BurgerKitchen/Scenes/BurgerKitchen.unity";
    private const string PizzaDesktopScene = "Assets/PizzaKitchen/Scenes/Kitchen.unity";
    private const string FriedChickenDesktopScene = "Assets/Game/Scenes/FriedChickenRestaurant.unity";

    private static readonly string[] OrderedScenes =
    {
        HubScene,
        FriedChickenScene,
        SandwichScene,
        PizzaXRScene,
        BurgerScene,
        PizzaDesktopScene,
        FriedChickenDesktopScene
    };

    [InitializeOnLoadMethod]
    private static void AutoSetupOnFirstOpen()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);

            bool needsBurgerBuild = !File.Exists(BurgerScene);
            bool needsBuildSettings = !HasAllCoreScenesInBuildSettings();

            if (needsBurgerBuild || needsBuildSettings)
            {
                SetupAll(silent: true);
            }
        };
    }

    [MenuItem("Kitchen Integration/Setup & Verify All 4 Levels")]
    public static void SetupAllFromMenu()
    {
        SetupAll(silent: false);
    }

    public static void SetupAll(bool silent)
    {
        if (!silent && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // 1. Ensure PizzaKitchen materials use URP shaders (safety check)
        UpgradePizzaMaterialsToURP();

        // 2. Build Sara's BurgerKitchen (materials, prefabs, animations, NavMesh, VR rig) if missing or requested
        if (!File.Exists(BurgerScene) || !silent)
        {
            Debug.Log("[KitchenIntegration] Building Level 4 (BurgerKitchen) + VR Setup...");
            BurgerKitchen.EditorTools.BurgerKitchenBuilder.BuildAllSilent();
            if (File.Exists(BurgerScene))
            {
                EditorSceneManager.OpenScene(BurgerScene, OpenSceneMode.Single);
                BurgerKitchen.EditorTools.VRSetup.Apply();
            }
        }

        // 3. Configure EditorBuildSettings with all 4 levels + Hub
        ConfigureBuildSettings();

        // 4. Open Hub scene so the user can press Play immediately
        if (File.Exists(HubScene))
        {
            EditorSceneManager.OpenScene(HubScene, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[KitchenIntegration] All 4 Kitchen VR levels are configured and ready! Press Play in 'XR Menu' to pick any level.");

        if (!silent)
        {
            EditorUtility.DisplayDialog(
                "Kitchen Integration Ready",
                "All 4 Kitchen VR projects are integrated and added to Build Settings:\n\n" +
                "0. XR Menu (Main Level Select Hub)\n" +
                "1. FriedChicken_VR (Wissem)\n" +
                "2. SandwichWrap_VR (Mahdi)\n" +
                "3. Kitchen_XR (Israa - Pizza)\n" +
                "4. BurgerKitchen (Sara - Burger)\n\n" +
                "Press Play to start! Click 'LEVELS / MENU' (or press M) in any scene to switch levels.",
                "OK"
            );
        }
    }

    private static void ConfigureBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (string path in OrderedScenes)
        {
            if (File.Exists(path))
            {
                list.Add(new EditorBuildSettingsScene(path, true));
            }
            else
            {
                Debug.LogWarning("[KitchenIntegration] Expected scene not found yet: " + path);
            }
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static bool HasAllCoreScenesInBuildSettings()
    {
        var existing = new HashSet<string>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.enabled) existing.Add(s.path);
        }
        return existing.Contains(HubScene)
            && existing.Contains(FriedChickenScene)
            && existing.Contains(SandwichScene)
            && existing.Contains(PizzaXRScene)
            && existing.Contains(BurgerScene);
    }

    private static void UpgradePizzaMaterialsToURP()
    {
        string matDir = "Assets/PizzaKitchen/Materials";
        if (!AssetDatabase.IsValidFolder(matDir)) return;

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (urpLit == null) return;

        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { matDir });
        int upgraded = 0;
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
                upgraded++;
            }
            else if (mat.shader.name == "Unlit/Color" && urpUnlit != null)
            {
                Color c = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.green;
                mat.shader = urpUnlit;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                EditorUtility.SetDirty(mat);
                upgraded++;
            }
        }
        if (upgraded > 0)
        {
            Debug.Log("[KitchenIntegration] Upgraded " + upgraded + " PizzaKitchen materials to URP.");
        }
    }
}
#endif
