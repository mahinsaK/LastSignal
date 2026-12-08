using NUnit.Framework;

namespace LastSignal.Tests
{
    /// <summary>Behaviour of the session stores that protect against duplicated or lost progress.</summary>
    public class InventoryStateTests
    {
        [Test]
        public void TryConsume_WhenAnyRequirementMissing_RemovesNothing()
        {
            var inv = new InventoryState();
            inv.Add("item.cable");
            var ok = inv.TryConsume(new[] { new ItemCost("item.cable", 1), new ItemCost("item.module", 1) });
            Assert.IsFalse(ok);
            Assert.AreEqual(1, inv.Count("item.cable"), "A failed repair must not eat the parts the player did have.");
        }

        [Test]
        public void TryConsume_SameItemListedTwice_ChecksTheTotal()
        {
            var inv = new InventoryState();
            inv.Add("item.kit");
            Assert.IsFalse(inv.TryConsume(new[] { new ItemCost("item.kit", 1), new ItemCost("item.kit", 1) }));
            Assert.AreEqual(1, inv.Count("item.kit"));
        }

        [Test]
        public void TryConsume_CannotSpendTheSameComponentTwice()
        {
            var inv = new InventoryState();
            inv.Add("item.module");
            Assert.IsTrue(inv.TryConsume(new[] { new ItemCost("item.module", 1) }));
            Assert.IsFalse(inv.TryConsume(new[] { new ItemCost("item.module", 1) }));
            Assert.IsFalse(inv.Has("item.module"));
            CollectionAssert.IsEmpty(inv.ItemIdsInPickupOrder);
        }

        [Test]
        public void Missing_ReportsShortfall()
        {
            var inv = new InventoryState();
            inv.Add("item.kit");
            var missing = inv.Missing(new[] { new ItemCost("item.kit", 3) });
            Assert.AreEqual(1, missing.Count);
            Assert.AreEqual(2, missing[0].Count);
        }
    }

    public class ProgressionStateTests
    {
        [Test]
        public void Set_IsIdempotent_AndNotifiesOnce()
        {
            var progression = new ProgressionState();
            var notifications = 0;
            progression.FactSet += _ => notifications++;
            Assert.IsTrue(progression.Set("station.power_on"));
            Assert.IsFalse(progression.Set("station.power_on"));
            Assert.AreEqual(1, notifications);
            Assert.AreEqual(1, progression.FactsInOrder.Count);
        }

        [Test]
        public void SessionVersion_AdvancesOnEveryCommittedChange()
        {
            var session = new SessionState(new SurvivalSettings());
            var v0 = session.Version;
            session.Inventory.Add("a");
            session.Progression.Set("f");
            session.Journal.Add("c");
            session.Journal.Add("c"); // duplicate: no change
            Assert.AreEqual(v0 + 3, session.Version);
        }
    }

    public class ObjectiveTests
    {
        [Test]
        public void Objective_VisibilityAndCompletion_FollowFacts()
        {
            var diagnosed = FactDefinition.Create("station.diagnosed");
            var power = FactDefinition.Create("station.power_on");
            var objective = ObjectiveDefinition.Create("obj.power", "Start the generator", power, diagnosed);
            var progression = new ProgressionState();
            Assert.IsFalse(objective.IsVisible(progression));
            progression.Set(diagnosed);
            Assert.IsTrue(objective.IsVisible(progression));
            Assert.IsFalse(objective.IsComplete(progression));
            progression.Set(power);
            Assert.IsTrue(objective.IsComplete(progression));
        }

        [Test]
        public void GameConfig_Validate_FindsDuplicateIdsAndMissingRescueFact()
        {
            var a = FactDefinition.Create("dup");
            var b = FactDefinition.Create("dup");
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            config.Configure(new SurvivalSettings(), new ObjectiveDefinition[0], new[] { a, b }, new ItemDefinition[0], new ClueDefinition[0], null, "");
            var problems = config.Validate();
            Assert.That(problems, Has.Some.Contains("Duplicate Fact id 'dup'"));
            Assert.That(problems, Has.Some.Contains("rescueFact"));
        }
    }

    public class SurvivalStateTests
    {
        [Test]
        public void Sprinting_DrainsStamina_ThenLocksUntilRecovered()
        {
            var settings = new SurvivalSettings { maxStamina = 100, sprintDrainPerSecond = 50, staminaRegenPerSecond = 50, staminaRegenDelay = 0f, minStaminaToSprint = 25 };
            var s = new SurvivalState(settings);
            Assert.IsTrue(s.TickStamina(1f, true, true));
            Assert.IsTrue(s.TickStamina(1f, true, true));
            Assert.IsTrue(s.Exhausted);
            Assert.IsFalse(s.TickStamina(0.2f, true, true), "Exhausted survivor cannot sprint.");
            s.TickStamina(0.4f, false, true); // regen to >= 25
            Assert.IsFalse(s.Exhausted);
            Assert.IsTrue(s.TickStamina(0.01f, true, true));
        }

        [Test]
        public void Sprint_RequiresMovement()
        {
            var s = new SurvivalState(new SurvivalSettings());
            Assert.IsFalse(s.TickStamina(1f, true, false));
            Assert.AreEqual(s.MaxStamina, s.Stamina);
        }

        [Test]
        public void Collapse_RecoversToConfiguredFraction()
        {
            var s = new SurvivalState(new SurvivalSettings { maxHealth = 100, respawnHealthFraction = 0.6f });
            s.Damage(250f, 0f);
            Assert.IsTrue(s.IsCollapsed);
            Assert.AreEqual(0f, s.Health);
            s.RestoreAfterCollapse();
            Assert.AreEqual(60f, s.Health, 0.001f);
            Assert.AreEqual(s.MaxStamina, s.Stamina);
        }

        [Test]
        public void Heal_IsClampedAndReportsAmount()
        {
            var s = new SurvivalState(new SurvivalSettings { maxHealth = 100 });
            s.Damage(10f, 0f);
            Assert.AreEqual(10f, s.Heal(40f), 0.001f);
            Assert.AreEqual(100f, s.Health);
        }
    }
}
