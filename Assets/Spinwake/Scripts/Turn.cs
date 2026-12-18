using UnityEngine;

public class Turn : MonoBehaviour
{
    public Vector3 degreesPerSecond = new(0f, 10f, 0f);

    void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.World);
}
