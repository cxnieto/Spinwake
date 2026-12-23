using Wake.Core;
using UnityEngine;

/// What comes behind you on the last course of each world.
public class WakeWall : MonoBehaviour
{
    public const float Lead = 14f;
    [SerializeField] Transform body;
    [SerializeField] ParticleSystem shards;

    float lag;

    public float At { get; private set; }

    public void Begin() { lag = Lead; At = -Lead; gameObject.SetActive(true); }

    /// True when it has caught whoever is at metres.
    public bool Tick(Course c, float speed, float time, float metres)
    {
        At = time * speed - lag;
        Vector3 p = c.PointAt(Mathf.Max(0f, At)).U(), q = c.PointAt(Mathf.Max(0f, At) + 4f).U();
        var way = q - p;
        way.y = 0f;
        if (At < 0f && way != Vector3.zero) p += way.normalized * At;
        transform.position = Vector3.Lerp(transform.position, p, 1f - Mathf.Exp(-Time.deltaTime * 6f));
        if (way.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-Time.deltaTime * 4f));
        body.localPosition = new Vector3(Mathf.Sin(Time.time * 1.7f) * 0.6f, Mathf.Sin(Time.time * 2.3f) * 0.5f, 0f);
        body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 3f, 0f, Mathf.Sin(Time.time) * 4f);
        return At > metres - 1.5f;
    }

    /// After a fall it waits a little, so coming back is never coming back inside it.
    public void Yield(float time, float speed, float metres) => lag = Mathf.Max(lag, time * speed - metres + 18f);
}
