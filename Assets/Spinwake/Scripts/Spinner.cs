using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Spinner : MonoBehaviour, IMover
{
    public Vector3 axis = Vector3.up;
    public float degreesPerSecond = 70f, knock;
    Rigidbody body;
    Quaternion start;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        start = transform.rotation;
    }

    void FixedUpdate() =>
        body.MoveRotation(start * Quaternion.AngleAxis(degreesPerSecond * Time.time, axis));

    public Vector3 VelocityAt(Vector3 point) =>
        Vector3.Cross(start * axis.normalized * (degreesPerSecond * Mathf.Deg2Rad), point - transform.position);

    void OnCollisionEnter(Collision collision)
    {
        if (knock > 0f) Hazard.Hit(this, collision, knock);
    }
}
