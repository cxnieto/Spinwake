using UnityEditor;
using Wake.Core;

/// The tests run on the same cards as the game.
static class Sample
{
    static Catalog all;
    static CourseCard Card(int i) => (all ? all : all = AssetDatabase.LoadAssetAtPath<Catalog>("Assets/Spinwake/Data/Catalog.asset")).Course(i);
    public static Wake.Core.Course Course(int i) => Weave.Make(Card(i).line);
    public static float Par(int i) => Card(i).par;
    public static float Chase(int i) => Card(i).chase;
}
