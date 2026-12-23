using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Wake.Core;

public class CourseTests
{
    static IEnumerable<int> All => Enumerable.Range(0, Profile.Courses);

    [TestCaseSource(nameof(All))]
    public void CanBeFinishedCloseToPar(int i)
    {
        var run = Bot.Solve(Sample.Course(i));
        Assert.IsTrue(run.done, $"stuck after checkpoint {run.reached}");
        Assert.GreaterOrEqual(run.time, Sample.Par(i) * 0.95f);
        Assert.GreaterOrEqual(Sample.Par(i) * 1.75f, run.time, "even its slow runs are worth silver");
    }

    [TestCaseSource(nameof(All))]
    public void EveryRingCanBeReached(int i)
    {
        var c = Sample.Course(i);
        Assert.GreaterOrEqual(c.rings, 2);
        for (int r = 0; r < c.rings; r++) Assert.IsTrue(Bot.Reaches(c, r, out _), $"ring {r}");
    }

    [Test]
    public void TheWayDoesNotCrossItself()
    {
        foreach (int i in All)
        {
            var p = Sample.Course(i).path;
            for (int a = 0; a < p.Count; a++)
                for (int b = a + 6; b < p.Count; b++)
                    Assert.IsTrue((p[a] - p[b]).Flat > 11f || System.Math.Abs(p[a].y - p[b].y) > 7f, $"course {i}: {a} and {b}");
        }
    }

    [Test]
    public void TheWakeIsSlowerThanAGoodRun()
    {
        foreach (int i in All.Where(i => Sample.Chase(i) > 0f))
            Assert.Less(Sample.Chase(i), Sample.Course(i).length / (Sample.Par(i) * 1.35f), $"course {i}");
    }

    [Test]
    public void TwentyDaysCanBeFinished()
    {
        for (int d = 0; d < 20; d++)
        {
            string line = Today.Line(20270101 + d);
            Assert.IsTrue(Bot.Solve(Weave.Make(line)).done, line);
        }
    }

    [Test] public void TheSameDayIsTheSameCourse() => Assert.AreEqual(Today.Line(20270305), Today.Line(20270305));

    [TestCase("hop4", "hop", 4, false, 0)]
    [TestCase("slider3", "slide", 3, true, 0)]
    [TestCase("arms", "arms", 0, false, 0)]
    [TestCase("bars", "bars", 0, false, 0)]
    [TestCase("cp<<", "cp", 0, false, -2)]
    [TestCase("fanr", "fan", 0, true, 0)]
    public void ReadsWords(string word, string name, int n, bool route, int turn)
    {
        Assert.IsTrue(Weave.Read(word, out string a, out int b, out bool c, out int d));
        Assert.AreEqual((name, n, route, turn), (a, b, c, d));
    }

    [Test] public void DoesNotReadNonsense() => Assert.IsFalse(Weave.Read("banana", out _, out _, out _, out _));
}

public class BodyTests
{
    static (Wake.Core.Physics, Body) On(string line) { var p = new Wake.Core.Physics(Weave.Make(line)); return (p, p.Start(0, 0f)); }
    static Happened Go(Wake.Core.Physics p, ref Body b, Keys k, float seconds)
    {
        var all = Happened.None;
        for (int i = 0; i < seconds / Wake.Core.Physics.Step; i++) { all |= p.Tick(ref b, k); k.jump = false; }
        return all;
    }

    static readonly Keys ahead = new Keys { move = new V3(0f, 0f, 1f), hold = true };

    [Test]
    public void StandsStill()
    {
        var (p, b) = On("cp end");
        Go(p, ref b, default, 1f);
        Assert.IsTrue(b.grounded);
        Assert.AreEqual(0f, b.pos.y, 0.01f);
    }

    [Test]
    public void SprintsAtTen()
    {
        var (p, b) = On("cp end");
        Go(p, ref b, ahead, 0.6f);
        Assert.AreEqual(10f, b.vel.Flat, 0.1f);
    }

    [Test]
    public void AJumpHeldIsHigher()
    {
        float Top(bool hold)
        {
            var (p, b) = On("cp end");
            Go(p, ref b, default, 0.2f);
            var k = new Keys { jump = true, hold = hold };
            float top = 0f;
            for (int i = 0; i < 120; i++) { p.Tick(ref b, k); k.jump = false; top = System.Math.Max(top, b.pos.y); }
            return top;
        }
        Assert.Greater(Top(true), 2.6f);
        Assert.Less(Top(false), 1.6f);
    }

    [Test]
    public void SlidingIsFasterThanSprinting()
    {
        var (p, b) = On("cp end");
        Go(p, ref b, ahead, 0.4f);
        var k = ahead;
        k.slide = true;
        Assert.IsTrue(Go(p, ref b, k, 0.1f).HasFlag(Happened.Slide));
        Assert.Greater(b.vel.Flat, 12f);
        Assert.Less(b.Height, 1f);
    }

    [Test]
    public void FallsOffTheEdge()
    {
        var (p, b) = On("hop4 end");
        Go(p, ref b, ahead, 3f);
        Assert.Less(b.pos.y, p.Course.Low(0));
    }
}

public class ProfileTests
{
    [Test] public void Times() { Assert.AreEqual("1:05.32", Clock.Text(65.325f)); Assert.AreEqual("-:--.--", Clock.Text(0f)); Assert.AreEqual("-0.64", Clock.Delta(-0.645f)); Assert.AreEqual("+12.10", Clock.Delta(12.1f)); }

    [TestCase(11f, Medal.Wake)]
    [TestCase(13f, Medal.Gold)]
    [TestCase(17f, Medal.Silver)]
    [TestCase(30f, Medal.Bronze)]
    [TestCase(0f, Medal.None)]
    public void Medals(float time, Medal m) => Assert.AreEqual(m, Clock.For(time, 10f));

    [Test]
    public void KeepsOnlyBetterRuns()
    {
        var p = new Profile();
        Assert.IsTrue(p.Keep(0, 20f, 1, new[] { 5f, 20f }));
        Assert.IsFalse(p.Keep(0, 21f, 2, new[] { 4f, 21f }));
        Assert.AreEqual(20f, p.best[0]);
        Assert.AreEqual(3, p.rings[0]);
        Assert.AreEqual(5f, p.splits[0]);
        Assert.IsTrue(p.Open(1));
        Assert.IsFalse(p.Open(2));
    }

    [Test]
    public void ACupGivesEveryPoint()
    {
        var c = new Cup(0, 1);
        for (int i = 0; i < 4; i++) c.Score(12f, 10f, 5u);
        Assert.IsTrue(c.Over);
        Assert.AreEqual(31 * 4, c.points.Sum());
        Assert.AreEqual(0, c.Table()[0]);
    }

    [Test]
    public void EveryTrophyCanBeWon()
    {
        var p = new Profile { runs = 999, finishes = 999, clean = 99, flawless = 20, escapes = 9, caught = 10, dailies = 9, built = 1, walls = 999, rails = 999, hooks = 999, metres = 50000f };
        for (int i = 0; i < Profile.Courses; i++) { p.best[i] = 1f; p.rings[i] = 7; }
        for (int i = 0; i < 5; i++) p.cups[i] = 3;
        for (int i = 0; i < Profile.Courses; i++) Feats.Par[i] = 10f;
        Feats.AllRings = p.Rings;
        Assert.AreEqual(Feats.All.Length, Feats.Check(p).Count);
        Assert.AreEqual(Feats.All.Length, Feats.All.Select(f => f.Name).Distinct().Count());
    }
}
