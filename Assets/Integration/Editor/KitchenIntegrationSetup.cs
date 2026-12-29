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
    private const string SessionKey = "KitchenIntegrationSetup_AutoRan_v2";

    [InitializeOnLoadMethod]
    private static void AutoSetupOnFirstOpen()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);

            bool needsPizzaBuild = !File.Exists(UnifiedKitchenSceneBuilder.PizzaUnifiedScenePath);
            bool needsBurgerBuild = !File.Exists(UnifiedKitchenSceneBuilder.BurgerUnifiedScenePath);
            bool needsBuildSettings = !HasAllUnifiedScenesInBuildSettings();

            if (needsPizzaBuild || needsBurgerBuild || needsBuildSettings)
            {
                UnifiedKitchenSceneBuilder.BuildAllUnifiedKitchens(silent: true);
            }
        };
    }

    [MenuItem("Kitchen Integration/Setup & Verify All 4 Levels")]
    public static void SetupAllFromMenu()
    {
        UnifiedKitchenSceneBuilder.BuildAllFromMenu();
    }

    private static bool HasAllUnifiedScenesInBuildSettings()
    {
        var existing = new HashSet<string>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.enabled) existing.Add(s.path);
        }
        return existing.Contains(UnifiedKitchenSceneBuilder.HubScenePath)
            && existing.Contains(UnifiedKitchenSceneBuilder.FriedChickenScenePath)
            && existing.Contains(UnifiedKitchenSceneBuilder.SandwichScenePath)
            && existing.Contains(UnifiedKitchenSceneBuilder.PizzaUnifiedScenePath)
            && existing.Contains(UnifiedKitchenSceneBuilder.BurgerUnifiedScenePath);
    }
}
#endif
