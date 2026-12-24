# Offline verification

These checks use separate test profiles on Nuclear Option Cold Front, BepInEx 5.4.23.6 and Blueprinter 2.2.1 or 2.2.2. Keep personal saves and other plugins out of the test profile. Use the exact ZIP you plan to install.

## 0.1.4.5 Beta on Nuclear Option 0.35.4

Offline Mission Editor Play on Heartland, Steam build 27635720, BepInEx 5.4.23.6 and Blueprinter 2.2.2. These checks used the same ZIP as the 0.35.3 runs below.

- All five variants opened in the hangar. Three cycles of loading and removing four Q-4Ds restored the original mass. The AESA radar blocked the dorsal rack. The C-75, V and S returned one loaded vehicle to stock on crew exit at a base and none away from base. The test kept the mission running after crew exit.
- The C-75, V and S matched the native laser calculation in 36 controlled hits with precharged capacitors. The AC-75 flare count dropped from 180 to 178. Four loadouts covered all ten gun options. The twelve station totals matched the physical ammunition after simulated expenditure and an offline rearm event.
- The KC-75T sent 100.8 kg to a stock KR-67 at normal simulation speed using the left inner hose. Take Control and Disconnect worked in sequence. At 2× speed the assist disengaged once when roll exceeded its manual override threshold. The origin of that input is unknown.
- A KC-75 transferred 115.2 kg and 114 kg to a stock C-75 in two boom runs. Partial damage halved nominal flow. An impact broke the boom and stopped transfer while all four hoses remained available. In one run availability was false 0.3 seconds after invoking repair despite full integrity. A second run showed availability from repair through 3.3 seconds. We did not test a new hookup after repair or a full ground service cycle.
- Multiplayer ammunition synchronization, touch input and SDL2 controllers were outside this test.

## 0.1.4.5 on Nuclear Option 0.35.3

Offline Mission Editor Play on Heartland, Nuclear Option 0.35.3 build 27560655, BepInEx 5.4.23.6, Blueprinter 2.2.2. Both runs used ZIP F550F611D53CAA3CA12E498010098DEF672EA236F9FC36028A9237C8D5C7E9DA.

* KC-75 and Aryx F-22E 1.0.6, Auto Contact from 120 m aft via the registered radial action. Only station 5 moved. Six paint slots matched the active BDF grey fuselage material. Eleven collision shapes followed the ramp body. The aircraft received 114 kg total. Applying 55 damage through the piston hitbox left 45 integrity and reduced delivery to 36 kg over 3.07 s.
* A dynamic 30 kg test sphere struck the spar at about 21 m/s. Unity registered contact, detached one piece and stopped transfer. No additional fuel was delivered in the following second. Ramp health remained 100 and all four wing stations were live. Invoking the native ramp repair method restored 100 integrity and the stowed spar. No landing or ground-service sequence was simulated.
* KC-75T and two stock receivers in controlled formation. The KR-67 opened the left inner reel and the FS-20 opened the right outer reel. Removing each in turn left only the occupied station out and then none. After forcing a boom break the left reel deployed again. The test measures deployment only.
* No live ammunition, blast, multiplayer, other liveries or Nuclear Option 0.35.4 test in this run. The last 47 cm before the swivel are left compliant to allow normal docking.

## 0.1.4.4 local candidate

Heartland, offline Mission Editor Play, Nuclear Option 0.35.3 build 27560655, Blueprinter 2.2.2. The same KC-75 and Aryx F-22E 1.0.6 approach was replayed on both packages. The receiver started 120 m behind the tanker. A private probe invoked the registered radial actions and sampled the actual swivel nozzle in the receiver frame. Auto Contact flew the join after spawn. Forward and vertical distances below are measured from the receptacle, not the canopy.

| Package | Forward | Height | Fuel flowing at sample |
| --- | ---: | ---: | --- |
| 0.1.4.3 | 3.154 m | −0.249 m | No |
| 0.1.4.4 | 3.221 m | +2.586 m | No |

The first pass showed the nozzle inside the canopy. The second cleared the canopy and seated in the open dorsal port, delivering 196.8 kg by 32 seconds with 166.0 kg net gain. Take Control preserved the reservation and Disconnect released it. The change applies to centre booms on both tankers. The optional receiver models and wing probe profiles are unchanged.

### Fleet coverage

The offline catalogue contained 50 distinct receiver keys across the stock game, Mercator, the seven Aryx aircraft and the optional Vortex, Ifrit, FS-32, Courier and Monarch packages. The controlled passes recorded positive fuel delivery on all 19 boom receivers, including the hidden UFO and OA-27 on KC-75T. On the 31 wing-probe aircraft the probe checked receiver discovery and station selection only. The A-10 and AAC-29 were absent.

