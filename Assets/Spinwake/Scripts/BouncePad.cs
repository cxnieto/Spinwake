using UnityEngine;

public class BouncePad : MonoBehaviour
{
    public float launch = 13f;
    public Transform visual;
    float squash;

    void OnTriggerEnter(Collider other)
    {
        if (!other.attachedRigidbody || !other.attachedRigidbody.TryGetComponent(out Runner runner)) return;
        runner.Launch(launch);
        squash = 1f;
        Fx.Puff(transform.position, 14);
    }

    void Update()
    {
        if (!visual) return;
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 4f);
        float s = 1f - Mathf.Sin(squash * Mathf.PI) * 0.45f;
        visual.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
    }
}
