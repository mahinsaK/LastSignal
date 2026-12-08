using UnityEditor;
using UnityEngine;

namespace LastSignal.EditorTools
{
    /// <summary>
    /// The prototype's definition assets (facts, items, clues, objectives, GameConfig). Each asset is created only if
    /// it is missing, so text edited by the team in the Inspector is never overwritten by rerunning setup.
    /// All story text here is short placeholder writing for the working story direction.
    /// </summary>
    internal sealed class ContentDefinitions
    {
        const string Data = BuildKit.Root + "/Data";

        public FactDefinition CampInvestigated, BridgeRestored, Diagnosed, ModuleInstalled, CableInstalled, PowerOn, GateOpen, Transmitted;
        public ItemDefinition Crank, Module, Cable, FirstAid;
        public ClueDefinition Recording, CampNote, Floodlight, AbandonedPack, CacheTag, Logbook, Wiring, GeneratorPlate;
        public GameConfig Config;

        public static ContentDefinitions CreateOrLoad()
        {
            var c = new ContentDefinitions();
            c.CampInvestigated = Fact("camp.investigated", "The survivor has examined evidence at the camp.");
            c.BridgeRestored = Fact("bridge.restored", "The bridge is winched back onto its south anchor.");
            c.Diagnosed = Fact("station.diagnosed", "The survivor inspected the station and knows its faults.");
            c.ModuleInstalled = Fact("station.module_installed", "Transceiver module is in rack slot 2.");
            c.CableInstalled = Fact("station.cable_installed", "Generator output lead is connected.");
            c.PowerOn = Fact("station.power_on", "Generator running within capacity with transmit circuits fed.");
            c.GateOpen = Fact("shortcut.gate_open", "East ridge gate opened from the station side.");
            c.Transmitted = Fact("radio.transmitted", "Rescue net answered the transmission. Ends the run.");

            c.Crank = Item("item.winch_crank", "Winch crank", "A heavy iron crank handle for the bridge winch.", ItemKind.RepairPart);
            c.Module = Item("item.transceiver_module", "Transceiver amp module", "Spare amplifier module for the station radio rack.", ItemKind.RepairPart);
            c.Cable = Item("item.power_cable", "Station power lead", "Armoured generator lead stencilled KESTREL RELAY.", ItemKind.RepairPart);
            c.FirstAid = Item("item.first_aid", "First-aid kit", "Bandages and antiseptic. Press [H] to use (+40 health).", ItemKind.Consumable, 40f);

            c.Recording = Clue("clue.camp_recording", "Cassette: the last call", ClueKind.Recording,
                "Tape label: 'RELAY - night of the storm'",
                "(Hiss.)\n\n\"...Mayday, mayday. This is Kestrel Relay Station. Three persons... the generator keeps tripping, I'm on battery now.\n\nThe rescue net has moved off two-seven-two-five. They're on two-seven-six-\"\n\n(The tape cuts out. The rest is blank.)");
            c.CampNote = Clue("clue.camp_note", "Note under a mug", ClueKind.Note,
                "Hurried handwriting",
                "Tomas -\n\nTook the station's generator lead down here to run the beach floodlight. If a boat sees the light we won't need the radio.\n\nThe bridge slipped its south anchor in the storm. The winch crank is in the supply crate. Don't cross until it's wound back.\n\n- Mira");
            c.Floodlight = Clue("clue.camp_floodlight", "Floodlight aimed at the sea", ClueKind.Evidence,
                "A floodlight on a tripod",
                "The lamp is burnt out. The fuel drum beside it is empty.\n\nIts armoured lead is stencilled KESTREL RELAY - GENERATOR OUTPUT. Someone kept this light burning for a boat.\n\nThe lead itself is still good.");
            c.AbandonedPack = Clue("clue.camp_pack", "A half-packed bag", ClueKind.Evidence,
                "Dropped beside the table",
                "Clothes stuffed in, a passport on top, the zip left open. Footprints run down to the waterline and stop.\n\nWhoever was here left in a hurry, by boat, and didn't come back for anything.");
            c.CacheTag = Clue("clue.cache_tag", "Tag on the cache crate", ClueKind.Note,
                "Stencilled tag",
                "OPERATOR'S CACHE\n\nSpare AMP / transceiver module for RACK SLOT 2.\nFragile. Carry upright.");
            c.Logbook = Clue("clue.station_logbook", "Station logbook", ClueKind.Note,
                "Last pages",
                "Day 12 - Storm warning. Coast notice: the rescue net MOVES from 27.25 MHz to 27.65 MHz from tonight. The old net is left running as an automated beacon only.\n\nDay 13 - Generator trips whenever the pump and the floodlights run together. Mira took the lead to the beach.\n\nDay 14 - (blank)");
            c.Wiring = Clue("clue.station_wiring", "Wiring sketch", ClueKind.Note,
                "Pinned to the wall",
                "Since the storm the transmitter AMPLIFIER is fed from the WORKSHOP line (D), not the radio room.\n\nRadio room (B) alone = receive only.\nTo TRANSMIT you need the radio room AND the amplifier feed.\n\nThe generator can't carry everything. Its limit is on its plate.");
            c.GeneratorPlate = Clue("clue.generator_plate", "Generator plate", ClueKind.Evidence,
                "Stamped metal plate",
                "GENERATOR G-4\nCONTINUOUS OUTPUT: 4 kW\n\nOverload trips the start relay.");

            var objectives = new[]
            {
                Objective("obj.investigate_camp", "Search the abandoned camp for clues", c.CampInvestigated),
                Objective("obj.restore_bridge", "Get the bridge across the ravine working", c.BridgeRestored, c.CampInvestigated),
                Objective("obj.reach_station", "Head for the radio mast and inspect the station", c.Diagnosed, c.BridgeRestored),
                Objective("obj.install_module", "Install a transceiver module in the radio rack", c.ModuleInstalled, c.Diagnosed),
                Objective("obj.connect_power", "Reconnect the generator's power lead", c.CableInstalled, c.Diagnosed),
                Objective("obj.restore_power", "Start the generator without overloading it", c.PowerOn, c.Diagnosed),
                Objective("obj.transmit", "Tune the radio to the rescue net and call for help", c.Transmitted, c.PowerOn, c.ModuleInstalled),
            };

            c.Config = BuildKit.LoadOrCreate($"{Data}/GameConfig.asset", () =>
            {
                var config = ScriptableObject.CreateInstance<GameConfig>();
                config.Configure(new SurvivalSettings(), objectives,
                    new[] { c.CampInvestigated, c.BridgeRestored, c.Diagnosed, c.ModuleInstalled, c.CableInstalled, c.PowerOn, c.GateOpen, c.Transmitted },
                    new[] { c.Crank, c.Module, c.Cable, c.FirstAid },
                    new[] { c.Recording, c.CampNote, c.Floodlight, c.AbandonedPack, c.CacheTag, c.Logbook, c.Wiring, c.GeneratorPlate },
                    c.Transmitted,
                    "A boat accident. You wake on a beach with nothing but what you're wearing.\n\nInland, a radio mast stands against the sky. Find out what happened here, and get a signal out.");
                config.ConfigureEnding("LIVE - Rescue Coordination", new[]
                {
                    "...Kestrel Relay, Kestrel Relay, this is Rescue Coordination. We read you. Say again, over.",
                    "Copy, survivor at Kestrel Relay. We have your position from the station callsign.",
                    "That station went silent two weeks ago. We had stopped listening on the old net. Good thing you found the new one.",
                    "A patrol boat is diverting to you now. Make for the beach at first light. You're going home.",
                });
                return config;
            });
            EditorUtility.SetDirty(c.Config);
            return c;
        }

        static FactDefinition Fact(string id, string description) =>
            BuildKit.LoadOrCreate($"{Data}/Facts/{id}.asset", () => FactDefinition.Create(id, description));

        static ItemDefinition Item(string id, string name, string description, ItemKind kind, float heal = 0f) =>
            BuildKit.LoadOrCreate($"{Data}/Items/{id}.asset", () =>
            {
                var item = ItemDefinition.Create(id, name, kind, heal);
                item.Configure(id, name, description, kind, heal);
                return item;
            });

        static ClueDefinition Clue(string id, string title, ClueKind kind, string header, string body) =>
            BuildKit.LoadOrCreate($"{Data}/Clues/{id}.asset", () => ClueDefinition.Create(id, title, kind, body, header));

        static ObjectiveDefinition Objective(string id, string text, FactDefinition complete, params FactDefinition[] show) =>
            BuildKit.LoadOrCreate($"{Data}/Objectives/{id}.asset", () => ObjectiveDefinition.Create(id, text, complete, show));
    }
}
