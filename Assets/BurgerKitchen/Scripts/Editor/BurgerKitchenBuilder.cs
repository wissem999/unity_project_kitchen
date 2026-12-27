using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace BurgerKitchen.EditorTools
{
    /// <summary>
    /// Menu : Burger Kitchen > Construire la cuisine complète
    /// Génère : matériaux, prefabs (ingrédients / ustensiles / client en primitives Unity), scène complète,
    /// HUD, joueur, NavMesh. Tout est en objets primitifs = placeholders pour l'étape 1.
    /// </summary>
    public static class BurgerKitchenBuilder
    {
        const string Root = "Assets/BurgerKitchen";
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static Font font;

        class Prefabs
        {
            public GameObject bunBottom, bunTop, patty, tomato, tomatoSlice, chili, chiliSlice, potato, fries, plate, knife, customer;
        }

        // =====================================================================
        // POINT D'ENTRÉE
        // =====================================================================
        [MenuItem("Burger Kitchen/Construire la cuisine complète (prefabs + scène)")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAllSilent();
        }

        public static void BuildAllSilent()
        {
            EnsureFolder(Root + "/Materials");
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(Root + "/Scenes");

            Mats.Clear();
            font = GetFont();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera oldCam = Camera.main;
            if (oldCam != null) UnityEngine.Object.DestroyImmediate(oldCam.gameObject);

            Prefabs p = CreatePrefabs();
            CustomerAnimationSetup.Apply(); // Animator des clients (AA2.C6)
            p.customer = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Customer.prefab");
            BuildScene(p);

            string path = Root + "/Scenes/BurgerKitchen.unity";
            EditorSceneManager.SaveScene(scene, path);
            BakeNavMesh();
            EditorSceneManager.SaveScene(scene, path);
            AddToBuildSettings(path);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BurgerKitchen] Cuisine générée : " + path + "  -> appuie sur Play !");
        }

        // =====================================================================
        // OUTILS
        // =====================================================================
        static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Font GetFont()
        {
#if UNITY_2022_2_OR_NEWER
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
        }

        static Shader PickShader()
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultMaterial != null) return rp.defaultMaterial.shader; // URP / HDRP : Lit
            Shader s = Shader.Find("Standard");
            return s != null ? s : Shader.Find("Sprites/Default");
        }

        internal static Material Mat(string key, string hex, float smoothness = 0.25f)
        {
            Material m;
            if (Mats.TryGetValue(key, out m) && m != null) return m;

            string path = Root + "/Materials/M_" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(PickShader());
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = Hex(hex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(m);
            Mats[key] = m;
            return m;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            return go;
        }

        // Bloc (cube) avec collider, utilisé pour les meubles et les murs.
        static GameObject Block(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            return Prim(PrimitiveType.Cube, name, parent, pos, scale, mat, true);
        }

        static BoxCollider AddBox(GameObject go, Vector3 size, Vector3 center, bool trigger = false)
        {
            BoxCollider b = go.AddComponent<BoxCollider>();
            b.size = size;
            b.center = center;
            b.isTrigger = trigger;
            return b;
        }

        static GameObject SavePrefab(GameObject go, string name)
        {
            string path = Root + "/Prefabs/" + name + ".prefab";
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return asset;
        }

        // Racine d'un objet prenable : Rigidbody + BoxCollider + Grabbable.
        static GameObject ItemRoot(string name, string display, Vector3 colliderSize, float mass = 0.15f)
        {
            GameObject go = new GameObject(name);
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            AddBox(go, colliderSize, Vector3.zero);
            Grabbable g = go.AddComponent<Grabbable>();
            g.displayName = display;
            return go;
        }

        static Ingredient AddIngredient(GameObject go, IngredientType type, float height)
        {
            Ingredient ing = go.AddComponent<Ingredient>();
            ing.type = type;
            ing.height = height;
            return ing;
        }

        static Cookable AddCookable(GameObject go, CookStation station, float cook, float burn, Renderer[] rends, Material raw, Material cooked, Material burnt)
        {
            Cookable c = go.AddComponent<Cookable>();
            c.station = station;
            c.timeToCook = cook;
            c.timeToBurn = burn;
            c.renderers = rends;
            c.rawMat = raw;
            c.cookedMat = cooked;
            c.burntMat = burnt;
            return c;
        }

        // =====================================================================
        // PREFABS (ingrédients, ustensiles, client)
        // =====================================================================
        static Prefabs CreatePrefabs()
        {
            Prefabs p = new Prefabs();
            p.bunBottom = MakeBunBottom();
            p.bunTop = MakeBunTop();
            p.patty = MakePatty();
            p.tomatoSlice = MakeTomatoSlice();
            p.tomato = MakeTomato(p.tomatoSlice);
            p.chiliSlice = MakeChiliSlice();
            p.chili = MakeChili(p.chiliSlice);
            p.fries = MakeFries();
            p.potato = MakePotato(p.fries);
            p.plate = MakePlate();
            p.knife = MakeKnife();
            p.customer = MakeCustomer();
            return p;
        }

        static GameObject MakeBunBottom()
        {
            GameObject go = ItemRoot("Bun_Bottom", "Pain (bas)", new Vector3(0.12f, 0.035f, 0.12f));
            Prim(PrimitiveType.Sphere, "Body", go.transform, Vector3.zero, new Vector3(0.12f, 0.035f, 0.12f), Mat("Bun", "#d9a05b", 0.35f));
            AddIngredient(go, IngredientType.BunBottom, 0.035f);
            return SavePrefab(go, "Bun_Bottom");
        }

        static GameObject MakeBunTop()
        {
            GameObject go = ItemRoot("Bun_Top", "Pain (haut)", new Vector3(0.125f, 0.06f, 0.125f));
            Prim(PrimitiveType.Sphere, "Dome", go.transform, Vector3.zero, new Vector3(0.125f, 0.06f, 0.125f), Mat("Bun", "#d9a05b", 0.35f));
            Material sesame = Mat("Sesame", "#f6ecd2");
            Vector3[] seeds = {
                new Vector3(0f, 0.029f, 0f), new Vector3(0.025f, 0.026f, 0.012f), new Vector3(-0.025f, 0.026f, -0.012f),
                new Vector3(0.012f, 0.026f, -0.028f), new Vector3(-0.018f, 0.026f, 0.026f)
            };
            for (int i = 0; i < seeds.Length; i++)
                Prim(PrimitiveType.Sphere, "Seed" + i, go.transform, seeds[i], new Vector3(0.014f, 0.007f, 0.009f), sesame);
            AddIngredient(go, IngredientType.BunTop, 0.06f);
            return SavePrefab(go, "Bun_Top");
        }

        static GameObject MakePatty()
        {
            GameObject go = ItemRoot("Patty", "Steak haché", new Vector3(0.11f, 0.025f, 0.11f), 0.2f);
            Material raw = Mat("Patty_Raw", "#c2605f");
            GameObject body = Prim(PrimitiveType.Cylinder, "Body", go.transform, Vector3.zero, new Vector3(0.11f, 0.0125f, 0.11f), raw);
            AddIngredient(go, IngredientType.Patty, 0.025f);
            AddCookable(go, CookStation.Pan, 10f, 22f, new[] { body.GetComponent<Renderer>() }, raw, Mat("Patty_Cooked", "#6b3f26"), Mat("Patty_Burnt", "#151210"));
            return SavePrefab(go, "Patty");
        }

        static GameObject MakeTomatoSlice()
        {
            GameObject go = ItemRoot("Tomato_Slice", "Rondelle de tomate", new Vector3(0.07f, 0.01f, 0.07f), 0.03f);
            Prim(PrimitiveType.Cylinder, "Skin", go.transform, Vector3.zero, new Vector3(0.07f, 0.005f, 0.07f), Mat("Tomato_Skin", "#c4281c"));
            Prim(PrimitiveType.Cylinder, "Flesh", go.transform, new Vector3(0f, 0.0008f, 0f), new Vector3(0.06f, 0.0052f, 0.06f), Mat("Tomato_Flesh", "#e8503a"));
            AddIngredient(go, IngredientType.TomatoSlice, 0.01f);
            return SavePrefab(go, "Tomato_Slice");
        }

        static GameObject MakeTomato(GameObject slicePrefab)
        {
            GameObject go = ItemRoot("Tomato", "Tomate", new Vector3(0.08f, 0.07f, 0.08f), 0.15f);
            Prim(PrimitiveType.Sphere, "Body", go.transform, Vector3.zero, new Vector3(0.08f, 0.07f, 0.08f), Mat("Tomato_Skin", "#c4281c"));
            Prim(PrimitiveType.Sphere, "Stem", go.transform, new Vector3(0f, 0.034f, 0f), new Vector3(0.03f, 0.012f, 0.03f), Mat("Leaf", "#3f8a3a"));
            AddIngredient(go, IngredientType.Tomato, 0.07f);
            Sliceable s = go.AddComponent<Sliceable>();
            s.slicePrefab = slicePrefab;
            s.sliceCount = 4;
            s.chopsRequired = 3;
            return SavePrefab(go, "Tomato");
        }

        static GameObject MakeChiliSlice()
        {
            GameObject go = ItemRoot("Chili_Slice", "Rondelle de piment", new Vector3(0.025f, 0.006f, 0.025f), 0.01f);
            Prim(PrimitiveType.Cylinder, "Ring", go.transform, Vector3.zero, new Vector3(0.025f, 0.003f, 0.025f), Mat("Chili_Red", "#d11a1a"));
            Prim(PrimitiveType.Cylinder, "Core", go.transform, new Vector3(0f, 0.0004f, 0f), new Vector3(0.012f, 0.0032f, 0.012f), Mat("Chili_Seed", "#f1e6a0"));
            AddIngredient(go, IngredientType.ChiliSlice, 0.006f);
            return SavePrefab(go, "Chili_Slice");
        }

        static GameObject MakeChili(GameObject slicePrefab)
        {
            GameObject go = ItemRoot("Chili", "Piment", new Vector3(0.11f, 0.03f, 0.03f), 0.05f);
            GameObject body = Prim(PrimitiveType.Capsule, "Body", go.transform, Vector3.zero, new Vector3(0.028f, 0.05f, 0.028f), Mat("Chili_Red", "#d11a1a"));
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Prim(PrimitiveType.Sphere, "Stem", go.transform, new Vector3(-0.055f, 0f, 0f), new Vector3(0.02f, 0.02f, 0.02f), Mat("Leaf", "#3f8a3a"));
            AddIngredient(go, IngredientType.Chili, 0.03f);
            Sliceable s = go.AddComponent<Sliceable>();
            s.slicePrefab = slicePrefab;
            s.sliceCount = 5;
            s.chopsRequired = 3;
            s.spread = 0.02f;
            return SavePrefab(go, "Chili");
        }

        static GameObject MakeFries()
        {
            GameObject go = ItemRoot("Fries", "Frites", new Vector3(0.07f, 0.03f, 0.09f), 0.15f);
            Material raw = Mat("Fries_Raw", "#e9dca0");
            List<Renderer> rends = new List<Renderer>();
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = (i - 2) * 0.013f;
                    float y = (row - 0.5f) * 0.013f + (i % 2) * 0.002f;
                    GameObject stick = Prim(PrimitiveType.Cube, "Stick" + row + "_" + i, go.transform, new Vector3(x, y, 0f), new Vector3(0.011f, 0.011f, 0.085f), raw);
                    stick.transform.localRotation = Quaternion.Euler(0f, (i - 2) * 3f, 0f);
                    rends.Add(stick.GetComponent<Renderer>());
                }
            }
            AddIngredient(go, IngredientType.Fries, 0.03f);
            AddCookable(go, CookStation.Fryer, 8f, 20f, rends.ToArray(), raw, Mat("Fries_Cooked", "#e0a526"), Mat("Fries_Burnt", "#3a2410"));
            return SavePrefab(go, "Fries");
        }

        static GameObject MakePotato(GameObject friesPrefab)
        {
            GameObject go = ItemRoot("Potato", "Pomme de terre", new Vector3(0.09f, 0.06f, 0.07f), 0.2f);
            Prim(PrimitiveType.Sphere, "Body", go.transform, Vector3.zero, new Vector3(0.09f, 0.06f, 0.07f), Mat("Potato", "#b58a54", 0.1f));
            AddIngredient(go, IngredientType.Potato, 0.06f);
            Sliceable s = go.AddComponent<Sliceable>();
            s.slicePrefab = friesPrefab;
            s.sliceCount = 1;       // une portion de frites (crues) à mettre dans la friteuse
            s.chopsRequired = 4;
            return SavePrefab(go, "Potato");
        }

        static GameObject MakePlate()
        {
            GameObject go = ItemRoot("Plate", "Assiette", new Vector3(0.3f, 0.02f, 0.3f), 0.3f);
            Prim(PrimitiveType.Cylinder, "Disc", go.transform, Vector3.zero, new Vector3(0.3f, 0.01f, 0.3f), Mat("Plate", "#f4f4f2", 0.6f));
            Prim(PrimitiveType.Cylinder, "Rim", go.transform, new Vector3(0f, 0.0105f, 0f), new Vector3(0.22f, 0.002f, 0.22f), Mat("PlateInner", "#e3e6ea", 0.6f));

            // Zone de dépôt (trigger, au-dessus de l'assiette)
            BoxCollider zone = AddBox(go, new Vector3(0.3f, 0.35f, 0.3f), new Vector3(0f, 0.2f, 0f), true);

            GameObject stack = new GameObject("StackRoot");
            stack.transform.SetParent(go.transform, false);
            stack.transform.localPosition = new Vector3(-0.045f, 0.012f, 0f);
            GameObject fries = new GameObject("FriesAnchor");
            fries.transform.SetParent(go.transform, false);
            fries.transform.localPosition = new Vector3(0.095f, 0.012f, 0f);

            Plate plate = go.AddComponent<Plate>();
            plate.zone = zone;
            plate.stackRoot = stack.transform;
            plate.friesAnchor = fries.transform;
            return SavePrefab(go, "Plate");
        }

        static GameObject MakeKnife()
        {
            GameObject go = ItemRoot("Knife", "Couteau", new Vector3(0.03f, 0.03f, 0.3f), 0.15f);
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            Prim(PrimitiveType.Cube, "Blade", visual.transform, new Vector3(0f, 0f, 0.08f), new Vector3(0.008f, 0.04f, 0.17f), Mat("Steel", "#c9ced3", 0.8f));
            Prim(PrimitiveType.Cube, "Handle", visual.transform, new Vector3(0f, 0.005f, -0.09f), new Vector3(0.018f, 0.025f, 0.11f), Mat("KnifeHandle", "#2a2a2e"));
            Knife k = go.AddComponent<Knife>();
            k.visual = visual.transform;
            Grabbable g = go.GetComponent<Grabbable>();
            g.holdLocalEuler = new Vector3(15f, 0f, 0f);
            return SavePrefab(go, "Knife");
        }

        static GameObject MakeCustomer()
        {
            GameObject root = new GameObject("Customer");
            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.speed = 1.9f;
            agent.acceleration = 7f;
            agent.angularSpeed = 240f;
            agent.stoppingDistance = 0.1f;

            Material waiting = Mat("Customer_Waiting", "#4f86c6");
            GameObject body = Prim(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.9f, 0.55f), waiting);
            Material eye = Mat("Eye", "#fafafa");
            Prim(PrimitiveType.Sphere, "EyeL", root.transform, new Vector3(-0.1f, 1.45f, 0.24f), Vector3.one * 0.09f, eye);
            Prim(PrimitiveType.Sphere, "EyeR", root.transform, new Vector3(0.1f, 1.45f, 0.24f), Vector3.one * 0.09f, eye);

            // ----- Bulle de commande (Canvas World Space) -----
            GameObject bubble = new GameObject("Bubble");
            bubble.transform.SetParent(root.transform, false);
            Canvas canvas = bubble.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform brt = bubble.GetComponent<RectTransform>();
            brt.sizeDelta = new Vector2(480f, 200f);
            brt.localPosition = new Vector3(0f, 2.45f, 0f);
            brt.localScale = Vector3.one * 0.0035f;
            bubble.AddComponent<WorldBillboard>();

            Image bg = NewImage(bubble.transform, "Background", new Color(0.05f, 0.05f, 0.08f, 0.8f));
            Stretch(bg.rectTransform);

            Text txt = NewText(bubble.transform, "OrderText", "", 38, TextAnchor.MiddleCenter, Color.white);
            SetRect(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(450f, 150f));

            Image bar = NewImage(bubble.transform, "PatienceBar", Color.green);
            SetRect(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-225f, -80f), new Vector2(450f, 16f));

            Customer c = root.AddComponent<Customer>();
            c.orderText = txt;
            c.patienceBar = bar.rectTransform;
            c.patienceBarImage = bar;
            c.bubble = bubble;
            c.bodyRenderer = body.GetComponent<Renderer>();
            c.happyMat = Mat("Customer_Happy", "#4caf50");
            c.angryMat = Mat("Customer_Angry", "#d9534f");
            return SavePrefab(root, "Customer");
        }

        // =====================================================================
        // UI helpers
        // =====================================================================
        static Image NewImage(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text NewText(Transform parent, string name, string content, int size, TextAnchor anchor, Color color, bool outline = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                Outline o = go.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.9f);
                o.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // Étiquette 3D (Canvas World Space) au-dessus des caisses / postes.
        internal static void Label(Transform parent, string text, Vector3 worldPos, Vector3 euler, float widthPx = 420f)
        {
            if (font == null) font = GetFont();
            GameObject go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(widthPx, 90f);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = Vector3.one * 0.0022f;

            Image bg = NewImage(go.transform, "Bg", new Color(0.08f, 0.08f, 0.1f, 0.75f));
            Stretch(bg.rectTransform);
            Text t = NewText(go.transform, "Text", text, 46, TextAnchor.MiddleCenter, Color.white, false);
            Stretch(t.rectTransform);
        }

        // =====================================================================
        // SCÈNE
        // =====================================================================
        static void BuildScene(Prefabs P)
        {
            Material floorM = Mat("Floor", "#8f949a", 0.15f);
            Material wallM = Mat("Wall", "#e6e0d4", 0.05f);
            Material counterM = Mat("Counter", "#9a7b5a", 0.2f);
            Material steelM = Mat("Steel", "#c9ced3", 0.8f);
            Material woodM = Mat("Wood", "#c89a62", 0.2f);
            Material darkM = Mat("StoveBody", "#2b2d31", 0.4f);
            Material lampOff = Mat("Lamp_Off", "#5a1a1a");
            Material lampOn = Mat("Lamp_On", "#ffb020", 0.9f);

            // ---------- Environnement ----------
            Transform env = new GameObject("Environment").transform;
            Block("Floor", env, new Vector3(0f, -0.05f, 1.5f), new Vector3(14f, 0.1f, 13f), floorM);
            Block("Wall_Back", env, new Vector3(0f, 1.5f, -5.1f), new Vector3(14.4f, 3f, 0.2f), wallM);
            Block("Wall_Front", env, new Vector3(0f, 1.5f, 8.1f), new Vector3(14.4f, 3f, 0.2f), wallM);
            Block("Wall_Left", env, new Vector3(-7.1f, 1.5f, 1.5f), new Vector3(0.2f, 3f, 13.2f), wallM);
            Block("Wall_Right", env, new Vector3(7.1f, 1.5f, 1.5f), new Vector3(0.2f, 3f, 13.2f), wallM);

            Light dir = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (dir != null) { dir.transform.rotation = Quaternion.Euler(60f, -30f, 0f); dir.intensity = 0.8f; }
            AddPointLight(env, "Light_Kitchen_A", new Vector3(-2.5f, 2.6f, -2f));
            AddPointLight(env, "Light_Kitchen_B", new Vector3(3f, 2.6f, -2f));
            AddPointLight(env, "Light_Dining", new Vector3(0f, 2.6f, 5.5f));

            // ---------- Cuisine ----------
            Transform kitchen = new GameObject("Kitchen").transform;

            // Plan de travail du fond + caisses distributrices
            Block("BackCounter", kitchen, new Vector3(-2.6f, 0.45f, -4.5f), new Vector3(7.8f, 0.9f, 0.9f), counterM);

            string[] names = { "Pain", "Viande", "Tomates", "Piments", "Pommes de terre", "Assiettes", "Couteau" };
            GameObject[][] sets =
            {
                new[] { P.bunBottom, P.bunTop }, new[] { P.patty }, new[] { P.tomato }, new[] { P.chili },
                new[] { P.potato }, new[] { P.plate }, new[] { P.knife }
            };
            string[] crateColors = { "#d9a05b", "#c2605f", "#c4281c", "#d11a1a", "#b58a54", "#e8e8e8", "#8a8f95" };
            int[] maxAlive = { 6, 3, 2, 2, 2, 3, 1 };

            ItemDispenser plateDispenser = null, knifeDispenser = null;
            for (int i = 0; i < names.Length; i++)
            {
                float x = -6f + 0.95f * i;
                GameObject crate = Block("Crate_" + names[i], kitchen, new Vector3(x, 1.05f, -4.75f), new Vector3(0.6f, 0.3f, 0.35f), Mat("Crate_" + i, crateColors[i]));
                GameObject spawn = new GameObject("SpawnPoint_" + names[i]);
                spawn.transform.SetParent(kitchen, false);
                spawn.transform.position = new Vector3(x, 1.1f, -4.3f);

                ItemDispenser d = crate.AddComponent<ItemDispenser>();
                d.itemName = names[i];
                d.prefabs = sets[i];
                d.spawnPoint = spawn.transform;
                d.maxAlive = maxAlive[i];
                if (names[i] == "Assiettes") plateDispenser = d;
                if (names[i] == "Couteau") knifeDispenser = d;

                Label(kitchen, names[i], new Vector3(x, 1.55f, -4.9f), new Vector3(0f, 180f, 0f));
            }

            // Îlot central : planche à découper + zone de montage
            Block("Island", kitchen, new Vector3(0f, 0.45f, -1f), new Vector3(2.8f, 0.9f, 0.9f), counterM);
            GameObject board = Block("CuttingBoard", kitchen, new Vector3(-0.6f, 0.915f, -1f), new Vector3(0.7f, 0.03f, 0.45f), woodM);
            GameObject boardZone = new GameObject("BoardZone");
            boardZone.transform.SetParent(kitchen, false);
            boardZone.transform.position = new Vector3(-0.6f, 1.08f, -1f);
            BoxCollider bz = AddBox(boardZone, new Vector3(0.66f, 0.3f, 0.42f), Vector3.zero, true);
            board.AddComponent<CuttingBoard>().zone = bz;
            Label(kitchen, "Planche à découper", new Vector3(-0.6f, 1.7f, -1.45f), new Vector3(0f, 180f, 0f), 520f);

            Block("AssemblyMat", kitchen, new Vector3(0.8f, 0.905f, -1f), new Vector3(0.45f, 0.01f, 0.45f), Mat("AssemblyMat", "#3b6ea5"));
            Label(kitchen, "Montage", new Vector3(0.8f, 1.5f, -1.45f), new Vector3(0f, 180f, 0f), 300f);

            plateDispenser.spawnOnStart = true;
            plateDispenser.startPoint = MakePoint(kitchen, "PlateStart", new Vector3(0.8f, 0.97f, -1f));
            knifeDispenser.spawnOnStart = true;
            knifeDispenser.startPoint = MakePoint(kitchen, "KnifeStart", new Vector3(0.1f, 0.95f, -1f));

            // Plaque + poêle
            Block("Stove", kitchen, new Vector3(5f, 0.45f, -4.5f), new Vector3(1.4f, 0.9f, 0.9f), darkM);
            GameObject burner = Prim(PrimitiveType.Cylinder, "Burner", kitchen, new Vector3(5f, 0.905f, -4.5f), new Vector3(0.5f, 0.006f, 0.5f), Mat("Burner", "#7a2a1a"));
            GameObject pan = new GameObject("Pan");
            pan.transform.SetParent(kitchen, false);
            pan.transform.position = new Vector3(5f, 0.93f, -4.5f);
            Prim(PrimitiveType.Cylinder, "PanBody", pan.transform, Vector3.zero, new Vector3(0.38f, 0.02f, 0.38f), Mat("Pan", "#3b3d42", 0.5f));
            Prim(PrimitiveType.Cube, "PanHandle", pan.transform, new Vector3(0.3f, 0f, 0f), new Vector3(0.22f, 0.02f, 0.04f), Mat("Pan", "#3b3d42", 0.5f));
            AddBox(pan, new Vector3(0.38f, 0.04f, 0.38f), Vector3.zero);
            GameObject panZone = new GameObject("PanZone");
            panZone.transform.SetParent(kitchen, false);
            panZone.transform.position = new Vector3(5f, 1.03f, -4.5f);
            CookingStation stove = panZone.AddComponent<CookingStation>();
            stove.displayName = "la plaque";
            stove.stationType = CookStation.Pan;
            stove.zone = AddBox(panZone, new Vector3(0.32f, 0.24f, 0.32f), Vector3.zero, true);
            stove.indicator = MakeLamp(kitchen, "StoveLamp", new Vector3(5.45f, 0.78f, -4.03f), lampOff);
            stove.onMat = lampOn;
            stove.offMat = lampOff;
            MakeKnob(kitchen, "StoveKnob", new Vector3(5f, 0.72f, -4.03f), stove);
            Label(kitchen, "Plaque (steaks)", new Vector3(5f, 1.55f, -4.9f), new Vector3(0f, 180f, 0f), 520f);

            // Friteuse
            Block("Fryer", kitchen, new Vector3(6.25f, 0.45f, -4.5f), new Vector3(1f, 0.9f, 0.9f), darkM);
            GameObject oil = Prim(PrimitiveType.Cube, "Oil", kitchen, new Vector3(6.25f, 0.92f, -4.5f), new Vector3(0.62f, 0.04f, 0.62f), Mat("Oil", "#b8801a", 0.9f));
            AddBox(oil, Vector3.one, Vector3.zero);
            Prim(PrimitiveType.Cube, "BasketHandle", kitchen, new Vector3(6.25f, 0.97f, -4.12f), new Vector3(0.04f, 0.03f, 0.28f), steelM);
            GameObject fryZone = new GameObject("FryerZone");
            fryZone.transform.SetParent(kitchen, false);
            fryZone.transform.position = new Vector3(6.25f, 1.03f, -4.5f);
            CookingStation fryer = fryZone.AddComponent<CookingStation>();
            fryer.displayName = "la friteuse";
            fryer.stationType = CookStation.Fryer;
            fryer.zone = AddBox(fryZone, new Vector3(0.52f, 0.24f, 0.52f), Vector3.zero, true);
            fryer.indicator = MakeLamp(kitchen, "FryerLamp", new Vector3(6.55f, 0.78f, -4.03f), lampOff);
            fryer.onMat = lampOn;
            fryer.offMat = lampOff;
            MakeKnob(kitchen, "FryerKnob", new Vector3(6.25f, 0.72f, -4.03f), fryer);
            Label(kitchen, "Friteuse (frites)", new Vector3(6.25f, 1.55f, -4.9f), new Vector3(0f, 180f, 0f), 520f);

            // Poubelle (bac ouvert)
            Transform bin = new GameObject("TrashBin").transform;
            bin.SetParent(kitchen, false);
            bin.position = new Vector3(-6.3f, 0f, 0.8f);
            Material binM = Mat("Trash", "#4d5560");
            Block("Bottom", bin, new Vector3(0f, 0.025f, 0f), new Vector3(0.5f, 0.05f, 0.5f), binM);
            Block("WallN", bin, new Vector3(0f, 0.375f, 0.23f), new Vector3(0.5f, 0.7f, 0.04f), binM);
            Block("WallS", bin, new Vector3(0f, 0.375f, -0.23f), new Vector3(0.5f, 0.7f, 0.04f), binM);
            Block("WallE", bin, new Vector3(0.23f, 0.375f, 0f), new Vector3(0.04f, 0.7f, 0.5f), binM);
            Block("WallW", bin, new Vector3(-0.23f, 0.375f, 0f), new Vector3(0.04f, 0.7f, 0.5f), binM);
            GameObject binZone = new GameObject("TrashZone");
            binZone.transform.SetParent(bin, false);
            binZone.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            AddBox(binZone, new Vector3(0.4f, 0.6f, 0.4f), Vector3.zero, true);
            binZone.AddComponent<TrashBin>();
            Label(kitchen, "Poubelle", new Vector3(-6.3f, 1.2f, 0.8f), new Vector3(0f, 270f, 0f), 300f);

            // ---------- Comptoir de service + salle ----------
            Transform dining = new GameObject("DiningRoom").transform;
            Block("Bar", dining, new Vector3(0f, 0.5f, 2f), new Vector3(14f, 1f, 0.7f), Mat("Bar", "#6b4f3a"));

            ServeSpot[] spots = new ServeSpot[3];
            float[] xs = { -4f, 0f, 4f };
            for (int i = 0; i < 3; i++)
            {
                GameObject spotGo = new GameObject("ServeSpot_" + (i + 1));
                spotGo.transform.SetParent(dining, false);
                spotGo.transform.position = new Vector3(xs[i], 1f, 2f);
                Prim(PrimitiveType.Cylinder, "Pad", spotGo.transform, new Vector3(0f, 0.004f, 0f), new Vector3(0.55f, 0.004f, 0.55f), Mat("ServePad", "#3fae5a"));
                ServeSpot s = spotGo.AddComponent<ServeSpot>();
                s.zone = AddBox(spotGo, new Vector3(0.55f, 0.4f, 0.55f), new Vector3(0f, 0.15f, 0f), true);
                GameObject seat = new GameObject("Seat_" + (i + 1));
                seat.transform.SetParent(dining, false);
                seat.transform.position = new Vector3(xs[i], 0f, 3.4f);
                s.seat = seat.transform;
                spots[i] = s;
                Label(dining, "Service " + (i + 1), new Vector3(xs[i], 1.55f, 2f), Vector3.zero, 360f);
            }

            GameObject entrance = new GameObject("Entrance");
            entrance.transform.SetParent(dining, false);
            entrance.transform.position = new Vector3(5.8f, 0f, 7.2f);
            Prim(PrimitiveType.Cube, "DoorMat", entrance.transform, new Vector3(0f, 0.01f, 0f), new Vector3(1.3f, 0.02f, 0.8f), Mat("DoorMat", "#6b3b3b"));
            GameObject exit = new GameObject("ExitPoint");
            exit.transform.SetParent(dining, false);
            exit.transform.position = new Vector3(4.6f, 0f, 7.3f);
            Label(dining, "ENTRÉE / SORTIE", new Vector3(5.8f, 2.1f, 7.9f), new Vector3(0f, 180f, 0f), 560f);

            // ---------- Joueur ----------
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0f, -2.7f);
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            GameObject camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();

            GameObject hold = new GameObject("HoldPoint");
            hold.transform.SetParent(camGo.transform, false);
            hold.transform.localPosition = new Vector3(0.28f, -0.22f, 0.65f);

            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            fpc.cameraTransform = camGo.transform;
            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            interactor.cam = cam;
            interactor.holdPoint = hold.transform;

            // ---------- HUD ----------
            HUDController hud = BuildHud();
            interactor.hud = hud;

            // ---------- Managers ----------
            GameObject gm = new GameObject("GameManager");
            GameManager manager = gm.AddComponent<GameManager>();
            manager.hud = hud;
            CustomerSpawner spawner = gm.AddComponent<CustomerSpawner>();
            spawner.customerPrefab = P.customer;
            spawner.entrance = entrance.transform;
            spawner.exit = exit.transform;
            spawner.spots = spots;

            // ---------- NavMesh : l'objet est créé ici, le bake se fait après la sauvegarde de la scène ----------
        }

        static Transform MakePoint(Transform parent, string name, Vector3 worldPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            return go.transform;
        }

        static void AddPointLight(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 12f;
            l.intensity = 1.2f;
            l.color = new Color(1f, 0.96f, 0.88f);
        }

        static Renderer MakeLamp(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject lamp = Prim(PrimitiveType.Sphere, name, parent, pos, Vector3.one * 0.07f, mat);
            return lamp.GetComponent<Renderer>();
        }

        static void MakeKnob(Transform parent, string name, Vector3 pos, CookingStation station)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.position = pos;
            AddBox(pivot, new Vector3(0.14f, 0.14f, 0.08f), Vector3.zero);

            GameObject disc = Prim(PrimitiveType.Cylinder, "Disc", pivot.transform, Vector3.zero, new Vector3(0.1f, 0.02f, 0.1f), Mat("Knob", "#9aa0a6", 0.7f));
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Pointer", pivot.transform, new Vector3(0f, 0.04f, 0.02f), new Vector3(0.012f, 0.05f, 0.012f), Mat("Pointer", "#ff5a36"));

            StationSwitch sw = pivot.AddComponent<StationSwitch>();
            sw.station = station;
            sw.knob = pivot.transform;
        }

        static HUDController BuildHud()
        {
            GameObject canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            HUDController hud = canvasGo.AddComponent<HUDController>();
            Transform t = canvasGo.transform;

            hud.scoreText = NewText(t, "Score", "Score : 0", 40, TextAnchor.UpperLeft, Color.white);
            SetRect(hud.scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(420f, 56f));

            hud.timerText = NewText(t, "Timer", "04:00", 52, TextAnchor.UpperCenter, new Color(1f, 0.9f, 0.4f));
            SetRect(hud.timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(300f, 70f));

            hud.ordersText = NewText(t, "Orders", "COMMANDES", 26, TextAnchor.UpperLeft, Color.white);
            SetRect(hud.ordersText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -84f), new Vector2(620f, 360f));

            Text help = NewText(t, "Help", "ZQSD / WASD : marcher   Souris : regarder\nClic : prendre / poser   Clic droit : lancer\nE : utiliser (caisses, boutons, couteau)\nR : recommencer   Échap : libérer la souris", 22, TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.85f));
            SetRect(help.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(700f, 130f));

            Text cross = NewText(t, "Crosshair", "+", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));

            hud.promptText = NewText(t, "Prompt", "", 32, TextAnchor.MiddleCenter, Color.white);
            SetRect(hud.promptText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1100f, 60f));

            hud.heldText = NewText(t, "Held", "", 30, TextAnchor.LowerRight, new Color(0.7f, 1f, 0.7f));
            SetRect(hud.heldText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(600f, 50f));

            hud.messageText = NewText(t, "Message", "", 36, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.45f));
            SetRect(hud.messageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1500f, 70f));

            Image panel = NewImage(t, "GameOverPanel", new Color(0f, 0f, 0f, 0.75f));
            Stretch(panel.rectTransform);
            hud.gameOverPanel = panel.gameObject;
            hud.gameOverText = NewText(panel.transform, "GameOverText", "", 64, TextAnchor.MiddleCenter, Color.white);
            Stretch(hud.gameOverText.rectTransform);
            panel.gameObject.SetActive(false);

            return hud;
        }

        // =====================================================================
        // NAVMESH (AI Navigation) + Build Settings
        // =====================================================================
        static void BakeNavMesh()
        {
            Type surfaceType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
            if (surfaceType == null)
            {
                Debug.LogWarning("[BurgerKitchen] Package 'AI Navigation' introuvable. Window > Package Manager > AI Navigation > Install, " +
                                 "puis : GameObject > AI > NavMesh Surface sur un objet vide, et clique sur Bake.");
                return;
            }

            GameObject go = new GameObject("NavMeshSurface");
            Component surface = go.AddComponent(surfaceType);
            surfaceType.GetMethod("BuildNavMesh").Invoke(surface, null);
        }

        static void AddToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == scenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
