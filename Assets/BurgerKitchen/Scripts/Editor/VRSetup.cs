using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BurgerKitchen.EditorTools
{
    /// <summary>
    /// Menu : Burger Kitchen > VR > Ajouter la VR (XR Interaction Toolkit) à la scène
    ///
    /// Conversion de la scène clavier/souris en scène VR (méthode du chapitre 5) :
    ///  1. prefabs saisissables  -> XR Grab Interactable (+ pont vers Grabbable)
    ///  2. XR Origin (Starter Assets) à la place du joueur FPS, suivi "Floor", simulateur XR
    ///  3. entrées spatiales : caisses, boutons, bouton "recommencer" -> XR Simple Interactable
    ///  4. ancrage : XR Socket Interactor (assiettes sur le comptoir/montage, couteau sur son support)
    ///  5. locomotion : provider Move/Turn/Teleport du XR Origin + collision du corps
    ///  6. représentation : avatar humanoïde (tête, torse, jambes, bras, mains)
    ///  7. HUD en World Space (un Canvas "Screen Space" est invisible dans un casque)
    ///
    /// Les composants XRI sont ajoutés par leur nom (réflexion) : l'outil fonctionne quelle que soit la version 3.x.
    /// </summary>
    public static class VRSetup
    {
        const string Root = "Assets/BurgerKitchen";
        const int PlateBit = 1 << 5;   // couche d'interaction réservée aux assiettes
        const int KnifeBit = 1 << 6;   // couche d'interaction réservée au couteau

        static readonly string[] GrabPrefabs =
        {
            "Bun_Bottom", "Bun_Top", "Patty", "Tomato", "Tomato_Slice", "Chili", "Chili_Slice",
            "Potato", "Fries", "Plate", "Knife"
        };

        [MenuItem("Burger Kitchen/VR/Ajouter la VR (XR Interaction Toolkit) à la scène")]
        public static void Apply()
        {
            Type tGrab = FindType("XRGrabInteractable");
            Type tSimple = FindType("XRSimpleInteractable");
            Type tSocket = FindType("XRSocketInteractor");
            Type tOrigin = FindType("XROrigin");
            if (tGrab == null || tSimple == null || tSocket == null || tOrigin == null)
            {
                EditorUtility.DisplayDialog("VR",
                    "XR Interaction Toolkit est introuvable.\n\nWindow > Package Management > Package Manager > Unity Registry > " +
                    "XR Interaction Toolkit (3.x) > Install, puis dans l'onglet Samples : importer « Starter Assets » et " +
                    "« XR Interaction Simulator ». Relance ensuite ce menu.", "OK");
                return;
            }
            if (UnityEngine.Object.FindAnyObjectByType<GameManager>() == null)
            {
                EditorUtility.DisplayDialog("VR", "Ouvre d'abord la scène BurgerKitchen (Assets/BurgerKitchen/Scenes).", "OK");
                return;
            }

            string rigPath = FindPrefabPath("XR Origin (XR Rig)", "Starter Assets");
            if (rigPath == null)
            {
                EditorUtility.DisplayDialog("VR",
                    "Le prefab « XR Origin (XR Rig) » est introuvable.\nImporte le sample « Starter Assets » de XR Interaction Toolkit " +
                    "(Package Manager > XR Interaction Toolkit > Samples > Import).", "OK");
                return;
            }
            string simPath = FindPrefabPath("XR Interaction Simulator", "Simulator");

            // ---------- 1. Prefabs saisissables ----------
            foreach (string name in GrabPrefabs) ConvertPrefab(name, tGrab);

            // ---------- 2. XR Origin à la place du joueur FPS ----------
            GameObject oldPlayer = GameObject.Find("Player");
            Vector3 startPos = new Vector3(0f, 0f, -2.7f);
            float startYaw = 180f;
            if (oldPlayer != null)
            {
                startPos = oldPlayer.transform.position;
                startYaw = oldPlayer.transform.eulerAngles.y;
                oldPlayer.tag = "Untagged";
                oldPlayer.SetActive(false); // gardé dans la scène : on peut revenir au mode clavier
            }

            GameObject existingRig = GameObject.Find("XR Origin (XR Rig)");
            GameObject rig = existingRig != null
                ? existingRig
                : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(rigPath));
            rig.transform.SetPositionAndRotation(startPos, Quaternion.Euler(0f, startYaw, 0f));
            rig.tag = "Player"; // les clients se tournent vers lui (FindWithTag)

            Camera xrCam = rig.GetComponentInChildren<Camera>(true);
            if (xrCam != null)
            {
                xrCam.gameObject.tag = "MainCamera";
                xrCam.nearClipPlane = 0.05f;
            }

            // Suivi lié au sol (expérience debout) + vitesse de déplacement confortable
            Component origin = rig.GetComponent(tOrigin);
            if (origin != null) SetEnum(origin, "RequestedTrackingOriginMode", "Floor");
            Type tMove = FindType("ContinuousMoveProvider");
            if (tMove != null)
                foreach (Component c in rig.GetComponentsInChildren(tMove, true)) SetMember(c, "moveSpeed", 2f);

            // Gestionnaire d'interactions
            Type tManager = FindType("XRInteractionManager");
            if (tManager != null && UnityEngine.Object.FindAnyObjectByType(tManager) == null)
                new GameObject("XR Interaction Manager").AddComponent(tManager);

            // Simulateur (test sans casque)
            if (simPath != null && GameObject.Find("XR Interaction Simulator") == null)
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(simPath));
            else if (simPath == null)
                Debug.LogWarning("[VR] Prefab « XR Interaction Simulator » introuvable : importe le sample du même nom.");

            // Corps : collisions avec les murs et les meubles
            VRBodyCollision body = rig.GetComponent<VRBodyCollision>();
            if (body == null) body = rig.AddComponent<VRBodyCollision>();
            body.cameraTransform = xrCam != null ? xrCam.transform : null;

            // ---------- 6. Avatar humanoïde ----------
            VRAvatar avatar = rig.GetComponent<VRAvatar>();
            if (avatar == null) avatar = rig.AddComponent<VRAvatar>();
            avatar.head = xrCam != null ? xrCam.transform : null;
            avatar.leftHand = FindController(rig.transform, "left");
            avatar.rightHand = FindController(rig.transform, "right");

            // ---------- 3. Entrées spatiales : objets "utilisables" ----------
            foreach (ItemDispenser d in UnityEngine.Object.FindObjectsByType<ItemDispenser>(FindObjectsSortMode.None))
                MakeSelectable(d.gameObject, tSimple);
            foreach (StationSwitch s in UnityEngine.Object.FindObjectsByType<StationSwitch>(FindObjectsSortMode.None))
                MakeSelectable(s.gameObject, tSimple);
            CreateRestartButton(tSimple);

            // ---------- 4. Ancrage : sockets ----------
            GameObject oldSockets = GameObject.Find("VR_Sockets");
            if (oldSockets != null) UnityEngine.Object.DestroyImmediate(oldSockets); // évite les doublons si on relance
            Transform sockets = new GameObject("VR_Sockets").transform;

            foreach (ServeSpot spot in UnityEngine.Object.FindObjectsByType<ServeSpot>(FindObjectsSortMode.None))
                MakeSocket(sockets, "Socket_" + spot.name, spot.transform.position + new Vector3(0f, 0.016f, 0f), PlateBit, tSocket);
            MakeSocket(sockets, "Socket_Montage", new Vector3(0.8f, 0.926f, -1f), PlateBit, tSocket);
            MakeKnifeRack(sockets, tSocket);

            // ---------- 7. HUD en World Space ----------
            ConvertHud();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[VR] Scène convertie en VR. Appuie sur Play : le simulateur XR remplace le casque (voir README_VR).");
        }

        // =====================================================================
        // 1. PREFABS
        // =====================================================================
        static void ConvertPrefab(string prefabName, Type tGrab)
        {
            string path = Root + "/Prefabs/" + prefabName + ".prefab";
            if (!File.Exists(path)) return;

            GameObject go = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (go.GetComponent<Grabbable>() == null) return;

                Component grab = go.GetComponent(tGrab);
                if (grab == null) grab = go.AddComponent(tGrab);
                if (go.GetComponent<VRGrabBridge>() == null) go.AddComponent<VRGrabBridge>();

                if (prefabName == "Plate")
                {
                    SetLayers(grab, 1 | PlateBit); // main (Default) + socket d'assiette
                    // La grande zone "trigger" de l'assiette ne doit pas servir à la saisie : seul le collider solide compte.
                    PropertyInfo colliders = tGrab.GetProperty("colliders");
                    BoxCollider solid = go.GetComponents<BoxCollider>().FirstOrDefault(b => !b.isTrigger);
                    if (colliders != null && solid != null)
                    {
                        List<Collider> list = colliders.GetValue(grab, null) as List<Collider>;
                        if (list != null) { list.Clear(); list.Add(solid); }
                    }
                }
                else if (prefabName == "Knife")
                {
                    SetLayers(grab, 1 | KnifeBit);
                    Transform tip = go.transform.Find("Tip");
                    if (tip == null)
                    {
                        GameObject t = new GameObject("Tip");
                        t.transform.SetParent(go.transform, false);
                        t.transform.localPosition = new Vector3(0f, 0f, 0.165f); // bout de la lame
                        tip = t.transform;
                    }
                    KnifeCutter cutter = go.GetComponent<KnifeCutter>();
                    if (cutter == null) cutter = go.AddComponent<KnifeCutter>();
                    cutter.tip = tip;
                }

                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(go);
            }
        }

        // =====================================================================
        // 3. ENTRÉES SPATIALES
        // =====================================================================
        static void MakeSelectable(GameObject go, Type tSimple)
        {
            if (go.GetComponent(tSimple) == null) go.AddComponent(tSimple);
            if (go.GetComponent<VRActionProxy>() == null) go.AddComponent<VRActionProxy>();
            EditorUtility.SetDirty(go);
        }

        static void CreateRestartButton(Type tSimple)
        {
            if (UnityEngine.Object.FindAnyObjectByType<RestartButton>() != null) return;

            GameObject btn = GameObject.CreatePrimitive(PrimitiveType.Cube); // garde son BoxCollider
            btn.name = "RestartButton";
            btn.transform.position = new Vector3(1.15f, 0.93f, -0.65f);
            btn.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
            btn.GetComponent<Renderer>().sharedMaterial = BurgerKitchenBuilder.Mat("RestartButton", "#d9302c", 0.5f);
            btn.AddComponent<RestartButton>();
            MakeSelectable(btn, tSimple);
            BurgerKitchenBuilder.Label(btn.transform.parent, "Recommencer", new Vector3(1.15f, 1.3f, -0.65f), new Vector3(0f, 180f, 0f), 380f);
        }

        // =====================================================================
        // 4. ANCRAGE (XR Socket Interactor)
        // =====================================================================
        static void MakeSocket(Transform parent, string name, Vector3 position, int layerBit, Type tSocket)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.12f;

            Component socket = go.AddComponent(tSocket);
            SetLayers(socket, layerBit);                       // n'accepte que les objets de la bonne couche
            SetMember(socket, "showInteractableHoverMeshes", false);
        }

        static void MakeKnifeRack(Transform parent, Type tSocket)
        {
            GameObject rack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rack.name = "KnifeRack";
            UnityEngine.Object.DestroyImmediate(rack.GetComponent<Collider>());
            rack.transform.position = new Vector3(0.1f, 0.908f, -1f);
            rack.transform.localScale = new Vector3(0.34f, 0.012f, 0.07f);
            rack.GetComponent<Renderer>().sharedMaterial = BurgerKitchenBuilder.Mat("Rack", "#7a7f86", 0.6f);
            rack.transform.SetParent(parent, true);

            MakeSocket(parent, "Socket_Couteau", new Vector3(0.1f, 0.93f, -1f), KnifeBit, tSocket);
        }

        // =====================================================================
        // 7. HUD EN WORLD SPACE
        // =====================================================================
        static void ConvertHud()
        {
            HUDController hud = UnityEngine.Object.FindAnyObjectByType<HUDController>();
            if (hud == null) return;
            Canvas canvas = hud.GetComponent<Canvas>();

            canvas.renderMode = RenderMode.WorldSpace;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) UnityEngine.Object.DestroyImmediate(scaler);

            // Tableau d'affichage fixé sur le mur du fond, au-dessus des caisses, face à la zone de départ.
            RectTransform rt = canvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1920f, 1080f);
            rt.position = new Vector3(0f, 2.3f, -4.85f);
            rt.rotation = Quaternion.Euler(0f, 180f, 0f);
            rt.localScale = Vector3.one * 0.0012f;

            // Éléments propres au clavier / à la souris : inutiles en VR
            if (hud.promptText != null) hud.promptText.gameObject.SetActive(false);
            if (hud.heldText != null) hud.heldText.gameObject.SetActive(false);
            Transform cross = canvas.transform.Find("Crosshair");
            if (cross != null) cross.gameObject.SetActive(false);

            Transform help = canvas.transform.Find("Help");
            if (help != null)
            {
                Text t = help.GetComponent<Text>();
                if (t != null)
                    t.text = "Grip : saisir / utiliser   Joystick gauche : marcher   Joystick droit : tourner\n" +
                             "Couper : coup de couteau de haut en bas sur la planche\n" +
                             "Bouton rouge sur l'îlot : recommencer";
            }
        }

        // =====================================================================
        // OUTILS (réflexion : indépendant de la version exacte de XRI)
        // =====================================================================
        static Type FindType(string name)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!asm.GetName().Name.StartsWith("Unity.XR")) continue;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                foreach (Type t in types) if (t.Name == name) return t;
            }
            return null;
        }

        static string FindPrefabPath(string prefabName, string pathHint)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == prefabName && p.Contains(pathHint)) return p;
            }
            return null;
        }

        static Transform FindController(Transform rig, string side)
        {
            Transform best = null;
            foreach (Transform t in rig.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (!n.Contains(side)) continue;
                if (n == side + " controller" || n == side + " hand") return t;
                if ((n.Contains("controller") || n.Contains("hand")) &&
                    !n.Contains("interactor") && !n.Contains("visual") && !n.Contains("model") &&
                    (best == null || t.name.Length < best.name.Length))
                    best = t;
            }
            return best;
        }

        static bool SetMember(object target, string name, object value)
        {
            Type t = target.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite && p.PropertyType.IsInstanceOfType(value)) { p.SetValue(target, value, null); return true; }
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f != null && f.FieldType.IsInstanceOfType(value)) { f.SetValue(target, value); return true; }
            Debug.LogWarning("[VR] Réglage « " + name + " » introuvable sur " + t.Name + " (version de XRI différente ?).");
            return false;
        }

        static bool SetEnum(object target, string name, string valueName)
        {
            PropertyInfo p = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || !p.CanWrite || !p.PropertyType.IsEnum) return false;
            p.SetValue(target, Enum.Parse(p.PropertyType, valueName), null);
            return true;
        }

        // Couches d'interaction : un interactor et un interactable ne se voient que si leurs masques se recoupent.
        static void SetLayers(Component c, int bits)
        {
            PropertyInfo prop = c.GetType().GetProperty("interactionLayers");
            if (prop == null) { Debug.LogWarning("[VR] 'interactionLayers' introuvable sur " + c.GetType().Name); return; }

            object mask = Activator.CreateInstance(prop.PropertyType);
            PropertyInfo value = prop.PropertyType.GetProperty("value");
            if (value != null && value.CanWrite) value.SetValue(mask, bits, null);
            else
            {
                FieldInfo bitsField = prop.PropertyType.GetField("m_Bits", BindingFlags.NonPublic | BindingFlags.Instance);
                if (bitsField == null) return;
                bitsField.SetValue(mask, bitsField.FieldType == typeof(uint) ? (object)(uint)bits : bits);
            }
            prop.SetValue(c, mask, null);
        }
    }
}
