using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Slider : MonoBehaviour, IMover
{
    public Vector3 offset = new(4f, 0f, 0f);
    public float period = 3f, phase;
    Rigidbody body;
    Vector3 center;

    float Angle => (Time.time / period + phase) * Mathf.PI * 2f;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        center = transform.position;
    }

    void FixedUpdate() => body.MovePosition(center + offset * Mathf.Sin(Angle));

    public Vector3 VelocityAt(Vector3 point) => offset * (Mathf.Cos(Angle) * Mathf.PI * 2f / period);
}
