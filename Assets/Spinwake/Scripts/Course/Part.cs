using Wake.Core;
using UnityEngine;

/// A piece standing in a scene. The rules read it from here, so moving it in the editor moves it in the game.
public class Part : MonoBehaviour
{
    public Kind kind;
    [Tooltip("Width, height and depth; the top is at the pivot")] public Vector3 size = Vector3.one;
    [Tooltip("How far it slides to each side")] public Vector3 travel;
    public float spin, period, phase, power;
    public int index;
    [Tooltip("What stretches when size changes"), SerializeField] Transform stretch;
    [Tooltip("What swings or turns"), SerializeField] Transform swing;

    Piece piece;
    Vector3 home;
    bool gone;

    public Piece Piece
    {
        get
        {
            if (piece != null) return piece;
            home = transform.position;
            return piece = new Piece { kind = kind, model = name, pos = home.V(), yaw = transform.eulerAngles.y, size = size.V(), travel = travel.V(), spin = spin, period = period, phase = phase, power = power, index = index };
        }
    }

    public void Copy(Piece p)
    {
        (kind, size, travel, spin, period, phase, power, index) = (p.kind, p.size.U(), p.travel.U(), p.spin, p.period, p.phase, p.power, p.index);
        transform.SetPositionAndRotation(p.pos.U(), Quaternion.Euler(0f, p.yaw, 0f));
        Stretch();
    }

    void Stretch()
    {
        if (!stretch) return;
        bool deck = name.StartsWith("Deck");
        stretch.localScale = new Vector3(deck ? size.x : 1f, 1f, size.z);
        if (kind == Kind.Rail) stretch.localScale = new Vector3(1f, 1f, size.z);
    }

#if UNITY_EDITOR
    void OnValidate() => Stretch();
#endif

    public void Show(float time)
    {
        var p = Piece;
        if (kind == Kind.Hammer) { swing.localRotation = Quaternion.Euler(0f, 0f, p.Swing(time)); return; }
        if (p.Moves) transform.SetPositionAndRotation(p.At(time).U(), Quaternion.Euler(0f, p.YawAt(time), 0f));
        else if (swing) swing.localRotation = Quaternion.Euler(0f, time * (kind == Kind.Fan ? 500f : 60f), 0f);
    }

    /// Seconds since somebody stepped on it, or a negative number.
    public void Crack(float age)
    {
        if (age < 0f) { if (gone) { gone = false; transform.position = home; } return; }
        gone = true;
        float drop = Mathf.Max(0f, age - 0.55f);
        transform.position = home + (age < 0.55f ? Random.insideUnitSphere * 0.04f : Vector3.down * (drop * drop * 12f));
    }

    public void Take(bool on) => gameObject.SetActive(!on);
}

public static class Vectors
{
    public static Vector3 U(this V3 v) => new(v.x, v.y, v.z);
    public static V3 V(this Vector3 v) => new(v.x, v.y, v.z);
}
