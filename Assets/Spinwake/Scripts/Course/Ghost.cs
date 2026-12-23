using Wake.Core;
using UnityEngine;

/// Plays a recorded run with a see-through runner.
public class Ghost : MonoBehaviour
{
    [SerializeField, Tooltip("Two steps, jump and slide")] GameObject[] poses;
    [SerializeField] new TextMesh tag;

    Tape tape;
    float stretch = 1f, far;

    public void Play(Tape t, float slower, Color color, string who)
    {
        tape = t;
        stretch = slower;
        gameObject.SetActive(t != null && t.Count > 1);
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        foreach (var p in poses) p.GetComponentInChildren<Renderer>(true).SetPropertyBlock(block);
        tag.text = who;
        tag.color = new Color(color.r, color.g, color.b, 1f);
        far = 0f;
    }

    public void Stop() { tape = null; gameObject.SetActive(false); }

    public void Show(float time, Vector3 eye)
    {
        if (tape == null) return;
        bool on = tape.Read(time / stretch, out var at, out float yaw, out var pose);
        var next = at.U();
        far += (next - transform.position).magnitude;
        transform.SetPositionAndRotation(next, Quaternion.Euler(0f, yaw, 0f));
        bool close = (next - eye).sqrMagnitude < 4f;
        int show = !on || close ? -1 : pose == Stance.Slide ? 3 : pose == Stance.Air ? 2 : (int)(far * 0.75f) % 2;
        for (int i = 0; i < poses.Length; i++) if (poses[i].activeSelf != (i == show)) poses[i].SetActive(i == show);
        tag.gameObject.SetActive(show >= 0);
        if (show >= 0) tag.transform.rotation = Quaternion.LookRotation(tag.transform.position - eye);
    }
}
