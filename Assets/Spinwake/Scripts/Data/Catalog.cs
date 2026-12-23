using System.Linq;
using Wake.Core;
using UnityEngine;

[CreateAssetMenu(menuName = "Spinwake/Catalog")]
public class Catalog : ScriptableObject
{
    public WorldCard[] worlds;
    public Kit kit;
    public AudioClip menuSong, chaseSong;

    public CourseCard Course(int i) => worlds[i / Profile.PerWorld].courses[i % Profile.PerWorld];
    public float[] Pars() => worlds.SelectMany(w => w.courses).Select(c => c.par).ToArray();
    public int Rings() => worlds.SelectMany(w => w.courses).Sum(c => Weave.Make(c.line).rings);
}
