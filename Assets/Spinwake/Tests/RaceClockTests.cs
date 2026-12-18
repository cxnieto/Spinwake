using NUnit.Framework;

public class RaceClockTests
{
    [TestCase(0f, "0:00.00")]
    [TestCase(9.5f, "0:09.50")]
    [TestCase(75.257f, "1:15.25")]
    [TestCase(-1f, "-:--.--")]
    [TestCase(float.PositiveInfinity, "-:--.--")]
    [TestCase(float.NaN, "-:--.--")]
    public void Formats(float seconds, string expected)
    {
        Assert.AreEqual(expected, RaceClock.Format(seconds));
    }

    [TestCase(-0.64f, "-0.64")]
    [TestCase(1.5f, "+1.50")]
    [TestCase(0f, "+0.00")]
    [TestCase(-62.25f, "-1:02.25")]
    public void Deltas(float seconds, string expected)
    {
        Assert.AreEqual(expected, RaceClock.Delta(seconds));
    }

    [Test]
    public void FirstFinishIsAlwaysARecord()
    {
        Assert.IsTrue(RaceClock.IsRecord(80f, 0f));
    }

    [Test]
    public void OnlyFasterTimesAreRecords()
    {
        Assert.IsTrue(RaceClock.IsRecord(70f, 80f));
        Assert.IsFalse(RaceClock.IsRecord(90f, 80f));
        Assert.IsFalse(RaceClock.IsRecord(0f, 80f));
    }

    [TestCase(50f, "Gold")]
    [TestCase(70f, "Silver")]
    [TestCase(120f, "Bronze")]
    public void Medals(float seconds, string medal)
    {
        Assert.AreEqual(medal, RaceClock.Medal(seconds, 55f, 80f));
    }

    [TestCase(0, 0)]
    [TestCase(0b101, 2)]
    [TestCase(0b111, 3)]
    public void CountsRoutes(int mask, int expected)
    {
        Assert.AreEqual(expected, RaceClock.Count(mask));
    }
}
