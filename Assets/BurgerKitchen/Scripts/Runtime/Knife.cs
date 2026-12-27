using System.Collections;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>Couteau : joue une animation de coup (translation + rotation du visuel) quand on découpe.</summary>
    public class Knife : MonoBehaviour
    {
        public Transform visual;
        public float chopDuration = 0.18f;

        Vector3 basePos;
        Quaternion baseRot;
        Coroutine running;

        void Awake()
        {
            if (visual != null)
            {
                basePos = visual.localPosition;
                baseRot = visual.localRotation;
            }
        }

        public void PlayChop()
        {
            if (visual == null) return;
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(ChopRoutine());
        }

        IEnumerator ChopRoutine()
        {
            Vector3 downPos = basePos + new Vector3(0f, -0.06f, 0.02f);
            Quaternion downRot = baseRot * Quaternion.Euler(35f, 0f, 0f);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / (chopDuration * 0.5f);
                visual.localPosition = Vector3.Lerp(basePos, downPos, t);
                visual.localRotation = Quaternion.Slerp(baseRot, downRot, t);
                yield return null;
            }
            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / (chopDuration * 0.5f);
                visual.localPosition = Vector3.Lerp(downPos, basePos, t);
                visual.localRotation = Quaternion.Slerp(downRot, baseRot, t);
                yield return null;
            }
            visual.localPosition = basePos;
            visual.localRotation = baseRot;
            running = null;
        }
    }
}
