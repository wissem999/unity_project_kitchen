using UnityEngine;

// A mettre sur la Main Camera (enfant du chef) : balancement de camera a la marche.
public class ChefHeadBob : MonoBehaviour
{
    public Rigidbody body;
    public float amplitude = 0.04f;
    public float frequency = 10f;
    public float smooth = 8f;

    private Vector3 baseLocalPos;
    private float t;

    void Start()
    {
        baseLocalPos = transform.localPosition;
        if (body == null) body = GetComponentInParent<Rigidbody>();
    }

    void LateUpdate()
    {
        if (body == null) return;

        Vector3 v = body.linearVelocity;
        v.y = 0f;
        float speed = v.magnitude;

        Vector3 offset = Vector3.zero;
        if (speed > 0.1f)
        {
            t += Time.deltaTime * frequency * Mathf.Clamp(speed / 5f, 0.5f, 1.5f);
            offset = new Vector3(Mathf.Cos(t * 0.5f) * amplitude * 0.5f, Mathf.Sin(t) * amplitude, 0f);
        }

        transform.localPosition = Vector3.Lerp(transform.localPosition, baseLocalPos + offset, smooth * Time.deltaTime);
    }
}
