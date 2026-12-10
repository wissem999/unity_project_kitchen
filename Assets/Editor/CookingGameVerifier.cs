#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// Automated end-to-end check of the cooking game, driven from the editor
// while in Play Mode (no keyboard needed: it aims the player and calls the
// exact same code path that pressing E uses).
//
// Run:  Tools > Cooking Game > 2. Verify (Play Mode)
// Report:  /Logs/cooking-verify-report.txt
// ---------------------------------------------------------------------------
[InitializeOnLoad]
public static class CookingGameVerifier
{
    static readonly StringBuilder Log = new StringBuilder();
    static readonly List<string> Failures = new List<string>();
    static readonly List<string> Errors = new List<string>();

    static readonly Queue<Step> Steps = new Queue<Step>();
    static bool running;
    static float nextRunTime;
    static float startTime;

    class Step
    {
        public string name;
        public Action action;
        public float waitAfter;
        public Step(string n, Action a, float w) { name = n; action = a; waitAfter = w; }
    }

    static CookingGameVerifier()
    {
        EditorApplication.update += Tick;
    }

    // ------------------------------------------------------------- entry point
    public static void BeginVerification()
    {
        Log.Clear();
        Failures.Clear();
        Errors.Clear();
        Steps.Clear();

        BuildSteps();

        Application.logMessageReceived += OnLog;
        running = true;
        startTime = Time.realtimeSinceStartup;
        nextRunTime = 0f;

        Line("=== COOKING GAME VERIFICATION ===");
        Line("Unity " + Application.unityVersion + "  |  " + DateTime.Now.ToString("u"));

        if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode();
    }

    static void Finish(bool ok)
    {
        if (!running) return;
        running = false;
        Application.logMessageReceived -= OnLog;

        Line("");
        Line("--- console during test: " + Errors.Count + " error(s), " +
             WarningCount + " warning(s) ---");
        foreach (string e in Errors) Line("  ERROR: " + e);
        Line(ok ? "RESULT: VERIFICATION PASSED"
                : "RESULT: VERIFICATION FAILED (" + Failures.Count + " failure(s))");
        foreach (string f in Failures) Line("  FAIL: " + f);

        WriteReport();

        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
    }

