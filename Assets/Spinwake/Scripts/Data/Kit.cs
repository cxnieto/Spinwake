using System;
using UnityEngine;

/// The prefabs courses are made of, by the name the course line uses for them.
[CreateAssetMenu(menuName = "Spinwake/Kit")]
public class Kit : ScriptableObject
{
    public Part[] parts;
    public GameObject pillar;
    public Part Of(string model) => Array.Find(parts, p => p.name == model);
}
