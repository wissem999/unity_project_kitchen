using UnityEditor;
using UnityEditor.Build;

namespace StarterAssets
{
    public static class ScriptingDefineUtils
    {
        private static NamedBuildTarget GetActiveNamedBuildTarget()
        {
            BuildTargetGroup buildTargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            if (buildTargetGroup == BuildTargetGroup.Unknown)
                buildTargetGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            return NamedBuildTarget.FromBuildTargetGroup(buildTargetGroup);
        }

        public static bool CheckScriptingDefine(string scriptingDefine)
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(GetActiveNamedBuildTarget());
            return defines.Contains(scriptingDefine);
        }

        public static void SetScriptingDefine(string scriptingDefine)
        {
            NamedBuildTarget target = GetActiveNamedBuildTarget();
            var defines = PlayerSettings.GetScriptingDefineSymbols(target);
            if (!defines.Contains(scriptingDefine))
            {
                defines = string.IsNullOrEmpty(defines) ? scriptingDefine : $"{defines};{scriptingDefine}";
                PlayerSettings.SetScriptingDefineSymbols(target, defines);
            }
        }

        public static void RemoveScriptingDefine(string scriptingDefine)
        {
            NamedBuildTarget target = GetActiveNamedBuildTarget();
            var defines = PlayerSettings.GetScriptingDefineSymbols(target);
            if (defines.Contains(scriptingDefine))
            {
                string newDefines = defines.Replace(scriptingDefine, "");
                PlayerSettings.SetScriptingDefineSymbols(target, newDefines);
            }
        }
    }
}