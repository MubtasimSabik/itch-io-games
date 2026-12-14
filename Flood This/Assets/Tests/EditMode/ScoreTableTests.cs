using NUnit.Framework;
using Rules;

namespace Tests.EditMode
{
    public class ScoreTableTests
    {
        [Test]
        public void Add_KeepsLongestSurvivalFirst()
        {
            var table = new ScoreTable();
            table.Add("AAAA / BBBB", 30f);
            table.Add("CCCC / DDDD", 90f);
            table.Add("EEEE / FFFF", 60f);

            Assert.AreEqual(new[] { 90f, 60f, 30f }, Times(table));
            Assert.AreEqual(90f, table.Best);
        }

        [Test]
        public void Add_OnATie_OlderScoreStaysAhead()
        {
            var table = new ScoreTable();
            table.Add("OLD", 45f);
            table.Add("NEW", 45f);

            Assert.AreEqual("OLD", table.Entries[0].name);
            Assert.AreEqual("NEW", table.Entries[1].name);
        }

        [Test]
        public void Add_PastTheCap_DropsTheShortestTimes()
        {
            var table = new ScoreTable();
            for (var i = 1; i <= ScoreTable.MaxEntries; i++)
                table.Add("P" + i, i);

            table.Add("TOO SHORT", 0.5f);
            table.Add("TOP", 100f);

            Assert.AreEqual(ScoreTable.MaxEntries, table.Entries.Count);
            Assert.AreEqual("TOP", table.Entries[0].name);
            Assert.AreEqual(2f, table.Entries[ScoreTable.MaxEntries - 1].time);
        }

        [Test]
        public void Json_RoundTripKeepsEveryEntry()
        {
            var table = new ScoreTable();
            table.Add("AAAA / BBBB", 123.4f);
            table.Add("CCCC / DDDD", 56.7f);

            var loaded = ScoreTable.FromJson(table.ToJson());

            Assert.AreEqual(2, loaded.Entries.Count);
            Assert.AreEqual("AAAA / BBBB", loaded.Entries[0].name);
            Assert.AreEqual(123.4f, loaded.Entries[0].time);
            Assert.AreEqual(56.7f, loaded.Entries[1].time);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json at all")]
        [TestCase("{\"something\":\"else\"}")]
        public void FromJson_MissingOrBadData_GivesAnEmptyTable(string json)
        {
            var loaded = ScoreTable.FromJson(json);

            Assert.AreEqual(0, loaded.Entries.Count);
            Assert.AreEqual(0f, loaded.Best);
        }

        [Test]
        public void FromJson_OutOfOrderOrOversizedData_IsSortedAndCapped()
        {
            var json = "{\"entries\":[";
            for (var i = 0; i < ScoreTable.MaxEntries + 5; i++)
                json += (i > 0 ? "," : "") + "{\"name\":\"P" + i + "\",\"time\":" + i + "}";
            json += "]}";

            var loaded = ScoreTable.FromJson(json);

            Assert.AreEqual(ScoreTable.MaxEntries, loaded.Entries.Count);
            Assert.AreEqual(ScoreTable.MaxEntries + 4f, loaded.Best);
        }

        private static float[] Times(ScoreTable table)
        {
            var times = new float[table.Entries.Count];
            for (var i = 0; i < times.Length; i++) times[i] = table.Entries[i].time;
            return times;
        }
    }
}
