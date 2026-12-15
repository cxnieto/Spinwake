using UnityEngine;

public class Drift : MonoBehaviour
{
    public Vector2 speed = new(0.01f, 0.006f);
    public float bob, bobSpeed = 0.5f;
    Material material;
    Vector3 start;

    void Start()
    {
        var r = GetComponent<Renderer>();
        if (r && speed != Vector2.zero) material = r.material;
        start = transform.position;
    }

    void Update()
    {
        if (material) material.SetTextureOffset("_BaseMap", speed * Time.time);
        if (bob > 0f) transform.position = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed + start.x) * bob;
    }
}