These passes impose formation position and speed to repeat the geometry, leaving the game's contact and fuel accounting active. Only the F-22E test above exercised the complete Auto Contact join on this build. The geometry check compares the minimum sampled nozzle height to indexed mesh vertices in a strip extending 0.65 to 11 m ahead of the port and 0.60 m to either side. Empty strips do not establish clearance. Discard earlier unindexed measurements because the door retains unused airframe vertices. This test does not cover arbitrary closure rates, departures from formation, or multiplayer.

## 0.1.4.3 local candidate

Offline Mission Editor Play on Heartland, build 27560655 and Blueprinter 2.2.2. Only Mercator, Blueprinter and a private test probe were loaded. The probe opened the native radial and invoked registered actions programmatically, with no simulated pointer navigation. The player receiver spawned 120 m aft, 18 m left and 11 m below an AI tanker. No repositioning, forced velocity or fuel credit after spawn. The assist uses the game's AutoAim, throttle and bounded formation forces. The existing probe, boom and fuel solvers determine contact and delivery.

| Receiver | Tanker | First sampled flow | Last sampled flow | Delivered | Net fuel gain |
| --- | --- | --- | --- | --- | --- |
| C-75 | KC-75 boom | 18.6 s | 43.0 s | 602.4 kg | 533.3 kg |
| KR-67 | KC-75T left inner hose | 25.5 s | 49.9 s | 303.6 kg | 286.3 kg |

Both flights continued through a turn. Take Control released guidance with the reservation intact. Disconnect cleared the reservation and stopped flow. An earlier development run with the fighter closing too quickly stayed armed until the breakaway. The approach does not take over an arbitrary intercept.

The stock FS-20 started with a normal request. Selecting Auto Contact reused it. A test input of 0.75 roll after the native axis mapper returned control without losing the reservation. Selecting Auto Contact again resumed guidance. Cancel Request then cleared both states. This was an input test, not a complete FS-20 transfer.

These checks do not certify every receiver, multiplayer latency, external Buddy menu versions or a full tank cycle.

## 0.1.4.2 local candidate

On Steam 27560655 with Blueprinter 2.2.2, an offline probe added numbered passenger stations and LEO_INF_ cargo options to CargoJet1 before the variants registered. With 40 extra stations the public 0.1.4.1 showed 47 selectors on the C-75V and C-75S. The candidate showed seven on both variants with zero, 40 or 60 extra stations, including after returning to the C-75V. The original station counts remained 7, 47 and 67. The cargo option, bay exclusions and C-75V dorsal selector remained available.

This test used synthetic stations in the real game UI. It did not exercise the external infantry plugin, missions saved with the extra stations, in-flight troop delivery or multiplayer.

## 0.1.4.1 Beta

The release ZIP ran on Steam build 27560655 with Blueprinter 2.2.2. Both tankers spawned together. All four hose pods on each aircraft covered every one of 483 axial samples per rear opening, with the baskets stowed. The KC-75 also passed the same check with the hoses deployed and again after retraction. The hose origins stayed at their previous positions. The two supported Steam builds produced identical ZIPs.

This visual test did not repeat the fuel transfer or multiplayer tests. See the 0.1.4 results below for receiver coverage.

## 0.1.4 Beta

The release ZIP was built twice against Steam builds 27560655 and 27525286. Both builds produced identical DLL and ZIP hashes. The following tests used the same ZIP on **0.35.3 (27560655)** with BepInEx 5.4.23.6 and Blueprinter 2.2.2. The earlier 0.1.3.6 sections describe development builds.

### Optional receiver tests

