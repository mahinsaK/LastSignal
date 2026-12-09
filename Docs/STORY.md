# Story: working assumptions

These are working assumptions, not final lore. Every line of in-game text is a placeholder and can be rewritten in `Editor/ContentDefinitions.cs`.

- **Premise:** after a boat accident you wake alone on the beach. A radio mast stands inland.
- **What happened:** the island held a small relay station, *Kestrel Relay*, crewed by Mira and Tomas.
  - During a storm the bridge to the station slipped its south anchor and now hangs into the ravine.
  - Mira took the generator's power lead down to the beach to run a floodlight for passing boats.
  - The crew then left by boat in a hurry.
- **The twist the player must notice:** the logbook says the rescue net *moved* from 27.25 MHz to 27.65 MHz.
  - 27.25 MHz now only carries an automated beacon. Transmitting there gets no operator.
  - The tape recording at the camp is marked **RECORDED, NOT LIVE**. It is the only voice the player hears until the real, live reply at the end.

## Route

The route below is the plan. It is not placed on the Coast A island (`Island_v2`) yet.


| Area | What the player does | Official asset |
|---|---|---|
| Beach and camp | Reads the note, recording and evidence. Opens the **supply crate** for the winch crank and first-aid kits. Takes the **power lead** from the dead floodlight. | Crate, cable |
| Ravine and jungle | Fits the crank to the winch to raise the **bridge**, then crosses. A ridge offers ways on: the steam vents (damage) and a gate that only opens from the station side (a return shortcut). The **operator's cache** crate holds the transceiver module. | Bridge, crate |
| Communication station | Inspects the status panel to learn the faults. Installs the module in rack slot 2 and connects the power lead at the generator. Sets the breakers to stay within 4 kW while feeding the radio room (B) and the amplifier (D), then starts the generator. Tunes the **radio** to 27.65 MHz and transmits. | Cable, radio |

The ending is a live reply from Rescue Coordination, followed by the win screen.
