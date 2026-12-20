# Mercator Family 0.1.1 Beta

Fly four variants from the C-75 inventory entry in Nuclear Option 0.35.2. Choose the C-75V for vertical landings, the AC-75 for left-hand orbits, the C-75S for fast transport or the KC-75 for airborne refuelling. The original C-75 remains available.

## KC-75 refueling update

* Request a KC-75 from the REFUEL wheel on the stock FS-20B or a supported Vortex Family aircraft. The KC-75 uses the existing Vortex probe when available.
* Follow the rendezvous HUD and tactical display. Clear a receiver, trail or retract the hoses, break away or end service from the tanker.
* AI tankers can fly a service orbit. Eligible AI fighters queue for the centre hose and depart after refueling. The five-hose proximity mode remains available for close formations.
* The plugin adds no free tanker spawns. Start with a KC-75 in the mission. See [flight procedures](README.md#request-a-tanker) for operating limits. The Vortex Family is optional.

## Features carried over from 0.1.0

* The AC-75 fits its three weapon housings to the installed Mercator at startup. The package no longer stores sampled mounting profiles.
* The KC-75 receiver derives the border of its probe door from the installed FS-20 cockpit when fitting the probe.
* Hangars offer the variants only in single-player and the editor. The original C-75 keeps its native availability.
* The assembly and plugin now share the release version. The installable archive has a stable name for the mod manager.

## Flight and equipment

* The C-75V AI now follows the standard runway approach. Pilots retain manual lift, auto-hover and precision landing.
* The C-75V and AC-75 AI ease the descent near touchdown. The AC-75 also corrects its pitch reference with a side gun selected.
* During late go-arounds the AI keeps extended landing gear locked until it climbs clear of the runway. This change is limited to the four variants.
* Twenty supports tie the KC-75 fuel cell saddles to the fixed bay structure above the doors.
* The installation guide and controls now display the correct arrow keys, ranges and symbols. The weight indicator stays advisory.
* The source includes a standalone build script and the author's receiver and texture inputs.

## Installation

Use the plugin ZIP with Nuclear Option 0.35.2, BepInEx 5.4.23.6 and Blueprinter 2.2.1. Close the game. Merge the BepInEx folder with the game directory and keep a single copy of MercatorVTOL.dll. See the README for the controls and removal instructions.

## Beta scope

Use single-player mode. Assign AI aircraft a full-size runway and use normal simulation speed for landing. The C-75V dorsal rack is for ferrying aircraft during the current sortie. Heavy configurations can exceed available runway length or hover thrust. The KC-75 refuels compatible allied FS-20s. Connection depends on the receiving pilot maintaining formation.

## Offline checks on development builds and known limits

* The Mission Editor saved, reloaded and ran the original aircraft and all four variants together. All five landed without damage in the first full North Boscali run. After swapping the two starting positions, all four variants landed on five wheels in both completed replays. The original C-75 broke its nose gear in one of those replays and in a shorter attempt. The same failure occurred with a single original C-75 in the same slot with the mod and Blueprinter absent.
* The C-75S lost its nose gear once about 85 seconds after a successful landing in mixed traffic. It taxied and parked intact in two follow-ups. The game removed it 35 and 24 seconds after landing, before the time of the earlier failure. The cause remains unconfirmed. Watch the taxi route after landing.
* The C-75S completed the manoeuvre with 130 tonnes in the bay using the normal pilot input path. The same load also passed the eleven nozzle checks with smaller combined inputs and a simulated engine failure. Applying large pitch, yaw and roll demands directly to physics during a separate stress test caused structural failure. Use smooth control inputs at high gross weight. The game offers no separate Flight Assist switch on this variant.
* The C-75V landed on the Feldspar rooftop helipad with 130 tonnes in the bay and four dorsal Q-4Ds. The test used a scripted pilot approach with Flight Assist. AI pilots use runways.
* At 416.345 tonnes the KC-75's weight warning stayed visible and Fly placed the aircraft on the runway. Use the lighter preset for a rolling departure. Five scripted allied FS-20s received 78 kg each in the hose test.
* The single-player inventory required a balance above the airframe price for each variant and for the original. Buying and selling each airframe restored the initial balance.

Created by Jpgamer4045d with AI assistance in implementation, procedural art, testing and documentation. Full acknowledgements are included in the source.
