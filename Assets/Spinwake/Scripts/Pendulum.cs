using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Pendulum : MonoBehaviour, IMover
{
    public float amplitude = 60f, period = 2.4f, phase;
    Rigidbody body;
    Quaternion start;

    float Angle => (Time.time / period + phase) * Mathf.PI * 2f;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        start = transform.rotation;
    }

    void FixedUpdate() => body.MoveRotation(start * Quaternion.Euler(0f, 0f, amplitude * Mathf.Sin(Angle)));

    public Vector3 VelocityAt(Vector3 point)
    {
        float omega = amplitude * Mathf.Deg2Rad * Mathf.Cos(Angle) * Mathf.PI * 2f / period;
        return Vector3.Cross(start * Vector3.forward * omega, point - transform.position);
    }

    void OnCollisionEnter(Collision collision) => Hazard.Hit(this, collision, 11f);
}
