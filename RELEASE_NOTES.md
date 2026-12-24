# Mercator Family 0.1.4.5 Beta

KC-75 and KC-75T now trail only the assigned or selected equipment for each receiver. The saddle, spar and steering fins follow the aircraft livery. The rigid boom has separate collision shapes, reduced flow when damaged, breakaway and repair. The four wing hoses remain independent.

Dorsal receivers join below the boom while the nose and cockpit pass underneath. The boom also holds clear during a manual approach and waits for horizontal alignment before lowering to the door.

**REFUEL → Auto Contact** lets the receiver fly the final approach to a KC-75 or KC-75T and hold position during transfer. Join behind the tanker and wait for clearance. **Take Control** hands the aircraft back without cancelling the request.

The C-75V and C-75S now discard inherited NOInfantry passenger stations and troop options when cloning the C-75. This keeps the loadout bar readable. The stock Mercator keeps its infantry integration. Passenger transport is not enabled on the two variants.

# Mercator Family 0.1.4.1 Beta

Fixed the see-through backs of all four wing hose pods on both the KC-75 and KC-75T. The hose now emerges through a recessed metal guide with a seal and retaining bolts. The bands follow the pod taper. The hose exit, deployment logic, fuel transfer and optional support for seven aircraft by Aryx are unchanged.

# Mercator Family 0.1.4 Beta

The FS-41 probe sits between the panels below the right windscreen. The shorter shaft extends at a shallower outward angle. Revised covers, hinges and fittings follow the surrounding skin on supported receivers. The FS-20 and KR-67 retain their previous fittings.

The KC-75 and KC-75T now seat the rigid boom on a swivel fork. A pin, seal and recessed receptacle replace the straight tip. The coupling follows the receiver skin through small changes in angle. Worn paint, machined steel and sliding marks use separate surface maps. The host can display more exposed tube to compensate for delayed remote positions. The physical reach remains 20.5 m.

