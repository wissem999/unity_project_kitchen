using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BurgerKitchen.EditorTools
{
    /// <summary>
    /// Menu : Burger Kitchen > Ajouter l'animation des clients (Animator)
    /// Crée 3 clips (Idle / Walk / Eat), un Animator Controller (paramètres Speed et IsEating,
    /// transitions) et l'assigne au prefab Customer. Aucune scène n'a besoin d'être reconstruite.
    /// </summary>
    public static class CustomerAnimationSetup
    {
        const string Root = "Assets/BurgerKitchen";
        const string PrefabPath = Root + "/Prefabs/Customer.prefab";

        // Éléments animés du client (chemins relatifs à la racine du prefab) et leur position de repos.
        static readonly string[] Paths = { "Body", "EyeL", "EyeR" };
        static readonly Vector3[] BasePos =
        {
            new Vector3(0f, 0.9f, 0f), new Vector3(-0.1f, 1.45f, 0.24f), new Vector3(0.1f, 1.45f, 0.24f)
        };
        static readonly Vector3 BodyScale = new Vector3(0.55f, 0.9f, 0.55f);

        [MenuItem("Burger Kitchen/Ajouter l'animation des clients (Animator)")]
        public static void Apply()
        {
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefabAsset == null)
            {
                Debug.LogError("[BurgerKitchen] Prefab introuvable : " + PrefabPath + " (lance d'abord la construction de la cuisine).");
                return;
            }

            EnsureFolder(Root + "/Animations");
            string clipsDir = Root + "/Animations/";
            string controllerPath = clipsDir + "Customer.controller";

            AssetDatabase.DeleteAsset(controllerPath);
            AssetDatabase.DeleteAsset(clipsDir + "Customer_Idle.anim");
            AssetDatabase.DeleteAsset(clipsDir + "Customer_Walk.anim");
            AssetDatabase.DeleteAsset(clipsDir + "Customer_Eat.anim");

            // ---------- Clips ----------
            AnimationClip idle = MakeClip("Customer_Idle", 2.0f, 0f, 0.015f);   // respiration lente
            AnimationClip walk = MakeClip("Customer_Walk", 0.6f, 0.06f, 0f);    // rebond de marche
            AnimationClip eat = MakeClip("Customer_Eat", 0.5f, -0.04f, -0.04f); // mastication
            AssetDatabase.CreateAsset(idle, clipsDir + "Customer_Idle.anim");
            AssetDatabase.CreateAsset(walk, clipsDir + "Customer_Walk.anim");
            AssetDatabase.CreateAsset(eat, clipsDir + "Customer_Eat.anim");

            // ---------- Animator Controller ----------
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsEating", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState sIdle = sm.AddState("Idle");
            AnimatorState sWalk = sm.AddState("Walk");
            AnimatorState sEat = sm.AddState("Eat");
            sIdle.motion = idle;
            sWalk.motion = walk;
            sEat.motion = eat;
            sm.defaultState = sIdle;

            AnimatorStateTransition t = sIdle.AddTransition(sWalk);
            t.hasExitTime = false;
            t.duration = 0.1f;
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = sWalk.AddTransition(sIdle);
            t.hasExitTime = false;
            t.duration = 0.1f;
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = sm.AddAnyStateTransition(sEat);
            t.hasExitTime = false;
            t.duration = 0.1f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "IsEating");

            t = sEat.AddTransition(sIdle);
            t.hasExitTime = false;
            t.duration = 0.1f;
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsEating");

            EditorUtility.SetDirty(controller);

            // ---------- Prefab Customer : ajout de l'Animator ----------
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            Animator anim = root.GetComponent<Animator>();
            if (anim == null) anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            Customer customer = root.GetComponent<Customer>();
            if (customer != null) customer.animator = anim;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BurgerKitchen] Animation des clients ajoutée (Animator : Idle / Walk / Eat).");
        }

        // Clip en boucle : les 3 éléments (corps + yeux) montent/descendent de yAmp, le corps change d'échelle en Y.
        static AnimationClip MakeClip(string name, float length, float yAmp, float scaleYDelta)
        {
            AnimationClip clip = new AnimationClip();
            clip.name = name;
            clip.frameRate = 30f;

            for (int i = 0; i < Paths.Length; i++)
            {
                Vector3 b = BasePos[i];
                clip.SetCurve(Paths[i], typeof(Transform), "localPosition.x", Constant(b.x, length));
                clip.SetCurve(Paths[i], typeof(Transform), "localPosition.y", Bounce(b.y, yAmp, length));
                clip.SetCurve(Paths[i], typeof(Transform), "localPosition.z", Constant(b.z, length));
            }

            clip.SetCurve("Body", typeof(Transform), "localScale.x", Constant(BodyScale.x, length));
            clip.SetCurve("Body", typeof(Transform), "localScale.y", Bounce(BodyScale.y, scaleYDelta, length));
            clip.SetCurve("Body", typeof(Transform), "localScale.z", Constant(BodyScale.z, length));

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        static AnimationCurve Constant(float value, float length)
        {
            return new AnimationCurve(new Keyframe(0f, value), new Keyframe(length, value));
        }

        static AnimationCurve Bounce(float baseValue, float amplitude, float length)
        {
            return new AnimationCurve(
                new Keyframe(0f, baseValue),
                new Keyframe(length * 0.5f, baseValue + amplitude),
                new Keyframe(length, baseValue));
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
