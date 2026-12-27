using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// Représentation humanoïde du joueur en VR (placeholder en primitives) :
    /// tête, torse, jambes, bras et mains qui suivent la tête (caméra) et les deux contrôleurs.
    /// Le torse suit la direction de la tête (yaw seulement), les bras relient épaules et mains.
    /// </summary>
    public class VRAvatar : MonoBehaviour
    {
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;
        public Color skin = new Color(0.95f, 0.78f, 0.62f);
        public Color clothes = new Color(0.93f, 0.93f, 0.93f);
        public Color trousers = new Color(0.2f, 0.25f, 0.35f);

        Transform headVis, torso, legL, legR, armL, armR, handL, handR;
        float yaw;

        void Start()
        {
            headVis = Make(PrimitiveType.Sphere, "Avatar_Head", skin, new Vector3(0.2f, 0.24f, 0.22f));
            torso = Make(PrimitiveType.Capsule, "Avatar_Torso", clothes, new Vector3(0.36f, 0.3f, 0.2f));
            legL = Make(PrimitiveType.Capsule, "Avatar_LegL", trousers, new Vector3(0.14f, 0.4f, 0.14f));
            legR = Make(PrimitiveType.Capsule, "Avatar_LegR", trousers, new Vector3(0.14f, 0.4f, 0.14f));
            armL = Make(PrimitiveType.Cylinder, "Avatar_ArmL", clothes, new Vector3(0.07f, 0.3f, 0.07f));
            armR = Make(PrimitiveType.Cylinder, "Avatar_ArmR", clothes, new Vector3(0.07f, 0.3f, 0.07f));
            handL = Make(PrimitiveType.Sphere, "Avatar_HandL", skin, Vector3.one * 0.09f);
            handR = Make(PrimitiveType.Sphere, "Avatar_HandR", skin, Vector3.one * 0.09f);
            if (head != null) yaw = head.eulerAngles.y;
        }

        Transform Make(PrimitiveType type, string objName, Color color, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = objName;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.GetComponent<Renderer>().material.color = color;
            go.transform.SetParent(transform, true);
            go.transform.localScale = scale;
            return go.transform;
        }

        void LateUpdate()
        {
            if (head == null || torso == null) return;

            float floorY = transform.position.y;

            // Tête : la caméra est au centre de la sphère (faces arrière non rendues => on ne la voit pas de l'intérieur).
            headVis.position = head.position;
            headVis.rotation = head.rotation;

            // Torse : suit le yaw de la tête avec un léger retard.
            yaw = Mathf.LerpAngle(yaw, head.eulerAngles.y, 6f * Time.deltaTime);
            Quaternion bodyRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 neck = head.position + Vector3.down * 0.14f;
            torso.position = neck + Vector3.down * 0.3f;
            torso.rotation = bodyRot;

            // Jambes : du bas du torse jusqu'au sol.
            float hipY = Mathf.Max(torso.position.y - 0.3f, floorY + 0.3f);
            float legLength = hipY - floorY;
            PlaceLeg(legL, bodyRot * new Vector3(-0.1f, 0f, 0f), hipY, floorY, legLength);
            PlaceLeg(legR, bodyRot * new Vector3(0.1f, 0f, 0f), hipY, floorY, legLength);

            // Bras : de l'épaule jusqu'à la main (contrôleur).
            Vector3 shoulderL = neck + bodyRot * new Vector3(-0.22f, 0f, 0f);
            Vector3 shoulderR = neck + bodyRot * new Vector3(0.22f, 0f, 0f);
            PlaceArm(armL, handL, shoulderL, leftHand);
            PlaceArm(armR, handR, shoulderR, rightHand);
        }

        void PlaceLeg(Transform leg, Vector3 offset, float hipY, float floorY, float length)
        {
            Vector3 center = new Vector3(torso.position.x, floorY + length * 0.5f, torso.position.z) + offset;
            leg.position = center;
            leg.rotation = Quaternion.identity;
            leg.localScale = new Vector3(0.14f, length * 0.5f, 0.14f); // capsule : hauteur = 2 * scale.y
        }

        void PlaceArm(Transform arm, Transform handVis, Vector3 shoulder, Transform hand)
        {
            if (hand == null)
            {
                arm.gameObject.SetActive(false);
                handVis.gameObject.SetActive(false);
                return;
            }
            Vector3 toHand = hand.position - shoulder;
            float length = toHand.magnitude;
            if (length < 0.01f) return;

            arm.position = shoulder + toHand * 0.5f;
            arm.up = toHand / length;
            arm.localScale = new Vector3(0.07f, length * 0.5f, 0.07f); // cylindre : hauteur = 2 * scale.y
            handVis.position = hand.position;
        }
    }
}