Optional refuelling support for seven [aircraft by Aryx](README.md#optional-companion-for-aircraft-by-aryx). Install the originals separately. The OA-27, F-16M, F-22E and MC-260 use the centre boom. The RAH-72, FS-41 and F-99 use the wing baskets. Request fuel from the radial menu. The KC-75T is preferred for the Cavalier and Knockout.

# Mercator Family 0.1.3.5 Beta

## Tanker dispatch, flight instruments and propfans

* A busy faction can queue a KC-75 or KC-75T orbit. Edit the centre or cancel the order while waiting. The next eligible AI deployment checks stock and airfield availability again. Radio requests can wait up to three minutes for a slot. Mission limits still apply.
* The expanded map points to the actual TNK button. The hint distinguishes orbit planning from the radial REFUEL command and shows a simple keyboard binding when available.
* Tankers distribute fuel across intact tanks according to available space. The receiver refreshes both native fuel gauges on transfer.
* The AC-75 and KC-75T have tapered reduction gear housings with a separate intake under each shaft. Both counter-rotating rows, blade tips and engine audio are retained.
* The receiver list remains the same as in 0.1.3.1. Update the host and clients together.

## Previous update · 0.1.3.1

## Receiver update

This hotfix removes the two optional receiver profiles introduced in 0.1.3. The KC-75 and KC-75T retain their earlier receiver list. Update the host and all clients together.

## Included from 0.1.3

## AC-75 gun bay

Removed the donor aircraft's visible ammunition racks above the middle and aft guns. Ammunition capacity and reload timing are unchanged.

## Put a tanker on station

Expand the tactical map and press **TNK** on the side of the map. Pick the KC-75 jet or KC-75T propfan, mark the centre, set altitude, radius, speed and turn direction, then press **Request tanker**. The amber preview lets you check the route before changing it. Cyan shows the current assignment.

* Dispatch uses real team stock, AI slots and a compatible airfield. Watch the crew taxi, depart and fly to the assigned area. Each team can have one map order per model.
* Move an active orbit without spawning a replacement. Use **Return**, then **Confirm** to confirm an early recall. Fuel reserve, lost transfer capacity or substantial damage trigger an automatic return.
* An incoming missile interrupts refuelling. The game pilot can evade and use available countermeasures. Once clear, the tanker regroups, favours an active allied airborne jammer when available, and returns to its orbit if fit.
* **REFUEL** remains the way to request a fuel transfer. Fly out to the tanker. It adjusts speed for the selected receiver and resumes the planned profile after service.
* Matching clients can send orders from their pilot seat. The host checks faction, pilot, stock, location and flight settings. Internet sessions remain experimental.

## Contra-rotating propfans

The AC-75 and KC-75T now drive two ten-blade rows on each of six engines. The new dark spinners keep yellow only on the blade tips. Six synthesized audio loops cover spool-up, exterior, cabin and distance. Rotor speed and sound respond to each engine separately.

## Tanker selection and controls

Call for fuel in the **Brawler** and the AI now looks for the **KC-75T**, powered by the AC-75’s six propfans. Call in an **FS-20** and it prefers the four-jet **KC-75**. Both carry 42 tonnes of extra fuel, four wing hoses and a rigid telescoping centre boom.

| Preferred tanker | Receivers |
| --- | --- |
| KC-75T | Ibis, Chicane, Cricket, Brawler, Tarantula, Compass and Vagrant |
| KC-75 | Other compatible receivers, including the Vortex, Ifrit, Medusa, bombers and Mercators |

### How to call one
Fly above 120 m AGL with movable gear retracted and less than 98.5% fuel. Stay above 65 m/s in the Chicane or Ibis and 75 m/s otherwise. Hold **REFUEL** in the radial menu for 0.4 seconds, centre the stick and choose **Request Refueling**.

Available allied tankers within 50 km take priority over a new launch. Within the preferred type, distance and queue length decide. If only the other type is available, it can answer. When HQ needs to launch a tanker, the first caller sets the preference. HQ can try the other type if stock or base availability prevents launch. The mission still needs a free AI slot and a spare airframe.

Follow **JOIN BOOM** or **JOIN LEFT INNER** on the HUD. The Brawler still takes the boom at 160 m/s. Ibis and Chicane use baskets at 78 m/s, Cricket and Tarantula at 95 m/s.

### Also new since 0.1.1

* **AC-75** gains revised gun mounts, a 35 mm option, updated gun audio and three 155 mm options in the aft gun bay.
* **C-75V** can release its Q-4Ds with **Alt + O**. Hold for half a second. Carried fighters remain ferry loads.
* **C-75S** shows individual nozzle activity. The original C-75 and overweight flight remain available.
* **Private multiplayer beta** requires matching builds on the host and all clients. Internet sessions and dedicated servers remain unverified.

### Installation and checks

Install **BepInEx 5** and **Blueprinter 2.2.1** separately. With Nuclear Option closed, merge the BepInEx folder from **Mercator-Family.zip** into the game directory. Replace the old DLL and keep one copy. Open **C-75** in the inventory to choose a variant. The source ZIP is for developers.

The two tested build inputs (27525286 and 27560655) produced identical archives. Game checks used 27560655. See TESTING.md for the exact scope of the flight, editor and loopback checks.

[Flight guide](https://github.com/jptecr2314/Mercator-Family/blob/v0.1.3.5/README.md) · [Test details](https://github.com/jptecr2314/Mercator-Family/blob/v0.1.3.5/TESTING.md) · [Credits and asset provenance](https://github.com/jptecr2314/Mercator-Family/blob/v0.1.3.5/ASSET_PROVENANCE.md)

*Unofficial mod by Jpgamer4045d. Generative AI assisted with code, procedural geometry, textures, documentation and testing.*

---

## Development history

The following notes describe earlier snapshots. Internal numbers, installation instructions and test results in this section apply only to their respective snapshots. The current public build is 0.1.2.

### Internal build 0.1.7

* Choose KC-75 for four jets or KC-75T for the six ten-blade propfans of the AC-75. Both carry the same 42 tonnes of extra fuel and serve all five stations. Existing KC-75 mission entries keep their jet engines.

* The KC-75 serves nine stock aircraft through baskets and six through the boom. The experimental UFO uses the boom alone. The Revoker opens a door aft of its cockpit and both helicopters carry longer telescoping probes. An installed Vortex or Ifrit probe still takes priority.
* The boom transfers up to 24 kg/s and each hose up to 12 kg/s. Assigned service speeds are 78 m/s for the Chicane and Ibis, 95 m/s for the Cricket and Tarantula and 160 m/s for other aircraft.

* A pilot can request an AI KC-75 from a nearby base when the mission has spare aircraft and an AI slot. The tanker climbs after native takeoff. The requesting pilot receives the decision, countdown and cancellation feedback, including on a remote client.

* The autopilot hook accepts a renamed destination parameter. Added or reordered cargo bays no longer displace the KC-75 and AC-75 fittings. The optional **Tanker only** picker keeps just the stock C-75 and the KC-75 visible locally.
* An idle AI tanker holds station while fuel is available. A cleared receiver can open at 400 m. Direct approaches give a wing probe more time to deploy. Automatic equipment retracts when traffic and assignments clear.
* The C-75V loadout and flight display distinguish **Alt + O** for the Q-4Ds from transport-only fighters. The refuelling hint uses the pilot's radial binding.

* KC-75 station five now carries a jointed rigid flying boom. All four wing baskets remain available for probes.
* Two independently actuated ruddervators steer the deployed boom. The host calculates their lift, drag and turning moments and sends both fin angles to the clients. The telescope retains its own extension drive.
* Fuel doors use the aircraft skin and its paint. The AB-4, Darkreach and transports can receive through the boom. Rotorcraft use retractable probes. Installed Vortex and Ifrit receiver adapters keep priority.
* The REFUEL menu identifies the fuel door or probe. A second KC-75 can receive fuel after ending service. Large aircraft reserve the tanker while connected.
* Local beta. Assisted contact tests do not establish hands-off AI approaches, Internet multiplayer or support for every optional external model.

### Internal build 0.1.6

* Retained the original barrel profiles and muzzle details. Removed the external guide covers on the railgun and the oversized collars on the smaller guns.
* Fitted pressed metal surrounds and flexible boots to the three ports. The outer edge stays on the aircraft and the inner edge moves with the gun.
* Reworked the support around the artillery cradle. Adjusted the railgun proportions and firing point together. Use matching versions on every peer.

### Internal build 0.1.5

* Reworked all three AC-75 gun ports. The panels, ball mounts and painted housings use the local fuselage texture and follow livery changes.
* Fitted collars to each gun size. The 120 and 155 mm guns have a new cradle fairing. The railgun has a slimmer carriage with paired guides that travel with the gun.
* Kept the loadout order, ammunition, recoil and firing controls. Use the same build on every peer.

### Internal build 0.1.4

* Added the AFV8 MADGMS 35 mm autocannon as a fourth forward choice with 360 rounds.
* Changed the AC-75 to use installed weapon visuals, including the Chicane rotary, Tarantula side mounts, destroyer railgun and mobile artillery barrel. The port openings, aiming limits and standard loadouts stay in place.
* Install the same version on the host and all clients. No ground vehicle pack is required.

### Internal build 0.1.3

* Host or join a private multiplayer session with matching builds. The original C-75 stays available. All four variants share its inventory entry.
* Remote pilots can operate the lift jets, vector the four C-75S engines and request a Q-4D release. The host checks and spawns each drone. The AC-75 uses native gun replication with bounded corrections to the remote automatic gun counters.
* The KC-75 coordinates requests, clearance, probe and hose poses, contact and fuel transfer across players. The optional KR-67 Ifrit Family 0.1.13 port hatch r2 registers nine receiver types, including the stock Ifrit. Install it separately on all peers.
* Development tests use local processes. Internet sessions and dedicated servers still need field testing. See README.md for setup and TESTING.md for the test plan.

### Internal build 0.1.2

* AC-75 pilots can fit a railgun, guided artillery or nuclear artillery in **Gun Bay / Aft**. All three are 155 mm options. The standard loadout retains the 120 mm howitzer. The nuclear gun requires manual selection and a designated target. Six rounds draw one tactical warhead.
* The guns rest below the propellers and the PORT readout helps you bring a target into the firing sector. The 25 mm autocannon and 30 mm rotary use their own audio sequences.
* On the C-75V, hold **Alt + O** for half a second to unload a Q-4D while parked or release it in level flight. Each release updates weight and balance. Single fighters still travel as ferry loads.
* C-75S pilots can monitor each nozzle and afterburner. KC-75 pilots can see the radial binding, deployment progress and reasons for unavailable service.
* The original C-75 and the option to fly overweight remain available. Single-player only.

## KC-75 refueling in 0.1.1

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

Use the plugin ZIP with Nuclear Option Cold Front, Steam build 27525286 or 27560655, BepInEx 5.4.23.6 and Blueprinter 2.2.1. Close the game. Merge the BepInEx folder with the game directory and keep a single copy of MercatorVTOL.dll. See the README for the controls and removal instructions.

## Beta scope

For multiplayer, match builds on every machine. Assign AI aircraft a full-size runway and use normal simulation speed for landing. Only Q-4Ds can leave the rack. Heavy configurations can exceed available runway length or hover thrust. The KC-75 refuels compatible allied fighters. Connection depends on the receiving pilot maintaining formation.

## Offline checks in 0.1.2

The Mission Editor saved and reopened a mission with the base C-75 and all four variants. The AC-75 retained its railgun in flight and after rearming. The 155 mm artillery trials used a stationary vehicle. AudioSource checks confirmed the 25 mm and 30 mm loops were playing. Subjective sound balance and moving target accuracy remain open. The C-75S panel tracked all four nozzles and dropped to three after engine damage.

## Earlier development builds and known limits

* The Mission Editor saved, reloaded and ran the original aircraft and all four variants together. All five landed without damage in the first full North Boscali run. After swapping the two starting positions, all four variants landed on five wheels in both completed replays. The original C-75 broke its nose gear in one of those replays and in a shorter attempt. The same failure occurred with a single original C-75 in the same slot with the mod and Blueprinter absent.
* The C-75S lost its nose gear once about 85 seconds after a successful landing in mixed traffic. It taxied and parked intact in two follow-ups. The game removed it 35 and 24 seconds after landing, before the time of the earlier failure. The cause remains unconfirmed. Watch the taxi route after landing.
* The C-75S completed the manoeuvre with 130 tonnes in the bay using the normal pilot input path. The same load also passed the eleven nozzle checks with smaller combined inputs and a simulated engine failure. Applying large pitch, yaw and roll demands directly to physics during a separate stress test caused structural failure. Use smooth control inputs at high gross weight. The game offers no separate Flight Assist switch on this variant.
* The C-75V landed on the Feldspar rooftop helipad with 130 tonnes in the bay and four dorsal Q-4Ds. The test used a scripted pilot approach with Flight Assist. AI pilots use runways.
* At 416.345 tonnes the KC-75's weight warning stayed visible and Fly placed the aircraft on the runway. Use the lighter preset for a rolling departure. Five scripted allied FS-20s received 78 kg each in the hose test.
* The single-player inventory required a balance above the airframe price for each variant and for the original. Buying and selling each airframe restored the initial balance.

Created by Jpgamer4045d with AI assistance in implementation, procedural art, testing and documentation. Full acknowledgements are included in the source.
