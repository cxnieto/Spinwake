using UnityEngine;

/// A place: its courses, its song and its light.
[CreateAssetMenu(menuName = "Spinwake/World")]
public class WorldCard : ScriptableObject
{
    public string scene, title, text;
    public CourseCard[] courses;
    public AudioClip song;
    public Material palette, sky;
    public Texture2D picture;
    public Color skyLight, equator, ground, fog, sun;
    public float sunPower = 1.5f, fogStart = 70f, fogEnd = 300f;
    [Tooltip("Slabs stand on pillars")] public bool pillars = true;
    public Vector3 sunAngle = new(52f, -40f, 0f);
}
