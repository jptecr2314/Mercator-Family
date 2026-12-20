# Offline verification

These checks use a separate single-player profile on Nuclear Option 0.35.2 (build 27525286), BepInEx 5.4.23.6 and Blueprinter 2.2.1. Keep personal saves and other plugins out of the test profile. Use the exact ZIP you plan to install.

## KC-75 and Vortex Family

* Run the stock B with only Mercator and its dependencies. Repeat with Vortex Family installed. A receiver cockpit should have exactly one active probe. Check that the Vortex menu still handles requests without an available KC-75.
* In the fighter, request service, check the bearing and range, extend the probe and cancel. Verify that the request action returns and the probe retracts. In the tanker, offer service, deploy, clear, break away and stand down. Try a clearance in a steep bank and after a change of receiver.
* Fly an AI pair with no position control after spawning. Record fuel, separation, airspeed, bank, contact and exit. Repeat with two eligible fighters. Check which one joins first and whether the other holds clear.
* Test five formation contacts separately from the guided queue. Sum the five measured deliveries, compare changes in the tanker's auxiliary cells and the receivers, and check that gear extension stops transfer. Check a leaking auxiliary cell and the reserve cut-off.
* Confirm that landing and target video take priority over the alignment page. Distinguish instrumented tests from manual control and visual assessment.

## Package and inventory

* Run Inspect-Package.ps1 against a fresh rebuild. Check all four AC-75 paint inputs and the seven generated receiver materials against the inventory.
* In a separate offline test profile, verify availability for all four variants in single-player and the editor. Check the game's inventory restriction, hangar list and spawn permission queries for multiplayer and server-waiting states. Only the original C-75 should remain available from this family. Verify that the native hangar array stays unchanged across transitions. These checks do not certify network play.

1. Run Test-Package.ps1 on the downloaded plugin ZIP. Compare the two hashes with the release record.
2. Check the C-75 selector at an airbase with a suitable hangar. Expect the base model and all four variants. Change aircraft, buy, sell and reopen the menu. Check the price, slot selection and displayed description on each model.
3. Select a heavy KC-75 loadout. Verify that the weight warning appears and the Fly button remains available. Check the aircraft and gross weight after selecting Fly.

## Mission Editor and runway

1. On Heartland, place the original C-75 and the four variants on the same team with a large, friendly runway. Start airborne at 135 m/s with 38% fuel. Fit the AC-75 with its 30, 57 and 120 mm stations. Save, reload from disk and reopen the mission. Check all five identifiers, fuel levels, stores and factions. Play from the editor.
2. Observe the AI at normal simulation speed. Track each approach, go-around, touchdown, settled gear contact, airframe health and rollout. Repeat with the original and the V in each other's starting positions. Check that a pilot waiting for the runway can rejoin the pattern.
3. In a separate run, check that losing one bank on the V or one propfan or gun mount on the AC affects only the intended components. Inspect the original C-75 for unintended changes.

## Pilot and equipment checks

* C-75V. Check a tap and a hold of Flight Assist, both Alt keys and the arrow keys. Check manual lift, auto-hover, transition and recovery. Load the four Hammerheads and cargo, then practise an assisted rooftop landing on Feldspar. The dorsal load stays attached.
* AC-75. Check all three pivots, recoil, clearance at the edge of each firing arc, magazine accounting, resupply and recovery after firing. The AI should track the runway with a side gun selected.
* C-75S. Check the four FS-12 nozzle assemblies in dry flight, at full reheat, while steering and with a failed engine. Verify the direction of each flame, nozzle, force and reversal. Repeat with cargo.
* KC-75. Inspect the tank mounts in both bays. Connect five compatible allied receivers. Compare fuel sent and received. Check hose separation, loss of one fuel source, reserve cutoff and complete retraction.
* C-75, V and S. In the cargo panel, check the IFV class label and mass. Release a vehicle in flight and verify that the live cargo count and mass decrease and separation increases. With the laser installed, compare the native effectiveness curve at multiple target altitudes. Confirm the cockpit missile warning blinks on an incoming threat and clears afterward.
