using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RestaurantAutoTest
{
    const string ScenePath = "Assets/Game/Scenes/FriedChickenRestaurant.unity";

    static int phase;
    static double nextStep;
    static double startedAt;
    static string failure;

    static GameManagerPro gm;
    static BucketPro bucket;
    static CookingStationPro flour;
    static CookingStationPro mixture;
    static CookingStationPro seasoned;
    static CookingStationPro fryer;
    static List<ChickenPro> rawPool = new List<ChickenPro>();
    static ChickenPro current;
    static int rawIndex;
    static int orderIndex;
    static bool winFired;
    static int winMoney;

    [MenuItem("Tools/Verify Fried Chicken Game (Auto Play)")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("AUTOTEST: already in play mode");
            EditorApplication.Exit(1);
            return;
        }

        EditorSceneManager.OpenScene(ScenePath);
        phase = 0;
        failure = null;
        winFired = false;
        winMoney = 0;
        rawIndex = 0;
        orderIndex = 0;
        rawPool.Clear();
        current = null;
        gm = null;
        bucket = null;
        flour = mixture = seasoned = fryer = null;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        startedAt = EditorApplication.timeSinceStartup;
        EditorApplication.isPlaying = true;
    }

    static void Fail(string message)
    {
        failure = message;
        Finish(false);
    }

    static void Finish(bool success)
    {
        if (EditorApplication.isPlaying)
            Time.timeScale = 1f;
        Debug.Log((success ? "<b>AUTOTEST PASS</b> " : "<b>AUTOTEST FAIL</b> ") + (failure ?? "all gameplay checks passed") +
                  " money=" + (gm != null ? gm.Money : -1) +
                  " served=" + (gm != null ? gm.CustomersServed : -1));
        phase = 99;
        nextStep = EditorApplication.timeSinceStartup + 0.5;
    }

    static void Tick()
    {
        if (phase == 99)
        {
            if (EditorApplication.timeSinceStartup >= nextStep)
            {
                EditorApplication.update -= Tick;
                if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
                EditorApplication.Exit(failure == null ? 0 : 1);
            }
            return;
        }

        if (EditorApplication.timeSinceStartup - startedAt > 90.0)
        {
            Fail("timeout at phase " + phase);
            return;
        }

        if (phase > 0 && !EditorApplication.isPlaying)
        {
            Fail("play mode ended unexpectedly at phase " + phase);
            return;
        }

        if (phase == 0)
        {
            if (!EditorApplication.isPlaying) return;
            gm = GameManagerPro.Instance;
            if (gm == null) return;

            CookingStationPro[] stations = UnityEngine.Object.FindObjectsByType<CookingStationPro>(FindObjectsSortMode.None);
            foreach (CookingStationPro s in stations)
            {
                if (s.kind == StationKindPro.FlourBowl) flour = s;
                else if (s.kind == StationKindPro.MixtureBowl) mixture = s;
                else if (s.kind == StationKindPro.SeasonedFlourBowl) seasoned = s;
                else if (s.kind == StationKindPro.Fryer) fryer = s;
            }
            bucket = UnityEngine.Object.FindAnyObjectByType<BucketPro>();
            gm.OnWin += money => { winFired = true; winMoney = money; };

            if (flour == null || mixture == null || seasoned == null || fryer == null) { Fail("station missing"); return; }
            if (bucket == null) { Fail("bucket missing"); return; }
            if (gm.customers == null || gm.customers.Length != 2) { Fail("customer refs missing"); return; }
            if (GameUIPro.Instance == null || GameUIPro.Instance.promptText == null) { Fail("UI missing"); return; }
            if (Camera.main == null) { Fail("camera missing"); return; }

            ChickenPro[] all = UnityEngine.Object.FindObjectsByType<ChickenPro>(FindObjectsSortMode.None);
            foreach (ChickenPro c in all)
                if (c.Stage == ChickenStagePro.Raw) rawPool.Add(c);
            if (rawPool.Count < 8) { Fail("expected 8 raw chickens, found " + rawPool.Count); return; }

            string msg;
            if (seasoned.ReceiveChicken(rawPool[0], out msg)) { Fail("seasoned bowl accepted raw chicken"); return; }
            if (mixture.ReceiveChicken(rawPool[0], out msg)) { Fail("mixture bowl accepted raw chicken"); return; }
            if (fryer.ReceiveChicken(rawPool[0], out msg)) { Fail("fryer accepted raw chicken"); return; }
            if (bucket.TryAddChicken(rawPool[0], out msg)) { Fail("bucket accepted raw chicken"); return; }
            rawIndex = 0;
            orderIndex = 0;

            Time.timeScale = 4f;
            phase = 1;
            nextStep = EditorApplication.timeSinceStartup + 0.5;
            Debug.Log("AUTOTEST: scene references OK, starting cooking loop");
            return;
        }

        if (EditorApplication.timeSinceStartup < nextStep) return;

        if (phase == 1)
        {
            if (rawPool.Count < 4)
            {
                Fail("not enough raw chickens for order " + (orderIndex + 1) + " remaining=" + rawPool.Count);
                return;
            }
            current = rawPool[rawIndex];
            string msg;
            if (!flour.ReceiveChicken(current, out msg)) { Fail("flour: " + msg); return; }
            if (!mixture.ReceiveChicken(current, out msg)) { Fail("mixture: " + msg); return; }
            if (!seasoned.ReceiveChicken(current, out msg)) { Fail("seasoned: " + msg); return; }
            if (!fryer.ReceiveChicken(current, out msg)) { Fail("fryer: " + msg); return; }
            phase = 2;
            nextStep = EditorApplication.timeSinceStartup + 0.1;
            return;
        }

        if (phase == 2)
        {
            if (current == null) { Fail("current chicken lost"); return; }
            if (current.Stage != ChickenStagePro.Cooked || fryer.IsBusy)
            {
                nextStep = EditorApplication.timeSinceStartup + 0.1;
                return;
            }
            string msg;
            if (!bucket.TryAddChicken(current, out msg)) { Fail("bucket add: " + msg); return; }
            rawIndex++;
            current = null;
            if (bucket.Count >= 4)
            {
                phase = 3;
                nextStep = EditorApplication.timeSinceStartup + 0.1;
            }
            else
            {
                phase = 1;
                nextStep = EditorApplication.timeSinceStartup + 0.05;
            }
            return;
        }

        if (phase == 3)
        {
            CustomerPro waiting = null;
            foreach (CustomerPro c in gm.customers)
                if (c != null && c.IsWaiting) waiting = c;
            if (waiting == null)
            {
                nextStep = EditorApplication.timeSinceStartup + 0.1;
                return;
            }
            if (bucket.Count != 4) { Fail("bucket not full before serving"); return; }
            if (!gm.TryServeBucket()) { Fail("TryServeBucket failed"); return; }
            orderIndex++;
            Debug.Log("AUTOTEST: order " + orderIndex + " served, money=" + gm.Money);
            if (orderIndex >= 2)
            {
                phase = 4;
                nextStep = EditorApplication.timeSinceStartup + 0.2;
            }
            else
            {
                if (bucket.Count != 0) { Fail("bucket not reset after serving"); return; }
                if (rawPool.Count < 4) { Fail("raw chicken pool not enough after first order"); return; }
                rawIndex = 0;
                rawPool.RemoveRange(0, 4);
                phase = 1;
                nextStep = EditorApplication.timeSinceStartup + 0.2;
            }
            return;
        }

        if (phase == 4)
        {
            if (!winFired)
            {
                nextStep = EditorApplication.timeSinceStartup + 0.1;
                return;
            }
            if (gm.CustomersServed != 2) { Fail("served count " + gm.CustomersServed); return; }
            if (gm.Money != 40) { Fail("money " + gm.Money); return; }
            if (winMoney != 40) { Fail("win money " + winMoney); return; }
            if (!gm.GameOver) { Fail("GameOver not set"); return; }
            if (bucket.Count != 0) { Fail("bucket not empty after win"); return; }
            Finish(true);
            return;
        }
    }
}
