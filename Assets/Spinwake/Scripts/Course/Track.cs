using System.Linq;
using Wake.Core;
using UnityEngine;

/// A course in a scene: its parts, the places you come back to and the way through.
public class Track : MonoBehaviour
{
    [SerializeField] CourseCard card;
    [SerializeField, Tooltip("The start and every checkpoint, in order")] Transform spawns;
    [SerializeField, Tooltip("The way through. The points called Check are the checkpoints")] Transform way;

    Course course;

    public CourseCard Card => card;
    public Part[] Parts { get; private set; }
    public Vector3 Middle { get; private set; }
    public Vector3 End => course.path[^1].U();

    public Course Course
    {
        get
        {
            if (course != null) return course;
            course = new Course();
            Parts = GetComponentsInChildren<Part>(true);
            foreach (var p in Parts) course.pieces.Add(p.Piece);
            foreach (Transform s in spawns) { course.spawns.Add(s.position.V()); course.yaws.Add(s.eulerAngles.y); }
            foreach (Transform w in way)
            {
                if (w.name == "Check") course.cuts.Add(course.path.Count);
                course.path.Add(w.position.V());
            }
            course.rings = Parts.Count(p => p.kind == Kind.Ring);
            course.Done();
            Middle = course.path.Aggregate(Vector3.zero, (a, b) => a + b.U()) / course.path.Count;
            return course;
        }
    }

    public void Show(in Body b, float time)
    {
        foreach (var p in Parts)
        {
            p.Show(time);
            if (p.kind == Kind.Crumble && b.cracks != null) p.Crack(b.cracks[p.index] > 0f ? time - b.cracks[p.index] : -1f);
            else if (p.kind == Kind.Ring) p.Take((b.rings >> p.index & 1) == 1);
        }
    }

    /// Lays a course out of prefabs. The scenes of the game were made with this same call.
    public static Track Raise(Course c, Kit kit, Transform parent, CourseCard card, System.Func<Object, Object> copy = null, bool pillars = true)
    {
        copy ??= Instantiate;
        var root = new GameObject(card ? card.title : "Course");
        root.transform.SetParent(parent, false);
        var t = root.AddComponent<Track>();
        t.card = card;
        t.spawns = Child("Spawns");
        t.way = Child("Way");
        var parts = Child("Parts");
        var columns = Child("Pillars");
        foreach (var p in c.pieces)
        {
            var prefab = kit.Of(p.model);
            if (!prefab) { Debug.LogError("No prefab for " + p.model); continue; }
            var part = (Part)copy(prefab);
            part.name = p.model;
            part.transform.SetParent(parts, false);
            part.Copy(p);
            if (!pillars || p.kind is not (Kind.Box or Kind.Disc) || p.Moves && p.kind == Kind.Box || p.size.y > 2f || p.size.x < 2f) continue;
            var pillar = (GameObject)copy(kit.pillar);
            pillar.name = "Pillar";
            pillar.transform.SetParent(columns, false);
            float r = Mathf.Min(p.size.x, p.size.z) * 0.3f, top = p.pos.y - p.size.y;
            pillar.transform.position = new Vector3(p.pos.x, top + 0.02f, p.pos.z);
            pillar.transform.localScale = new Vector3(r, top + 60f, r);
        }
        for (int i = 0; i < c.spawns.Count; i++) Point(t.spawns, "Spawn " + i, c.spawns[i], c.yaws[i]);
        for (int i = 0; i < c.path.Count; i++) Point(t.way, c.cuts.Contains(i) ? "Check" : "Point", c.path[i], 0f);
        return t;

        Transform Child(string name) { var x = new GameObject(name).transform; x.SetParent(root.transform, false); return x; }
        static void Point(Transform under, string name, V3 at, float yaw) { var x = new GameObject(name).transform; x.SetParent(under, false); x.SetPositionAndRotation(at.U(), Quaternion.Euler(0f, yaw, 0f)); }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!way) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i + 1 < way.childCount; i++) Gizmos.DrawLine(way.GetChild(i).position, way.GetChild(i + 1).position);
    }
#endif
}
