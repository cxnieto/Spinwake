using UnityEngine;

/// One course: its name, the line it was laid from and how long a run without a wasted step takes.
[CreateAssetMenu(menuName = "Spinwake/Course")]
public class CourseCard : ScriptableObject
{
    public string title;
    [TextArea] public string line;
    [Tooltip("Shown on the start line the first times")] public string tip;
    public float par;
    [Tooltip("Metres per second of the wake; 0 when nothing chases you")] public float chase;
    [Tooltip("A run at par, for the ghosts of rivals and medals")] public TextAsset ghost;
}
