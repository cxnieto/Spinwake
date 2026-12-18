using UnityEngine;

public class RouteRing : MonoBehaviour
{
    public int index;
    float spin;

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody && other.attachedRigidbody.TryGetComponent(out Runner _))
            CourseGame.Instance.RouteFound(index, transform.position);
    }

    void Update()
    {
        spin += Time.deltaTime * 60f;
        transform.localRotation = Quaternion.Euler(0f, spin, 0f);
    }
}
