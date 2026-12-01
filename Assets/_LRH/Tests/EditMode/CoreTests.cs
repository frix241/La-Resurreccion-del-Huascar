using System;
using System.Threading;
using LRH.Core;
using NUnit.Framework;

namespace LRH.Tests
{
    public sealed class CoreTests
    {
        [TestCase(1, Difficulty.Easy, 180)]
        [TestCase(2, Difficulty.Easy, 180)]
        [TestCase(3, Difficulty.Easy, 300)]
        [TestCase(1, Difficulty.Normal, 120)]
        [TestCase(2, Difficulty.Normal, 120)]
        [TestCase(3, Difficulty.Normal, 240)]
        [TestCase(1, Difficulty.Hard, 90)]
        [TestCase(2, Difficulty.Hard, 90)]
        [TestCase(3, Difficulty.Hard, 180)]
        public void EachMission_ExpiresAtItsDifficultyLimit(int number, Difficulty difficulty, int seconds)
        {
            var settings = DifficultySettings.For(difficulty);
            var mission = new Mission(number, Campaign.Get(number).CreateObjective(), settings.TimeLimitFor(number));
            Assert.AreEqual(seconds, mission.RemainingSeconds);
            mission.AdvanceTime(seconds - .5);
            mission.Resolve();
            Assert.AreEqual(MissionState.Playing, mission.State);
            mission.AdvanceTime(.5);
            mission.Resolve();
            Assert.AreEqual(0, mission.RemainingSeconds);
            Assert.AreEqual(MissionFailure.TimeExpired, mission.FailureReason);
        }

        [Test] public void TimeExpiry_WinsOverObjectiveCompletedAtDeadlineAndNotifiesOnce()
        {
            var mission = new Mission(1, new EliminateObjective("patrol"), 1);
            int notifications = 0;
            mission.Finished += state => notifications++;
            mission.AdvanceTime(1);
            mission.Destroy("patrol");
            mission.Resolve();
            mission.Resolve();
            Assert.AreEqual(MissionState.Defeat, mission.State);
            Assert.AreEqual(MissionFailure.TimeExpired, mission.FailureReason);
            Assert.AreEqual(1, notifications);
        }

        [Test] public void CompletedMission_StopsClockAndCannotBecomeTimeoutDefeat()
        {
            var mission = new Mission(1, new EliminateObjective("patrol"), 2);
            mission.AdvanceTime(1);
            mission.Destroy("patrol");
            mission.Resolve();
            mission.AdvanceTime(100);
            mission.Resolve();
            Assert.AreEqual(MissionState.Victory, mission.State);
            Assert.AreEqual(1, mission.RemainingSeconds);
        }

        [TestCase(0)] [TestCase(-1)] [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)]
        public void InvalidTimeLimit_IsRejected(double seconds)
        { Assert.Throws<ArgumentOutOfRangeException>(() => new Mission(1, new EliminateObjective("x"), seconds)); }

        [TestCase(-1)] [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)]
        public void InvalidElapsedTime_DoesNotChangeClock(double seconds)
        {
            var mission = new Mission(1, new EliminateObjective("x"), 5);
            Assert.Throws<ArgumentOutOfRangeException>(() => mission.AdvanceTime(seconds));
            Assert.AreEqual(5, mission.RemainingSeconds);
        }

        [Test] public void Difficulty_IncreasesEnemyPressureAndPreservesEasyStats()
        {
            var easy = DifficultySettings.For(Difficulty.Easy);
            var normal = DifficultySettings.For(Difficulty.Normal);
            var hard = DifficultySettings.For(Difficulty.Hard);
            Assert.AreEqual(1, easy.EnemyHealth);
            Assert.AreEqual(1, easy.EnemyDamage);
            Assert.AreEqual(1, easy.EnemySpeed);
            Assert.AreEqual(1, easy.EnemyCooldown);
            Assert.Greater(hard.EnemyHealth, normal.EnemyHealth);
            Assert.Greater(normal.EnemyHealth, easy.EnemyHealth);
            Assert.Greater(hard.EnemyDamage, normal.EnemyDamage);
            Assert.Greater(normal.EnemyDamage, easy.EnemyDamage);
            Assert.Greater(hard.EnemySpeed, normal.EnemySpeed);
            Assert.Greater(normal.EnemySpeed, easy.EnemySpeed);
            Assert.Less(hard.EnemyCooldown, normal.EnemyCooldown);
            Assert.Less(normal.EnemyCooldown, easy.EnemyCooldown);
            Assert.Throws<ArgumentOutOfRangeException>(() => DifficultySettings.For((Difficulty)99));
        }

        [Test] public void Campaign_CreatesFreshObjectivesForEveryAttempt()
        {
            var first = Campaign.Get(3).CreateObjective();
            first.Destroy("battery1"); first.Destroy("battery2");
            Assert.IsTrue(first.Complete);
            Assert.IsFalse(Campaign.Get(3).CreateObjective().Complete);
        }

        [Test] public void Damage_25_ReducesHealthTo75()
        { var health = new Health(100); health.TakeDamage(25); Assert.AreEqual(75, health.Current); }

        [Test] public void Overkill_DeathIsNotifiedOnlyOnce()
        { var health = new Health(50); int calls = 0; health.Died += () => calls++; health.TakeDamage(90); health.TakeDamage(1); Assert.AreEqual(0, health.Current); Assert.AreEqual(1, calls); }

        [Test] public void InvalidMaximum_IsRejected()
        { Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0)); }

        [Test] public void NegativeDamage_LeavesHealthUnchanged()
        { var health = new Health(50); Assert.Throws<ArgumentOutOfRangeException>(() => health.TakeDamage(-1)); Assert.AreEqual(50, health.Current); }

        [Test] public void Patrol_OutsideRange_ChasesWithoutFiring()
        { var result = new ChaseStrategy().Decide(12, 5); Assert.AreEqual(1f, result.Throttle); Assert.IsFalse(result.Fire); }

        [Test] public void Patrol_InsideRange_StopsAndFires()
        { var result = new ChaseStrategy().Decide(3, 5); Assert.AreEqual(0f, result.Throttle); Assert.IsTrue(result.Fire); }

        [Test] public void SimultaneousDestruction_PrioritizesPlayerDefeat()
        { var mission = new Mission(1, new EliminateObjective("patrol")); mission.Destroy("patrol"); mission.KillPlayer(); mission.Resolve(); Assert.AreEqual(MissionState.Defeat, mission.State); }

        [Test] public void SaveRoundtrip_UnlocksNextMission()
        { var progress = new Progress(); progress.Complete(1); Assert.AreEqual(2, Progress.FromJson(progress.ToJson()).HighestUnlocked); }

        [Test] public void InvalidSave_ResetsToFirstMission()
        { Assert.AreEqual(1, Progress.FromJson("{not json}").HighestUnlocked); }

        [Test] public void Cancellation_StopsBackgroundReport()
        {
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                // Block synchronously on this already-cancelled task: Assert.ThrowsAsync in a
                // Unity EditMode void test deadlocks the batchmode runner.
                var task = CombatReporter.AnalyzeAsync(new[] { new CombatEvent(1, false) }, cts.Token);
                // Catch (not Throws) accepts the TaskCanceledException derived type.
                Assert.Catch<OperationCanceledException>(() => task.GetAwaiter().GetResult());
            }
        }
    }
}
