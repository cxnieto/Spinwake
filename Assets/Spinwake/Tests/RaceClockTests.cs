using NUnit.Framework;

public class RaceClockTests
{
    [TestCase(0f, "00:00.00")]
    [TestCase(9.5f, "00:09.50")]
    [TestCase(75.257f, "01:15.25")]
    [TestCase(-1f, "--:--.--")]
    [TestCase(float.PositiveInfinity, "--:--.--")]
    public void Formats(float seconds, string expected)
    {
        Assert.AreEqual(expected, RaceClock.Format(seconds));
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
    }

    [TestCase(50f, "Gold")]
    [TestCase(70f, "Silver")]
    [TestCase(120f, "Bronze")]
    public void Medals(float seconds, string medal)
    {
        Assert.AreEqual(medal, RaceClock.Medal(seconds, 55f, 80f));
    }
}
