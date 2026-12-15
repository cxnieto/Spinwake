using UnityEngine;

public class Orbit : MonoBehaviour
{
    public Vector3 center;
    public float radius = 60f, height = 28f, speed = 4f;

    void Update()
    {
        float a = Time.unscaledTime * speed * Mathf.Deg2Rad;
        transform.position = center + new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius);
        transform.LookAt(center + Vector3.up * 2f);
    }
}