    static int WarningCount;

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            if (condition.Contains("[CookingGame]")) return;
            Errors.Add(condition);
        }
        else if (type == LogType.Warning)
        {
            WarningCount++;
        }
    }

    static void Tick()
    {
        if (!running) return;
        if (!EditorApplication.isPlaying) return;
        if (Time.realtimeSinceStartup < nextRunTime) return;
        if (Time.realtimeSinceStartup - startTime > 150f)
        {
            Fail("TIMEOUT after 150 s");
            Finish(false);
            return;
        }

        if (Steps.Count == 0)
        {
            Finish(Failures.Count == 0 && Errors.Count == 0);
            return;
        }

        Step s = Steps.Dequeue();
        try
        {
            s.action();
        }
        catch (Exception e)
        {
            Fail(s.name + " threw " + e.GetType().Name + ": " + e.Message);
        }
        nextRunTime = Time.realtimeSinceStartup + s.waitAfter;
    }

    // ------------------------------------------------------------------ state
    static PlayerInteraction pi;
    static GameUI gui;
    static GameManager gm;
    static Camera cam;

    static void BuildSteps()
    {
        Add("boot", Boot, 1.5f);
        Add("spawn check", CheckSpawn, 0.3f);
        Add("look at chicken + raycast", LookAtChickenAndRaycast, 0.3f);
        Add("press E -> pick up", PickUpChicken, 0.4f);
        Add("flour", () => UseStation(CookingStation.StationType.FlourBowl, CookingStage.Floured, "Floured"), 0.4f);
        Add("wrong step: raw->fryer ruins it", WrongStep, 0.4f);
        Add("trash destroys + respawns", TrashRuined, 0.8f);

        for (int piece = 1; piece <= 4; piece++)
        {
            int p = piece;
            Add("piece " + p + ": pick up", PickUpChicken, 0.35f);
            Add("piece " + p + ": flour", () => UseStation(CookingStation.StationType.FlourBowl, CookingStage.Floured, "Floured"), 0.35f);
            Add("piece " + p + ": breadcrumbs", () => UseStation(CookingStation.StationType.BreadcrumbsBowl, CookingStage.Breaded, "Breaded"), 0.35f);
            Add("piece " + p + ": fryer", () => UseStation(CookingStation.StationType.DeepFryer, CookingStage.Fried, "Fried"), 0.35f);
            Add("piece " + p + ": bucket", () => PutInBucket(p), 0.45f);
        }

        Add("win screen", CheckWin, 0.1f);
    }

    static void Add(string name, Action a, float wait)
    {
        Steps.Enqueue(new Step(name, a, wait));
    }

    // ------------------------------------------------------------------ steps
    static void Boot()
    {
        cam = Camera.main;
        Check(cam != null, "Camera.main exists");

        gm = Object.FindAnyObjectByType<GameManager>();
        Check(gm != null, "GameManager in scene");
        if (gm == null) throw new Exception("no GameManager, aborting");

        gui = Object.FindAnyObjectByType<GameUI>();
        Check(gui != null, "GameUI in scene");

        pi = Object.FindAnyObjectByType<PlayerInteraction>();
        Check(pi != null, "PlayerInteraction in scene");
        Check(pi != null && pi.gameObject.name == "Player", "PlayerInteraction sits on 'Player'");
        Check(pi != null && Mathf.Approximately(pi.reach, 3f), "reach == 3");
        Check(pi != null && pi.promptText != null, "promptTextField assigned");
        Check(pi != null && pi.gameUI != null, "gameUI assigned");

        Check(gm.piecesNeededToWin == 4, "piecesNeededToWin == 4");
        Check(Failures.Count == 0, "boot complete");
    }

    static void CheckSpawn()
    {
        GameObject chicken = FindRawChicken();
        Check(chicken != null, "a raw chicken exists in the scene");
        if (chicken == null) return;

        Check(chicken.tag == "Chicken", "chicken is tagged Chicken");
        Check(chicken.GetComponent<ChickenState>() != null, "chicken has ChickenState");
        Check(chicken.GetComponent<Collider>() != null, "chicken has a hittable collider");
        Check(chicken.GetComponent<Rigidbody>() != null, "chicken has a Rigidbody");

        var cs = chicken.GetComponent<ChickenState>();
        Check(cs.matRaw != null && cs.matFloured != null && cs.matBreaded != null &&
              cs.matFried != null && cs.matRuined != null, "all 5 stage materials assigned");
        Check(cs.stage == CookingStage.Raw, "chicken starts Raw");

        Vector3 toChicken = chicken.transform.position - cam.transform.position;
        float dist = toChicken.magnitude;
        float dot = Vector3.Dot(cam.transform.forward, toChicken.normalized);
        Line(string.Format("chicken at {0}  distance {1:F2}  inFrontDot {2:F2}  scale {3:F3}",
            chicken.transform.position, dist, dot, chicken.transform.localScale.y));
        Check(dist <= 3f, "chicken within reach 3 (" + dist.ToString("F2") + " m)");
        Check(dot > 0.2f, "chicken is in front of the player");
        Line("piece counter text = '" + (gui != null && gui.pieceCountText != null
            ? gui.pieceCountText.text : "?") + "'");
    }

    static void LookAtChickenAndRaycast()
    {
        GameObject chicken = FindRawChicken();
        if (chicken == null) { Fail("no raw chicken to look at"); return; }

        AimAt(chicken.GetComponent<Collider>().bounds.center);
        Physics.SyncTransforms();

        bool hit = Physics.Raycast(cam.transform.position, cam.transform.forward,
                                   out RaycastHit h, pi.reach, ~0, QueryTriggerInteraction.Ignore);
        bool isChicken = hit && h.collider.GetComponentInParent<ChickenState>() != null;
        Line("E-ray hits: " + (hit ? h.collider.gameObject.name + " @ " + h.distance.ToString("F2") : "nothing"));
        Check(isChicken, "raycast from the camera hits the chicken");
    }

    static void PickUpChicken()
    {
        GameObject chicken = FindRawChicken();
        if (chicken == null) { Fail("no raw chicken available to pick up"); return; }

        AimAt(chicken.GetComponent<Collider>().bounds.center);
        Physics.SyncTransforms();
        Interact();

        bool held = chicken != null && chicken.transform.parent != null &&
                    chicken.transform.parent == cam.transform;
        Check(held, "chicken picked up and parented to the camera");
        if (held)
        {
            var rb = chicken.GetComponent<Rigidbody>();
            Check(rb != null && rb.isKinematic, "held chicken is kinematic");
        }
    }

    static void UseStation(CookingStation.StationType type, CookingStage expect, string label)
    {
        GameObject chicken = FindHeldChicken();
        if (chicken == null) { Fail(label + ": no chicken in hand"); return; }

        CookingStation station = FindStation(type);
        if (station == null) { Fail(label + ": station not found"); return; }

        Vector3 aim = StationAim(station);
        AimAt(aim);
        Physics.SyncTransforms();

        float dist = Vector3.Distance(cam.transform.position, aim);
        bool hit = Physics.Raycast(cam.transform.position, cam.transform.forward,
                                   out RaycastHit h, pi.reach, ~0,
                                   QueryTriggerInteraction.Ignore);
        bool hitStation = hit && h.collider.GetComponentInParent<CookingStation>() == station;
        Line(label + ": aim dist " + dist.ToString("F2") + "  ray hits " +
             (hit ? h.collider.gameObject.name : "nothing"));
        Check(hitStation, label + ": E-ray hits the station collider");
        Check(dist <= pi.reach + 0.35f, label + ": station within reach");

        Interact();

        var cs = chicken.GetComponent<ChickenState>();
        Check(cs != null && cs.stage == expect,
            label + ": stage == " + expect + " (actual " + (cs != null ? cs.stage.ToString() : "?") + ")");
        if (gui != null && gui.feedbackText != null)
            Line(label + ": feedback = '" + gui.feedbackText.text + "'");
    }

    static void WrongStep()
    {
        GameObject chicken = FindHeldChicken();
        if (chicken == null) { Fail("wrong-step test: nothing in hand"); return; }

        CookingStation fryer = FindStation(CookingStation.StationType.DeepFryer);
        if (fryer == null) { Fail("wrong-step test: fryer missing"); return; }

        AimAt(StationAim(fryer));
        Physics.SyncTransforms();
        Interact();

        var cs = chicken.GetComponent<ChickenState>();
        Check(cs != null && cs.stage == CookingStage.Ruined,
            "wrong step (floured -> fryer): chicken became Ruined (actual " +
            (cs != null ? cs.stage.ToString() : "?") + ")");
        if (gui != null && gui.feedbackText != null)
            Line("ruined feedback = '" + gui.feedbackText.text + "'");
    }

    static void TrashRuined()
    {
        int wastedBefore = gm.TotalWasted;
        int chickensBefore = CountChickens();

        GameObject chicken = FindHeldChicken();
        if (chicken == null) { chicken = FindChickenByStage(CookingStage.Ruined); }
        if (chicken == null) { Fail("trash test: no chicken to throw away"); return; }

        // it must be in hand for the trash station to receive it
        if (chicken.transform.parent != cam.transform)
        {
            AimAt(chicken.GetComponent<Collider>().bounds.center);
            Physics.SyncTransforms();
            Interact();
            chicken = FindHeldChicken();
            if (chicken == null) { Fail("trash test: could not pick the ruined chicken up"); return; }
        }

        CookingStation trash = FindStation(CookingStation.StationType.Trash);
        if (trash == null) { Fail("trash test: trash station missing"); return; }

        AimAt(StationAim(trash));
        Physics.SyncTransforms();
        Interact();

        Check(gm.TotalWasted == wastedBefore + 1, "wasted counter incremented");
        Check(CountChickens() >= chickensBefore, "a fresh chicken was spawned after trashing");
        Check(FindRawChicken() != null, "new raw chicken available");
        if (gui != null && gui.feedbackText != null)
            Line("trash feedback = '" + gui.feedbackText.text + "'");
    }

    static void PutInBucket(int pieceIndex)
    {
        GameObject chicken = FindHeldChicken();
        if (chicken == null) { Fail("bucket p" + pieceIndex + ": no chicken in hand"); return; }

        CookingStation bucket = FindStation(CookingStation.StationType.KFCBucket);
        if (bucket == null) { Fail("bucket p" + pieceIndex + ": station missing"); return; }

        AimAt(StationAim(bucket));
        Physics.SyncTransforms();
        Interact();

        var cs = chicken.GetComponent<ChickenState>();
        Check(gm.PiecesInBucket == pieceIndex,
            string.Format("bucket p{0}: PiecesInBucket == {0} (actual {1})", pieceIndex, gm.PiecesInBucket));
        Check(cs != null && cs.stage == CookingStage.InBucket,
            "bucket p" + pieceIndex + ": chicken marked InBucket");
        if (gui != null && gui.pieceCountText != null)
            Line("bucket p" + pieceIndex + ": counter text = '" + gui.pieceCountText.text + "'");
        if (gui != null && gui.feedbackText != null)
            Line("bucket p" + pieceIndex + ": feedback = '" + gui.feedbackText.text + "'");
    }

    static void CheckWin()
    {
        Check(gm.GameOver, "GameOver == true after 4 pieces");
        Check(gui != null && gui.winScreenPanel != null && gui.winScreenPanel.activeSelf,
            "win screen is visible");
        if (gui != null && gui.winText != null)
            Line("win text = '" + gui.winText.text.Replace("\n", " / ") + "'");
        if (gui != null && gui.wastedText != null)
            Line("wasted text = '" + gui.wastedText.text + "'");
        Check(gm.TotalWasted >= 1, "wasted chickens counted (" + gm.TotalWasted + ")");
    }

    // ---------------------------------------------------------------- helpers
    static void Interact()
    {
        MethodInfo m = typeof(PlayerInteraction).GetMethod("HandleInteract",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (m == null) throw new Exception("HandleInteract not found");
        m.Invoke(pi, null);
    }

    static void AimAt(Vector3 worldPoint)
    {
        Vector3 eye = cam.transform.position + cam.transform.forward * 0.0f;
        Vector3 dir = worldPoint - eye;
        Transform player = pi.transform;

        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        player.rotation = Quaternion.Euler(0f, yaw, 0f);

        float pitch = -Mathf.Asin(Mathf.Clamp(dir.normalized.y, -0.98f, 0.98f)) * Mathf.Rad2Deg;

        FirstPersonMovement fpm = player.GetComponent<FirstPersonMovement>();
        if (fpm != null)
        {
            FieldInfo f = typeof(FirstPersonMovement).GetField("verticalRotation",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) f.SetValue(fpm, pitch);
        }
        if (cam.transform.parent == player)
            cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        else
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    static GameObject FindHeldChicken()
    {
        if (cam == null) return null;
        foreach (Transform child in cam.transform)
        {
            ChickenState cs = child.GetComponent<ChickenState>();
            if (cs != null) return child.gameObject;
        }
        return null;
    }

    static GameObject FindRawChicken() { return FindChickenByStage(CookingStage.Raw); }

    static GameObject FindChickenByStage(CookingStage stage)
    {
        GameObject held = FindHeldChicken();
        if (held != null && held.GetComponent<ChickenState>().stage == stage) return held;

        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Chicken"))
        {
            ChickenState cs = go.GetComponent<ChickenState>();
            if (cs == null) continue;
            if (cs.stage == stage) return go;
        }
        return null;
    }

    static int CountChickens()
    {
        int n = 0;
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Chicken"))
            if (go.GetComponent<ChickenState>() != null) n++;
        return n;
    }

    static CookingStation FindStation(CookingStation.StationType type)
    {
        foreach (CookingStation s in Object.FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude))
            if (s.stationType == type) return s;
        return null;
    }

    // Where a human would look: the counter surface, a bit in front of the bird,
    // not the middle of the pedestal (that would force a silly 45 degree stare).
    static Vector3 StationAim(CookingStation station)
    {
        Collider c = station.GetComponent<Collider>();
        if (c == null) return station.transform.position + Vector3.up * 1.5f;

        Bounds b = c.bounds;
        Vector3 aim = new Vector3(b.center.x, b.max.y, b.center.z);
        Vector3 flat = aim - cam.transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.0001f) aim += flat.normalized * 0.30f;
        return aim;
    }

    static void Check(bool cond, string what)
    {
        if (cond) Line("  PASS  " + what);
        else Fail(what);
    }

    static void Fail(string what)
    {
        Failures.Add(what);
        Line("  FAIL  " + what);
    }

    static void Line(string s)
    {
        Log.AppendLine(s);
    }

    static void WriteReport()
    {
        try
        {
            string dir = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "cooking-verify-report.txt"), Log.ToString());
        }
        catch (Exception e) { Debug.LogWarning("verify report failed: " + e.Message); }
    }
}
#endif
