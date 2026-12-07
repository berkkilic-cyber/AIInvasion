using NUnit.Framework;

namespace RogueAI.Tests
{
    /// <summary>The daily streak sums (StreakLogic).</summary>
    public class StreakTests
    {
        [Test]
        public void TheCapHoldsAtThirty()
        {
            StreakLogic.State state = new StreakLogic.State();
            StreakLogic.Result result = new StreakLogic.Result();
            for (int day = 1000; day < 1040; day++)
            {
                result = StreakLogic.Open(state, day, 1, 30, 3);
                state = result.state;
            }
            Assert.AreEqual(30, state.bonus);
            Assert.AreEqual(40, state.days);
            Assert.AreEqual("max", result.change);
        }

        [Test]
        public void MissedDaysTakeThreeEachAndNeverGoBelowZero()
        {
            StreakLogic.State seven = new StreakLogic.State { lastDay = 1000, days = 7, bonus = 7 };

            StreakLogic.Result one = StreakLogic.Open(seven, 1002, 1, 30, 3); // one day missed
            Assert.AreEqual(4, one.state.bonus);
            Assert.AreEqual("down", one.change);

            StreakLogic.Result two = StreakLogic.Open(seven, 1003, 1, 30, 3); // two days missed
            Assert.AreEqual(1, two.state.bonus);

            StreakLogic.Result many = StreakLogic.Open(seven, 1400, 1, 30, 3); // a year away
            Assert.AreEqual(0, many.state.bonus);
        }

        [Test]
        public void AClockSetBackChangesNothing()
        {
            StreakLogic.State seven = new StreakLogic.State { lastDay = 1000, days = 7, bonus = 7 };
            StreakLogic.Result result = StreakLogic.Open(seven, 990, 1, 30, 3);
            Assert.IsFalse(result.updated);
            Assert.AreEqual(7, result.state.bonus);
            Assert.AreEqual(7, result.state.days);
            Assert.AreEqual(1000, result.state.lastDay);
        }
    }
}
