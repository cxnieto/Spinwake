using UnityEngine;

public interface IMover
{
    Vector3 VelocityAt(Vector3 point);
}

static class Hazard
{
    public static void Hit(IMover mover, Collision collision, float force)
    {
        if (!collision.rigidbody || !collision.rigidbody.TryGetComponent(out Runner runner)) return;
        Vector3 push = mover.VelocityAt(collision.GetContact(0).point);
        push.y = 0f;
        if (push.sqrMagnitude < 0.5f) push = runner.transform.position - ((Component)mover).transform.position;
        push.y = 0f;
        runner.Knock(push.normalized * force + Vector3.up * force * 0.45f);
    }
}