Install the seven original releases linked in the [receiver guide](README.md#optional-companion-for-aircraft-by-aryx). The Heartland tests used a player tanker and assisted receiver position and velocity. Mercator controlled the connections, transferred fuel, disconnected and restored each closed receiver mesh. Net gain includes fuel spent during the test interval.

| Aircraft by Aryx | Original release | Tanker | m/s | Contact | Sent (kg) | Net gain (kg) |
| --- | --- | --- | --- | --- | --- | --- |
| FS-41 Eclipse | 1.2.5 | KC-75 | 160 | Basket | 42.0 | 27.2 |
| F-16M King Viper | 1.2.7 | KC-75 | 160 | Boom | 148.8 | 138.1 |
| F-22E Strike Raptor | 1.0.6 | KC-75 | 160 | Boom | 146.4 | 136.9 |
| F-99 Shrike | 1.1.8 | KC-75 | 160 | Basket | 42.0 | 33.6 |
| MC-260 Chimera | 1.2.9 | KC-75 | 160 | Boom | 151.2 | 69.0 |
| RAH-72 Knockout | 1.1.4 | KC-75T | 78 | Basket | 42.0 | 41.9 |
| OA-27 Cavalier | 1.0.4 | KC-75T | 95 | Boom | 124.8 | 121.0 |

The four boom connections had a maximum measured gap of 0.061 mm between the seal and landing face during flow. The Knockout probe tip was 2.399 m ahead of the measured rotor envelope in the test pose. Approach by hand and multiplayer with the optional aircraft remain unverified.

### Without optional aircraft

In a separate profile with the Aryx mods absent, the five variants and the original C-75 spawned together. The stock definition, prefab identity and seven hardpoint groups were preserved. The KC-75 transferred 151.2 kg to the stock C-75 at 160 m/s. Net gain was 123.9 kg. The boom released and the door closed fully.

## 0.1.3.6 Beta · Revised boom

For both KC variants, compare the visible seal at nozzle local Z = 0.226 m to the landing face at receiver local Z = 0.012 m. Measure in LateUpdate after interpolation. The 0.344 m spigot reaches 0.106 m below the skin. Observe the contact band, fuel debit and credit, separation and door closure independently. The flight director tracks a different point at 0.018 m above the skin. Its tracking residual includes control error and can include network delay.

* At 95 m/s an OA-27 received 124.8 kg from a KC-75T while changing relative range and lateral position. Maximum seal offset was 0.016 mm in 222 frames. The RAH-72 hose control received 42 kg.
* In a two-instance local UDP test with a KC-75T host and an AB-4 client, the receiver was credited 292.8 kg. The maximum measured visual separation was 0.034 mm over 183 host samples and 0.031 mm over 181 client samples. A withdrawal ended flow. Network interpolation placed the rendered receiver farther aft on the host. The displayed pivot reached 33.44 m, while the flight director stayed within 19.30 m. This visual correction cannot authorize a longer contact.
* At 160 m/s, start the native C-75 about 50 m behind and 11 m below the KC-75 in the test formation. At 44 m behind, the nose door was only 5.32 m aft of the boom pivot and the director rejected it twice. At 50 m it started 11.31 m aft of the pivot. Following approach, 151.2 kg transferred, the seal stayed within 0.061 mm over 275 samples and the door closed after withdrawal. The same ZIP was used at both positions.
* Formation and speed were assisted. Internet latency and manual approaches remain untested.

## 0.1.3.6 Beta · Optional aircraft by Aryx (initial integration)

Tested on Steam 27560655 with the seven originals installed together. Use a separate profile and the [original releases](README.md#optional-companion-for-aircraft-by-aryx). Launch an allied tanker and receiver from the Heartland mission editor. Retract the gear and approach from aft. Keep the boom door within 18 m of the nozzle for automatic deployment. The Cavalier's door is aft of its pilot, so bring the airframe further forward than a fighter with a nose receptacle.

| Aircraft | Original version | Tanker | m/s | Contact | Transferred kg | Net gain kg |
| --- | --- | --- | --- | --- | --- | --- |
| OA-27 | 1.0.4 | KC-75T | 95 | Boom | 124.8 | 121.0 |
| RAH-72 | 1.1.4 | KC-75T | 78 | Hose | 42.0 | 41.9 |
| F-16M | 1.2.7 | KC-75 | 160 | Boom | 153.6 | 142.9 |
| F-22E | 1.0.6 | KC-75 | 160 | Boom | 148.8 | 139.3 |
| MC-260 | 1.2.9 | KC-75 | 160 | Boom | 156.0 | 100.5 |
| FS-41 | 1.2.5 | KC-75 | 160 | Hose | 42.0 | 31.8 |
| F-99 | 1.1.8 | KC-75 | 160 | Hose | 42.0 | 29.7 |

The offline harness assisted formation and velocity. The plugin controlled deployment, contact, transfer and disconnect. All seven aircraft gained fuel, cleared the contact and restored the original mesh on withdrawal. The Knockout probe reached 2.27 m beyond the rotor envelope in the measured pose. Check the Cavalier in profile with the boom clear of the canopy.

Airborne selection, launch eligibility and fallback passed for seven aircraft. The local Cavalier pilot exercised request and cancel through the command handler. A separate run without the originals passed the 16 stock dispatch cases and rejected imitations of the Eclipse and Chimera. Manual flying, unattended rendezvous and network play with these aircraft remain unverified.

## 0.1.3.5 Beta

The 0.1.3.5 candidate ran on Steam 27560655. A second build against 27525286 produced the same DLL and ZIP.

* **FS-20 Vortex, stock, no external tanks.** The original test credited 350 kg to an airborne receiver at 37%. Its first three tanks took the entire amount. The legacy gauge still read 37% on its next refresh although the tank sum was 49.47%. The updated test spread the credit across ten tanks. The native text in both displays rendered 49% and a capacity test stopped at 2,800 kg. This test injects the fuel credit directly, independent of probe alignment. A delayed read of the physical HUD's raw TMP text property can return the prefab string. The check reads the parsed text after mesh update and the native percentage.
* **Liveries.** The native metadata filter accepted the stock C-75 name for all five variants, rejected an unrelated name and kept the FS-20 separate. A test texture passed through the native part painting method on 506 of 506 compatible renderer slots across the six aircraft. This does not exercise downloading or loading any specific Workshop package.
* **Tactical map.** On the expanded Heartland map the TNK hint was adjacent to the fourth left key, outside the map at 1280×720. The native button event, page switches, panel close, model, centre selection mode, altitude, radius, speed, turn, update and confirmed recall were exercised. Panel coordinates were injected in the private harness.
* **Propfans.** The AC-75 and KC-75T each carried six propfans. The harness drove both rows through seven RPM samples, checking opposite rotation, disc mesh selection and solid blade visibility. Minimum axial clearance between the two blade meshes exceeded 0.21 m at both detail levels.
* **Stock aircraft.** The 16 stock receiver checks passed for first choice, airborne fallback and dispatch with depleted preferred stock. The two removed receiver IDs and a generic unknown ID were rejected using synthetic definitions only.
* **Dispatch.** A controlled test occupied the last AI slot, queued an orbit, edited it without a duplicate, then cancelled it. A separate radio request showed a 180-second countdown. After releasing the slot and invoking the native deployment tick, the radio request launched one jet from stock. Zero permitted AI slots remained a refusal. In a separate run, calling immediately after recall correctly reported no compatible base within 50 km while the only nearby heavy launch position was unavailable. The recalled tanker was excluded from taxi/climb assignments.
* **Private multiplayer.** Two local processes connected via IPv6 loopback. With assisted positioning, the KC-75T metered 283.2 kg to an AB-4 and the client credited 283.1996 kg before engine consumption. The client requested a jet orbit while the AI slot was occupied. After release of the fixture and a native deployment tick, the client moved the orbit and requested return. The client received the three correct acknowledgements and the host counted one jet. Both peers reported outer engine health of 81.08 after a controlled hit. This does not cover internet latency or dedicated servers.
* **Distribution.** A local manual Microsoft Defender scan of the ZIP and DLL reported no detection in passive mode. Scanner results vary by signature set and machine.

## 0.1.3.1 Beta

The [inventory](asset-inventory.json) identifies the ZIP and DLL. BepInEx loaded Mercator Family 0.1.3.1 in an offline Heartland mission on Steam build 27560655. All 16 stock aircraft passed the tanker preference and fallback checks, including airborne selection and ground dispatch with depleted stock. Both tanker variants also retained their receiver support.

An isolated test used synthetic aircraft definitions for the two removed profiles and an unknown identifier. The eligibility check rejected all three and accepted the stock control. No external aircraft packages were loaded. This test covers registration and tanker selection. It does not repeat the full refuelling or multiplayer trials.

## 0.1.3 Beta

Earlier checks below identify their own builds. These results are retained for comparison.

### AC-75 rack revision (EE68F367)

In offline Free Flight, forcibly enabling the two cabin rack renderers reproduced the reported external racks on the previous candidate. The action that originally re-enabled them on the player's machine remains unknown. Repeating the same visibility change with this ZIP left no mesh on any of eight rack instances. Both native side mount templates kept their original mesh.

Four aircraft covered all ten gun options. A partial ammo setting followed by a simulated host rearm event restored the full station count, gun count and loaded-plus-reserve sum on all 12 stations. This checks receiving the rearm event, without testing dispatch or pricing. Rebuilding with Steam 27525286 produced the same ZIP as 27560655.

### TNK interface revision (AF6E60E3)

* In the expanded Heartland map the fourth left button below HUD displayed TNK. The game handled its native click event through PressLeftButton. The highlight and panel tracked opening, closing, switching to MAP and returning to TNK. The panel's close control also cleared the highlight.
* Switch between the jet and propfan, enter and cancel centre selection, then edit the KC-75T orbit. The test supplied a map point and simulated the panel inputs for 3,500 m, 9 km, 150 m/s and left turns. The game returned ORBIT UPDATED and, after confirmation, RETURN REQUESTED.
* These offline tests exercised button events and control handlers in code. The captures show the native map, buttons and panel together at 1280 × 720. Physical mouse input, other aspect ratios and interaction with third-party MFD pages remain unverified.

* Two synthetic MFD layouts reserved the fourth left button and then all three spare left buttons before Mercator registered. TNK moved to the fifth left button and the fourth right button respectively. The reserved page still toggled. In both runs the game rejected a simulated click outside the map, then converted an injected subpixel cursor to a centre 5 km west and 15.5 km north of the origin. The 0.001 m numerical difference measures conversion only. It does not describe mouse precision.
* The Mission Editor saved, reopened and ran all six aircraft twice. On run p446 the stock C-75 became disabled around 80 seconds after a landing attempt. All five variants remained active through 160 seconds. During the repeat p458 the stock C-75 entered taxi and all six were active at 160 seconds.

### Previous orbit candidate (A5441CD9)

* Expand the native Heartland map, request a KC-75T orbit and change the centre, radius, turn direction and altitude. The map and the overlay were rendered together with an isolated UI camera. The measured screen scale matched the native cursor transform. The harness invoked the order handlers programmatically. Physical mouse interaction remains a manual check.
* Save the C-75 and all five variants in the Mission Editor, check their six identifiers on disk, reopen and play. At 160 seconds all six remained active. The C-75V landed with gear extended and entered taxi. In a separate run, force the native Aborting_Landing mode at 10 m AGL. The gear remained locked at 11.4 m, retracted above 12 m, and extended again for the next approach. The C-75V landed and entered taxi.
* Connect two local game processes over loopback. Put a pilot in the KC-75T and another in the stock AB-4. Both sides saw all six propfans turning. A scripted receiver approach gave 268.8 kg of metered transfer at the boom. The remote pilot then requested, moved and recalled a jet tanker. The count stayed at one jet. With a controlled native damage event, both peers reported the same outer nacelle health change from 100 to 81.08. This checks partial damage, not separation of an engine.
* Inspect seven embedded resources, including the six synthesized PCM channels, against a clean rebuild. The install archive contains three entries. Keep diagnostic plugins and test missions out of the release.

* At a nominal 2,300 m, 7 km and 175 m/s, the jet entered Orbit and responded to an injected SAM_Radar1 alert with native Radar evasion. After the alert, a simulated active JammingPod1 on an allied EW-25 was selected for regrouping. The test set the station's active flag. It did not measure jamming efficacy or observe countermeasure discharge in this radar case. Reducing fuel to about 46 t triggered the reserve return, landing and taxi.
* A 1,110-frame engine run on the KC-75T reached 2,997 simulated engine RPM on all six shafts. The separate local preview uses exterior channels from the candidate's synthesized audio bank, mixed against recorded telemetry. It does not capture the game's final audio mix.

### Flight and geometry checks during development

* Separate departures from North Boscali used real AI takeoff and landing. For a 7 km orbit at 2,300 m, representative readings were 7.11 km / 2,329 m / 150 m/s for the KC-75T and 7.15 km / 2,349 m / 175 m/s for the jet. Retasking and recall worked with the propfan aircraft. Controlled fuel depletion sent the jet back to land.
* A simulated SAM_IR1 warning in the pilot alert list interrupted the station. The game entered IR evasion and triggered countermeasures. The propfan tanker regrouped and recovered its orbit. A subsequent engine damage event sent it back to land and taxi. A scripted alert does not test detection range or survival against a live launch.
* All 16 stock selection cases exercised airborne and ground choices with fallback. An A-19 radio call launched one KC-75T. A controlled approach, loss of minimum receiver speed and a second request ended in a transfer over 90 kg. The tanker flew its own departure. The receiver was positioned by the test.
* Both propfan variants showed opposite rotation on every row pair. The minimum measured separation of the two row envelopes was 0.218 m. A conservative ray sweep from the mounted muzzle positions for the 25, 30, 57, 76, 120 and both conventional and rail 155 mm options cleared rotor bounds by at least 0.69 m. Four extended hose paths stayed at least 6.8 m clear of those bounds in a shallow turn. These are sampled geometry checks, not a live-fire or collision guarantee.
* Four Q-4Ds released separately and remained active until the end of the 30-second sample. One damaged C-75S engine stopped vectoring while the other three remained online. The overweight advisory still permits launch. Native warning managers were present. Cockpit alert presentation, extreme loads, go-around behaviour, every ordnance combination and long internet sessions remain separate flight checks.

## Public 0.1.2 beta · 21 December 2026

The installable ZIP has SHA-256 `1A33DDDD1BF0153257FFAB5FC7B8A26E0D84E14883D693CA742464CD76965C2A`. The plugin assembly version is 0.1.2.0. Offline checks ran on Steam build 27560655 with only Mercator and the listed dependencies.

* Spawn both AI tanker types and all 16 base-game receivers in Free Flight on Heartland. Give the allied faction six spare aircraft of each tanker type. For each receiver, check the actual airborne selector and HQ launch check. Pause its preferred tanker, then restore it and set the preferred model's stock to zero. All 16 passed all four checks. The old internal build 75563C26 passed only five complete cases with the same harness. This is a selection test, not a new transfer test.
* With both inventories empty, the stock gate rejected the request. With no available AI slot, the AI limit gate rejected it.
* In separate sessions, issue, cancel and repeat a radio request as a Brawler and as an FS-20. Each spawned one aircraft in taxi and consumed one airframe. The Brawler received a KC-75T and the FS-20 a KC-75. Cancellation cleared the pilot request. These runs did not verify autonomous contact, a denied spawn at every compatible runway, or networking.

## Earlier development checks

The remaining version numbers refer to internal snapshots. Use their recorded hashes to distinguish them from the public release.

## Two tankers and stock fuel ports, 21 December 2026 (0.1.7, 75563C26)

* Builds 27560655 and 27525286 produced identical ZIPs. The following results are from 27560655, offline, with the Mercator ZIP and dependencies only.
* The C-75 selector listed the original and five variants. All six passed the hangar check and the KC-75T preview opened. The first launch stopped in discord_partner_sdk.dll before the menu test. A clean retry passed.
* C-75 and KC-75 had four jet engines each. AC-75 and KC-75T each had six propfans rated at 176 kN apiece. Both tankers had two auxiliary tanks and five stations. The smallest measured fore/aft gap between the outboard rotor bounds and the inner hose reel bounds was 5.47 m in the two sampled conditions. This does not cover every manoeuvre.
* Across four assisted sessions, each of the 16 stock types received fuel from one tanker. Nine used a basket and six the boom, plus the experimental UFO on the boom. Both helicopters connected at 78 m/s, Cricket and Tarantula at 95 m/s, the other twelve at 160 m/s. The two KC models also exchanged fuel in separate runs in each direction. All 18 receivers gained fuel, separated and closed their doors. The harness held formation and velocity. It did not supply the fuel.
* In a separate trial the AI KC-75T accepted an Ibis call and slowed from 160 to 77.4 m/s by 90 s. Range was still 3352 m. This checks speed response only. No new internet, Mission Editor round-trip, ground departure or AI rendezvous result is claimed for this build.

## Tanker calls, 21 December 2026 (0.1.7, 8846E017)

Steam builds 27560655 and 27525286 produced identical ZIPs. These runs used 27560655. The previous ZIP and its results are recorded below.

* In Free Flight on Heartland, the FS-20 via Vortex 0.7.9.3 received separate AI limit and missing stock responses. Buddy search remained available. Cancelling it cleared the indication. The setup then provided six KC-75s and 12 AI slots. Repeated calls, cancellation and a new call during taxi used one dispatch. The native pilot taxied, took off and climbed. At sample 119 in accelerated simulation the receiver saw bearing 177, distance 44.5 km and JOIN LEFT INNER. This measures assignment. Arrival and contact depend on both pilots.
* In a two-process loopback session the remote AB-4 received an AI limit response before the host offered service. A second request was accepted. With assisted formation, the boom metered 97.2 kg and the client credited 97.2002 kg. Moving away ended contact. A preceding build recovered from a longitudinal timing jump while interrupting fuel flow, then completed a 114 kg transfer.
* The probes called the command handlers directly. There was no dedicated server, internet flight or remote AI launch test. The mission setup and matching builds matter. A mission without stock or slots still needs an available tanker.

## Forum regression checks, 21 December 2026 (0.1.7, BF079B49)

Steam builds 27525286 and 27560655 produced identical packages. Six offline checks ran on 27560655 and one picker check on 27525286. Earlier results below refer to earlier packages.

* The original prefix failed on a test overload whose first parameter had been renamed. The revised prefix bound successfully. Adding a synthetic cargo slot ahead of the stock bay previously removed AC-75 and KC-75. All five choices now appeared and the KC-75 preview opened. With Tanker only enabled the selector showed C-75 and KC-75. Both tests kept all five hangar permissions. The tests modelled the reported changes without running the external compatibility or infantry plugins.
* At 55% initial fuel, the original idle AI tanker was in landing mode by 21 s. A revised KC-75 took a radio request, deployed the receiver probe by 245 m and retracted its equipment after cancellation. It held 160 m/s at the 33 s idle sample. After an artificial fuel drain below reserve, the native pilot returned to landing mode. The same plugin DLL also took a request with Vortex Family 0.7.9.3 active.
* In a controlled direct approach, the stock FS-20 had a fully extended probe at 34 m from the basket with no fuel flowing yet. It then received 132 kg. The AB-4 received 175.2 kg by boom. Position assistance isolated probe timing and contact from flying technique.
* The inventory opened the C-75V and showed the full Q-4D shortcut in the selected field. In flight, simulated input at the release handler produced zero spawns for a short press and one for a sustained press. A second immediate command was rejected. FS-12 and FS-20 showed transport status.
* On two spawned gunships the resting 57 and 76 mm muzzle rays pointed down 21 degrees and cleared the propeller bounding spheres by at least 3.14 m. The forward guns referenced different 25 and 30 mm sustained sounds. This checks the resting poses and clip assignment. It does not establish clearance throughout all manoeuvres or subjective sound quality.

This pass was limited to the forum issues. It did not repeat a Mission Editor save cycle, a network flight or an Internet test.

## Refuelling in 0.1.7

* Use the free flight map, allied aircraft and spare tank capacity. Approach with gear up. The Chicane has fixed wheels. Check the fuel door clearance on the AB-4, Darkreach and heavy transports. Check the four wing baskets with a probe-equipped aircraft.
* Match speed before closing. Inspect the amber and green indications, nozzle position and fuel changes on both aircraft. Withdraw beyond travel limits. The session should end, fuel metering should stop and the door should close. With two KC-75s, put the receiver off station first.
* The assisted offline matrix uses real game aircraft and metered fuel. A private harness controls relative position and velocity. It does not call the pump. Fuel consumed in the approach may exceed the metered quantity during brief contact checks. A short transfer is not evidence of autonomous station keeping.
* Change camera distance on the Courier and Monarch during approach. Recheck the current skin, door and probe after the donor changes detail level. Confirm that the Monarch probe stays visible after native part cleanup.
* In two local instances, host the KC-75 and join with the AB-4. Use the REFUEL commands to offer, deploy, request and clear. Compare the tanker meter to client credit and check nozzle alignment in rendered frames. Keep this separate from an Internet flight.
* External A-10 mesh detection, unrestricted AI approaches, rotor clearance in manoeuvres and public-server latency remain unverified.

### Local results, 21 December 2026

The 0.1.7 series recorded a positive transfer, release and closed door for 43 catalogue keys, including UFO. 19 used the boom and 24 used wing baskets when the optional families were present. The stock Ifrit used the boom without its optional adapter. The external A-10 is outside this count. The results span several local builds. Each row in the local evidence file contacts.csv identifies the tested package. The short probes measure transfer, not endurance.

The earlier 0.1.7 package (63AAD5ED) repeated the AB-4, Darkreach, Monarch, KR-67 X2 and FS-20NA contacts. The AB-4 took 96 kg offline and 139.2 kg over loopback. Those results predate the aerodynamic fins.

### Flying boom revision, still 0.1.7 (6AAD15B1)

The [two-axis simulation](src/MercatorVtol/BoomFlight.cs) treats the pivot as counterbalanced. Each fin sees the velocity at its own aerodynamic centre, including wind, aircraft rotation and boom motion. The control law commands fin incidence. The resulting lift and drag steer the deployed boom. Hydraulic deployment and axial extension remain independent. The coefficients and inertia are game tuning values. This model does not feed joint reactions into the tanker or simulate structural loads on the receiver.

* Compare the same 2 m lateral step after 0.2 s at a fixed density of 1 kg/m³. The tip moved 0.290 m at 90 m/s and 0.704 m at 160 m/s. Zero airflow and zero density each produced zero lateral travel. Reversing the step reversed the deflection. A 14 m/s crosswind changed the relative fin angles. These are controlled solver inputs.
* In the assisted offline flight, move the port sideways, vertically and fore/aft while connected. The KC-75, AB-4, Darkreach and stock C-75 each received about 175.2 kg. The largest sampled boom gap during flow was 0.109 m. The wing probe control received 132 kg. Check that End Service stows the tube at 11.65 m and both fins return to neutral. The vertex bounds of the two panels leave at least 0.166 m between them across their travel.
* With the same ZIP on both local instances, the host sent 148.8 kg and the AB-4 client credited 148.8011 kg. Both fin angles tracked the host samples. During a separate 1.51 m longitudinal step test, one run disconnected early on return at 85.2 kg. The instrumented repeat showed three metering pauses of 0.37–0.43 s, resumed flow and 115.2 kg delivered before deliberate withdrawal. Abrupt updates can still break contact. The nozzle gap was below 1 mm on the receiving client during the successful contacts. On the host the raw remote aircraft transform lagged by up to 21.7 m. The contact calculation compensates for longitudinal latency, but host visuals can show separation. Internet conditions and manual formation remain untested.

## Paired checks for the earlier internal 0.1.3

* Use two clean profiles and separate logs. Confirm that both pilots enter the same mission, retain control of their own aircraft and see the same network IDs. Repeat with an optional family missing on one side and confirm refusal before player assignment.
* On the client, load four Q-4Ds without a dorsal radar and release one in safe flight. Check the count, drone ID and lift jet opening on both views. Compare the C-75S nozzle angles and AC-75 automatic gun readouts after a burst.
* Install KR-67 Ifrit Family 0.1.13 port hatch r2 separately. Test the nine receiver definitions in two groups. In multiplayer, test both seats of the tanker/receiver pair in separate runs. Compare metered delivery and applied fuel before engine consumption. Pull clear and check that delivery stops.
* Test the REFUEL request, clearance and left inner basket contact with a human-controlled tanker. Repeat with Vortex installed. Field checks still needed include multiple remote receivers, packet loss, late join while flowing, disconnection, rearming and WSO changes.

## KC-75 and Vortex Family

* Run the stock B with only Mercator and its dependencies. Repeat with Vortex Family installed. A receiver cockpit should have exactly one active probe. Check that the Vortex menu still handles requests without an available KC-75.
* In the fighter, request service, check the bearing and range, extend the probe and cancel. Verify that the request action returns and the probe retracts. In the tanker, offer service, deploy, clear, break away and stand down. Try a clearance in a steep bank and after a change of receiver.
* Fly an AI pair with no position control after spawning. Record fuel, separation, airspeed, bank, contact and exit. Repeat with two eligible fighters. Check which one joins first and whether the other holds clear.
* Test the wing stations and centre boom separately from the guided queue. Sum the measured deliveries, compare changes in the tanker's auxiliary cells and the receivers, and check that gear extension stops transfer. Check a leaking auxiliary cell and the reserve cut-off.
* Confirm that landing and target video take priority over the alignment page. Distinguish instrumented tests from manual control and visual assessment.

## Package and inventory

* Run Inspect-Package.ps1 against a fresh rebuild. Check all four AC-75 paint inputs and the seven generated receiver materials against the inventory.
* Compare the five variants with the original C-75 in the editor, single-player and an admitted session. Check native hangar lists after leaving. Block entry with incompatible registries.

1. Run Test-Package.ps1 on the downloaded plugin ZIP. Compare the two hashes with the release record.
2. Check the C-75 selector at an airbase with a suitable hangar. Expect the base model and all five variants. Change aircraft, buy, sell and reopen the menu. Check the price, slot selection and displayed description on each model.
3. Select a heavy KC-75 loadout. Verify that the weight warning appears and the Fly button remains available. Check the aircraft and gross weight after selecting Fly.

## Mission Editor and runway

1. On Heartland, place the original C-75 and the five variants on the same team with a large, friendly runway. Start airborne at 135 m/s with 38% fuel. Fit the AC-75 with its 30, 57 and 120 mm stations. Save, reload from disk and reopen the mission. Check all six identifiers, fuel levels, stores and factions. Play from the editor.
2. Observe the AI at normal simulation speed. Track each approach, go-around, touchdown, settled gear contact, airframe health and rollout. Repeat with the original and the V in each other's starting positions. Check that a pilot waiting for the runway can rejoin the pattern.
3. In a separate run, check that losing one bank on the V or one propfan or gun mount on the AC affects only the intended components. Inspect the original C-75 for unintended changes.

## Pilot and equipment checks

* C-75V. Check a tap and a hold of Flight Assist, both Alt keys and the arrow keys. Check manual lift, auto-hover, transition and recovery. Load the four Hammerheads and cargo, then practise an assisted rooftop landing on Feldspar. The dorsal load stays attached until commanded. On separate flights, unload all four on an apron and launch all four in level flight. Check held input, fuel, team, mass and rack clearance after each release.
* AC-75. Check all three pivots, recoil, clearance at the edge of each firing arc, magazine accounting, resupply and recovery after firing. The AI should track the runway with a side gun selected.
* C-75S. Check the four FS-12 nozzle assemblies in dry flight, at full reheat, while steering and with a failed engine. Verify the direction of each flame, nozzle, force and reversal. Repeat with cargo.
* KC-75. Inspect the tank mounts in both bays. Connect five compatible allied receivers. Compare fuel sent and received. Check hose separation, loss of one fuel source, reserve cutoff and complete retraction.
* C-75, V and S. In the cargo panel, check the IFV class label and mass. Release a vehicle in flight and verify that the live cargo count and mass decrease and separation increases. With the laser installed, compare the native effectiveness curve at multiple target altitudes. Confirm the cockpit missile warning blinks on an incoming threat and clears afterward.

## Checks for 0.1.2

* Select all three 155 mm options and return to the 120 mm default. Check empty bay panels, resting angle, recoil, blocked shots toward the engines and service after firing. Check both forward gun loops by ear during a burst.
* With a designated target, check the 155 mm conventional hit, railgun direct fire and the nuclear shell on separate offline sorties. Check denial with no target and no automatic nuclear fire. Inspect warhead inventory before and after purchase and partial rearm.
* Check C-75S vector indications against individual exhausts under thrust. On the KC-75, watch for the gear, reserve and clearance cues while servicing a supported fighter.

## AC-75 in 0.1.4

* Inspect the MADGMS resource against the seven pitch parts. Check that the four forward choices remain in order and the 35 mm starts at 360 rounds. Compare its sound, ammunition and firing rate with the CAS1 35 mm.
* Capture each port with the same camera as 0.1.3. Check recoil and rotation, the muzzle socket against the transformed mesh, the edge of the opening through the aiming cone, and line of fire against the active colliders.
* Save and reopen the railgun preset with the native transport alongside. Check the 35 mm on a remote player's aircraft and compare the counters after a burst.

## AC-75 in 0.1.5

* Compare all ten gun options against 0.1.4 from matching camera positions. Check the painted covers against the cheek, wing root and tail boom. Check the renderer material references before and after aiming, including the distance meshes. Inspect exposed steel, seals and the nuclear marking separately.
* Include the rail guides in clearance checks through the full aiming cone at both ends of the recoil stroke. Compare the firing point with the barrel tip and check for intersections with the aircraft's own colliders.
* Repeat the loadout, Mission Editor and two-instance checks above with the packaged build.

## AC-75 in 0.1.6

* Check the edge of the flexible cover on both LODs, at rest and with the guns tracking. Compare baked outer vertices with the fixed frame and the inner vertices with the receiver.
* Check the installed barrel mesh at each muzzle, especially the resized naval railgun. Repeat port clearance, firing, editor and paired checks on the packaged build.
