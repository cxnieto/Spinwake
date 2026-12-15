using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    public int index;
    public bool finish;

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody && other.attachedRigidbody.TryGetComponent(out Runner _))
            CourseGame.Instance.Reached(this);
    }
}
