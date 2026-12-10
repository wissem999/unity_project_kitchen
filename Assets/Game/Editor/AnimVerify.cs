using System.Text;
using UnityEditor;
using UnityEngine;

public static class AnimVerify
{
    static readonly StringBuilder report = new StringBuilder();
    static float startedAt;
    static float nextSample;
    static CharacterRigPro rig;
    static Animator anim;
    static bool ran;
    static string previous;

    [MenuItem("Tools/Anim Verify")]
    public static void Run()
    {
        report.Length = 0;
        report.AppendLine("=== ANIMVERIFY START ===");
        EditorApplication.update += Tick;
        startedAt = Time.realtimeSinceStartup;
        ran = false;

        foreach (ChefPro chef in Resources.FindObjectsOfTypeAll<ChefPro>())
        {
            if (!chef.gameObject.scene.IsValid()) continue;
            rig = chef.rig != null ? chef.rig : chef.GetComponentInChildren<CharacterRigPro>(true);
            if (rig == null) continue;
            chef.enabled = false;
            anim = rig.animator != null ? rig.animator : rig.GetComponentInChildren<Animator>(true);
            if (anim != null) anim.applyRootMotion = false;
            report.AppendLine("rig: " + rig.gameObject.name);
            return;
        }
        report.AppendLine("NO RIG FOUND");
        Exit();
    }

    static void Tick()
    {
        if (ran || rig == null || anim == null) return;
        float t = Time.realtimeSinceStartup - startedAt;

        if (t < 2f)
        {
            rig.Drive(0f, true);
        }
        else if (t < 5f)
        {
            rig.Drive(6f, true);
        }
        else if (t < 6f)
        {
            // The game hides the body in first person; a state disabled mid-cycle is what froze.
            rig.Drive(6f, true);
            if (rig.gameObject.activeSelf) rig.gameObject.SetActive(false);
        }
        else if (t < 11f)
        {
            if (!rig.gameObject.activeSelf) rig.gameObject.SetActive(true);
            rig.Drive(6f, true);
        }
        else
        {
            Exit();
            return;
        }

        if (Time.realtimeSinceStartup >= nextSample)
        {
            nextSample += 0.25f;
            AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
            string state = info.shortNameHash == Animator.StringToHash("Locomotion") ? "Loco"
                : info.shortNameHash == Animator.StringToHash("Locomotion Loop") ? "LocoLoop"
                : info.shortNameHash == Animator.StringToHash("Jump") ? "Jump" : "?";
            float minY = float.MaxValue;
            foreach (Renderer r in rig.GetComponentsInChildren<Renderer>(true))
                if (r != null) minY = Mathf.Min(minY, r.bounds.min.y);

            string key = state + " " + info.normalizedTime.ToString("0.000");
            report.AppendLine(string.Format("{0,5:0.00} | {1,-8} | {2:0.000} | minY {3:0.000} | {4} | {5}",
                t, state, info.normalizedTime, minY, rig.gameObject.activeSelf ? "on" : "off",
                key == previous ? "SAME (stuck)" : ""));
            previous = key;
        }
    }

    static void Exit()
    {
        if (ran) return;
        ran = true;
        EditorApplication.update -= Tick;
        report.AppendLine("=== ANIMVERIFY END ===");
        System.IO.File.WriteAllText("Temp/animverify.txt", report.ToString());
        Debug.Log(report.ToString());
        EditorApplication.Exit(0);
    }
}
