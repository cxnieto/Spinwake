using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// What the game needs from a place. One per scene.
public class World : MonoBehaviour
{
    [SerializeField] WorldCard card;
    [SerializeField] Light sun;
    [SerializeField] Transform horizon;

    public WorldCard Card => card;
    public Track[] Tracks { get; private set; }

    void Awake() => Tracks = GetComponentsInChildren<Track>(true);

    public Track Only(CourseCard c)
    {
        foreach (var t in Tracks) t.gameObject.SetActive(t.Card == c);
        return Tracks.FirstOrDefault(t => t.Card == c);
    }

    /// The horizon goes along with the course, so every course has the city around it.
    public void Center(Vector3 at) => horizon.position = new Vector3(at.x, 0f, at.z);

    public void Light()
    {
        RenderSettings.skybox = card.sky;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (card.skyLight, card.equator, card.ground);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        (RenderSettings.fogColor, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance) = (card.fog, card.fogStart, card.fogEnd);
        (sun.color, sun.intensity) = (card.sun, card.sunPower);
        sun.transform.rotation = Quaternion.Euler(card.sunAngle);
    }
}
