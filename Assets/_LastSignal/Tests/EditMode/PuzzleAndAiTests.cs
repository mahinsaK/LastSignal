using NUnit.Framework;

namespace LastSignal.Tests
{
    public class PowerGridModelTests
    {
        static PowerGridModel StationGrid() => new PowerGridModel(4, new[]
        {
            new CircuitSpec { letter = "A", label = "FLOODLIGHTS", loadKw = 3, startsOn = true },
            new CircuitSpec { letter = "B", label = "RADIO ROOM", loadKw = 2, requiredForTransmit = true },
            new CircuitSpec { letter = "C", label = "WATER PUMP", loadKw = 2, startsOn = true },
            new CircuitSpec { letter = "D", label = "WORKSHOP", loadKw = 1, requiredForTransmit = true },
        });

        [Test]
        public void AsFound_Overloads()
        {
            var r = StationGrid().Evaluate();
            Assert.AreEqual(PowerStartOutcome.Overload, r.Outcome);
            Assert.AreEqual(5, r.LoadKw);
        }

        [Test]
        public void RadioRoomAlone_IsMissingTheAmplifierFeed()
        {
            var g = StationGrid();
            g.Set(0, false); g.Set(2, false); g.Set(1, true);
            var r = g.Evaluate();
            Assert.AreEqual(PowerStartOutcome.MissingFeed, r.Outcome);
            StringAssert.Contains("WORKSHOP", r.MissingCircuits);
        }

        [Test]
        public void RadioRoomPlusWorkshop_Succeeds_AndIsTheOnlyAnswerWithinCapacity()
        {
            var successes = 0;
            for (var mask = 0; mask < 16; mask++)
            {
                var g = StationGrid();
                for (var i = 0; i < 4; i++) g.Set(i, (mask & (1 << i)) != 0);
                if (g.Evaluate().Outcome == PowerStartOutcome.Success)
                {
                    successes++;
                    Assert.AreEqual(0b1010, mask, "Only B + D should work.");
                }
            }
            Assert.AreEqual(1, successes);
        }
    }

    public class TuningModelTests
    {
        static TuningModel Radio() => new TuningModel(26f, 29f, 0.05f, 0.2f, 26.5f, new[]
        {
            new SignalSource { frequencyMHz = 27.25f, description = "beacon", isRescueChannel = false },
            new SignalSource { frequencyMHz = 27.65f, description = "rescue", isRescueChannel = true },
        });

        [Test]
        public void Stepping_SnapsExactly_WithoutFloatDrift()
        {
            var t = Radio();
            t.Step(23);
            Assert.AreEqual(27.65f, t.FrequencyMHz, 0.0001f);
            t.Step(-1000);
            Assert.AreEqual(26f, t.FrequencyMHz, 0.0001f);
            t.Step(1000);
            Assert.AreEqual(29f, t.FrequencyMHz, 0.0001f);
        }

        [Test]
        public void Transmit_OnlyAcceptedOnTheRescueChannel()
        {
            var t = Radio();
            Assert.AreEqual(TransmitOutcome.Static, t.Transmit());
            t.SetFrequency(27.25f);
            Assert.AreEqual(TransmitOutcome.NoOperator, t.Transmit(), "The old net is a beacon, not a listener.");
            t.SetFrequency(27.65f);
            Assert.AreEqual(TransmitOutcome.Accepted, t.Transmit());
        }

        [Test]
        public void NearbyCarrier_ShowsPartialStrength_ButCannotTransmit()
        {
            var t = Radio();
            t.SetFrequency(27.55f);
            var reading = t.Read();
            Assert.That(reading.Strength, Is.GreaterThan(0f).And.LessThan(TuningModel.LockStrength));
            Assert.AreEqual(TransmitOutcome.Static, t.Transmit());
        }
    }

    public class PatrolBrainTests
    {
        static PatrolTuning Tuning() => new PatrolTuning { confirmSeconds = 1f, investigateSeconds = 3f, maxPursueSeconds = 5f, loseSightSeconds = 1f, leashRadius = 15f, arriveDistance = 1f };

        static void Run(PatrolBrain brain, float seconds, PatrolSenses senses)
        {
            for (var t = 0f; t < seconds; t += 0.1f) brain.Tick(0.1f, senses);
        }

        [Test]
        public void Notice_Investigate_Confirm_Pursue()
        {
            var brain = new PatrolBrain(Tuning());
            var seen = new PatrolSenses(true, 3f, false, false);
            brain.Tick(0.1f, seen);
            Assert.AreEqual(PatrolState.Investigate, brain.State);
            Run(brain, 1.2f, seen);
            Assert.AreEqual(PatrolState.Pursue, brain.State);
        }

        [Test]
        public void Pursuit_AlwaysEnds_EvenIfThePlayerStaysInSight()
        {
            var brain = new PatrolBrain(Tuning());
            var seen = new PatrolSenses(true, 3f, false, false);
            Run(brain, 1.5f, seen);
            Assert.AreEqual(PatrolState.Pursue, brain.State);
            Run(brain, 5.2f, seen);
            Assert.AreEqual(PatrolState.Return, brain.State);
            Assert.AreEqual("pursuit timed out", brain.LastTransitionReason);
        }

        [Test]
        public void Return_IgnoresThePlayer_UntilHome()
        {
            var brain = new PatrolBrain(Tuning());
            Run(brain, 1.5f, new PatrolSenses(true, 3f, false, false));
            brain.Tick(0.1f, new PatrolSenses(true, 3f, false, true)); // contact
            Assert.AreEqual(PatrolState.Return, brain.State);
            Run(brain, 2f, new PatrolSenses(true, 5f, false, false));
            Assert.AreEqual(PatrolState.Return, brain.State);
            brain.Tick(0.1f, new PatrolSenses(true, 0.5f, true, false));
            Assert.AreEqual(PatrolState.Patrol, brain.State);
        }

        [Test]
        public void LeavingTerritory_EndsPursuit()
        {
            var brain = new PatrolBrain(Tuning());
            Run(brain, 1.5f, new PatrolSenses(true, 3f, false, false));
            brain.Tick(0.1f, new PatrolSenses(true, 16f, false, false));
            Assert.AreEqual(PatrolState.Return, brain.State);
            Assert.AreEqual("leash limit", brain.LastTransitionReason);
        }

        [Test]
        public void Investigation_FindingNothing_ReturnsHome()
        {
            var brain = new PatrolBrain(Tuning());
            brain.Tick(0.1f, new PatrolSenses(true, 3f, false, false));
            Run(brain, 3.2f, new PatrolSenses(false, 3f, false, false));
            Assert.AreEqual(PatrolState.Return, brain.State);
        }
    }

    public class SceneValidationTests
    {
        [Test]
        public void IslandScene_HasNoValidationProblems()
        {
            var previous = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(EditorTools.LastSignalSetup.ScenePath);
            var problems = EditorTools.SceneValidator.ValidateOpenScene();
            if (!string.IsNullOrEmpty(previous) && previous != EditorTools.LastSignalSetup.ScenePath)
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(previous);
            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
