using UnityEngine;

/// <summary>
/// The chef's body is a real imported character (Skin + Animator). This component
/// only forwards movement state to the rig and handles hiding the body in first person.
/// </summary>
public class ChefPro : MonoBehaviour
{
    [Tooltip("Character model with the Animator, assigned by the scene builder.")]
    public CharacterRigPro rig;

    CharacterController controller;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (rig == null) rig = GetComponentInChildren<CharacterRigPro>(true);
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        if (rig != null) rig.SetVisible(visible);
    }

    void Update()
    {
        if (rig == null) return;

        float speed = 0f;
        bool grounded = true;
        if (controller != null)
        {
            Vector3 v = controller.velocity;
            speed = new Vector2(v.x, v.z).magnitude;
            grounded = controller.isGrounded;
        }

        rig.Drive(speed, grounded);
    }
}
