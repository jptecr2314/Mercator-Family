# Offline verification

These checks use separate test profiles on Nuclear Option Cold Front, BepInEx 5.4.23.6 and Blueprinter 2.2.1. Keep personal saves and other plugins out of the test profile. Use the exact ZIP you plan to install.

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

## Paired checks for 0.1.3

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
