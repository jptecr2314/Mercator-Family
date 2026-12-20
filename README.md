# Mercator Family · 0.1.1 Beta

Experimental single-player plugin for Nuclear Option 0.35.2 Cold Front (Steam build 27525286). Tested with BepInEx 5.4.23.6 and Blueprinter 2.2.1. Install those dependencies separately. With the game closed, merge the included BepInEx folder into the game folder. Replace any earlier MercatorVTOL.dll. Keep only one copy. Keep the mod enabled for saves using JP_C75V, JP_C75S, JP_AC75 or JP_KC75. Remove BepInEx/plugins/MercatorVTOL and restart before multiplayer.

Choose **C-75** in the inventory at a Mercator base. Select the original **C-75**, the **C-75V** VTOL transport, the **AC-75** gunship, the **C-75S** fast transport or the **KC-75** tanker. Each has its own purchase and stock.

The weight indicator is advisory. You can still launch above the rated mass. Excess weight affects acceleration, climb and hover margin. Check runway length and available lift before departure.

**AI operations.** Assign the C-75V to a full-size runway. Its AI uses the standard Mercator landing profile and may go around when traffic is ahead. The pilot controls vertical flight, including precision landing. Leave the simulation at normal speed for approaches.

## Offline availability

The inventory and hangar use the current session when offering variants. Use single-player or the Mission Editor. No multiplayer support is included. The AC-75 measures the three gun openings on the installed C-75 once at registration. The plugin builds the mounts and openings in memory. The FS-12 nozzles and dorsal aircraft come from the running game.

## Choosing a Mercator

Prices cover the airframe only. The original C-75 keeps its in-game price and description.

| Model | Price | Mission |
| --- | ---: | --- |
| C-75 | $280m | Move heavy armour and supplies between airfields in the standard twin-boom transport. |
| KC-75 | $307m | Extend fighter patrols with 42 tonnes of additional fuel and five hose-and-drogue stations for allied FS-20s. |
| C-75S | $328m | Deliver urgent cargo between runways. Four independently vectored engines add agility and afterburners provide bursts of speed at high fuel cost. |
| AC-75 | $352m | Circle a target to the left and support ground forces with three side-firing stations, including an optional 120 mm howitzer. |
| C-75V | $374m | Reach landing zones without a runway using twelve lift jets and Auto Hover. Fit the dorsal rack to ferry aircraft. |

## KC-75 Mercator

For an unassisted departure, start with the **55% fuel** preset and clear external mounts. In an earlier North Boscali trial we began raising the nose at 53 m/s and reached 2 m above the runway after about 1,200 m. Leave room to climb. At 75% and 100% fuel the same runway was too short in unassisted trials. Full fuel is available for air starts.

Choose KC-75 for runway operations. Two auxiliary tank assemblies replace the cargo and bomb bays. Each pair of cylinders rests on fixed crossmembers above the belly doors. The fuel slider fills the whole aircraft, including 42,000 kg of additional storage at 100%. Four wing hoses and a fifth hose beneath the centre of the ramp deploy automatically for friendly FS-20s. Transfer draws only from healthy auxiliary cells, stops at 52,500 kg of total fuel or when the receiver is full, and uses up to 12 kg/s per connected probe.

Fly straight with the gear up, above 60 m radar altitude and faster than 60 m/s. Approach from behind within 145 m, match heading and close at less than 15 m/s. Let the reels pay out for six seconds. On each wing the left basket flies ahead of the right one, viewed from behind. From left to right the hoses pay out 15, 39, 26, 18 and 36 m. This keeps the long hoses on the probe side of the forward receivers. The right-side probe opens as you approach a free station. Follow the amber ring from behind and reduce relative speed below 3 m/s. Bring the tip through the mouth and hold it in the centre for a moment. Green indicates flow. Ease back to separate. Lowering the gear ends service. AI aircraft still need a suitable flight path. The system does not fly the rendezvous for you.

### Request a tanker

The stock FS-20B works with Mercator and its required dependencies. Install the optional [FS-20 Vortex Family](https://github.com/jptecr2314/FS-20-Vortex-Family/releases/tag/fs20-v0.7.9.1) for the other variants. Its integrated receiver, radial menu and probe take precedence. Remove the old standalone FS20Buddy.dll if using Vortex Family.

1. Use single-player and place an allied KC-75 in the mission. Give the tanker fuel in the auxiliary cells and allow room for a wide turn. No KC-75 is spawned by this plugin in response to a call.
2. Fly the fighter above 120 m AGL with gear up, above 75 m/s and below 98.5% fuel. Hold **REFUEL** in the radial menu for 0.4 seconds. Centre the stick, then release over **Request Refueling**. You can also release on REFUEL and reopen the menu within five seconds.
3. Follow the bearing, distance, altitude and speed. Join behind the **centre** basket when cleared. If another aircraft is using it, wait for your turn. The probe extends automatically on final approach. **Extend Probe** is also available. **Cancel Request**, **Retract Probe** and **Disconnect** end the approach or transfer.
4. Within 400 m the tactical screen can show **AAR RX** or **AAR TX** when target and landing video are inactive. Move the diamond toward the centre. Watch the gap and closure rate. Confirm a green ring and a rising kilogram count. When the AI tanker banks, follow the bank cue and match its turn. You retain control of your aircraft.

### Fly the KC-75

By default the five hoses still deploy for compatible traffic that joins by proximity. For a coordinated rendezvous, fly level above 500 m AGL at about 160 m/s with gear up and fuel to spare. Hold **REFUEL**, select **Available for Refueling**, then **Deploy Hoses**. When the assigned pilot is in position and the reels are fully extended, use **Clear for Contact**. **Breakaway** and **Retract Hoses** interrupt service. **End Service** closes the station. Select **Available for Refueling** again to reopen it.

Coordinated requests use the centre hose one at a time. The other four stations allow formation contacts in automatic proximity mode. Five simultaneous contacts require a formation already flying in position. A pilot commanding the hoses uses the cleared centre station. Lowering the gear ends transfer.

### AI and optional Vortex integration

An available AI KC-75 can accept a friendly request within 50 km. It aims for 160 m/s and a 10.5 km orbit, usually entering the turn after contact. Near the map boundary or after a long approach the turn may start earlier. A turn needs space and cannot guarantee clearance from a boundary or terrain.

Unengaged AI fighters at 16–38% fuel may join. The queue accounts for fuel, pilot requests, distance and waiting time. AI receivers aim for 82% and then drop back. A damaged station, low reserve, an unstable approach, a threat or a timeout can interrupt a sortie. Disable **KC-75 / AI receivers** in the plugin configuration to stop automatic fighter requests. Mercator also respects the Vortex Family AI receivers setting when the integration is active.

The KC-75 handles eligible calls when available. Otherwise the Vortex Family's own Buddy system can handle the request. Multiplayer remains unsupported. Disable Mercator before joining a server.

## C-75S Mercator

Use a runway. The S keeps the C-75 cargo bays, engine inlets, thrust reversers and wing stations. Swept pylons carry four slimmer nacelles, each with the FS-12 Revoker nozzle, glow and flame from the installed game. All three move together on each engine. Advance the normal throttle to **100%** with reverse stowed. Reheat builds as the engines spool up. Reduce to **99% or less** for dry operation. Reheat adds up to 50% of the static dry rating per engine and uses extra fuel. Reverse and engine failure cut reheat. The engine damage volumes move and scale with the pods. The S does not have the V's lift jets or dorsal transport rack.

The flight controller automatically steers all four nozzles using the existing pitch, yaw and roll controls. It uses the current centre of mass and the filtered control inputs with or without afterburner. Maximum travel is a 20° cone at 100°/s. Upward exhaust travel is limited to 10° for wing clearance. Authority rises between 35 and 75 m/s and fades between 145 and 270 m/s. Lateral deflection is inhibited below 3 m radar altitude. Reverse centres the nozzles. A failed engine stops vectoring independently.

Keep flight assist on for load-sensitive pitch and roll control. The existing all-moving stabilizers respond faster and assist roll. The flaperon on the rising wing moves down by up to 12° while both spoilers on the descending wing rise by up to 33°. The normal airbrake command retains priority. With the gear down the extra wing control is reduced to 40%. The controller also backs off with heavy loads and at high speed. Allow extra room for recovery when loaded. The pitch limiter is a soft target and can overshoot.

## AC-75 Mercator

Use a runway. The six propfans are driven by the game's engine model with adjusted thrust and fuel consumption curves. Each rotor turns with its own engine. A takeoff test at about 259.5 t, with 38% fuel and no JATO, reached 2 m above the strip after approximately 961 m. Allow more room for other loads or conditions.

This revision adds dedicated wing fairings, intake vanes, ten swept blades per engine, recessed exhausts and three gun ports cut into the port side of the AC-75. All three pivots sit 22.4 cm inside the skin at the same height, approximately 8.5 m apart. Each mount has a recessed bearing, a flexible seal and a removable panel. An empty station restores its original skin. The plugin reads the installed aircraft mesh at runtime and the port cutouts require a graphics device with GPU readback support. The two forward rotary choices spin their barrels. The 25 mm option uses a twin-barrel model with the game's original ammunition and firing logic. The middle and aft guns retain the original recoil animation. The heavier 120 mm has a two-port muzzle brake. Surface finishes use four original texture maps embedded in the plugin.

After resupply the AC-75 now counts the loaded rounds separately from spare magazines. A reload already under way keeps its timer. When a side gun is selected, the AI pilot follows the aircraft’s direction of travel. Turret aiming and manual flight controls stay independent. On short final below 14 m, the AI also raises its aim point if descent is too steep. The normal controls, brakes and damage model remain active. Use normal speed for landings.

The Gun Bay takes the place of the cargo loadout. Select each station separately in the hangar.

| Station | Standard | Alternatives |
| --- | --- | --- |
| Forward | 30 mm rotary · 900 rounds | 20 mm rotary · 1,500 or 25 mm autocannon · 1,000 |
| Middle | 57 mm cannon · 180 rounds | 76 mm guided cannon · 100 |
| Aft | 120 mm howitzer · 40 rounds | Empty |
| Power | GX-5 module | Empty |

The Heavy preset pairs the 20 mm and 76 mm. JAL, JATO and dorsal radar remain optional. The gunship carries 180 flares. The nose camera uses the game's EO/IR system and a dedicated tracking head in place of the laser. This variant has no lift pack or dorsal aircraft carrier.

Choose a gun with the game's weapon selector. In cockpit view, look left and down toward the target. The turrets follow the pilot's view or a designated target. Keep the target within the port arc and wait for alignment before firing. The forward and middle guns need extra depression to clear the propellers. At zero traverse, the forward gun covers 20–52 degrees below horizontal, the middle gun 16–52 degrees and the aft gun 12–52 degrees. The firing cones narrow toward the sides. Other guns can engage automatically when the game's turret auto control is enabled. Leave unwanted gun positions empty to carry just one weapon.

The 120 mm gun reloads one round at a time in about five seconds. The shell uses the native guided projectile system. A single shot hit a designated stationary AFV8 in the offline test with both other gun stations empty. The six propfans retain the underlying turbine simulation and engine audio. The gun ports modify only the rendered AC-75 skin. Blades and mounts use their parent parts for damage and collision. The clearance measurements concern the displayed geometry. They do not validate structural strength or individual blade strikes. The test flights used scripted pilot inputs in a private offline session. In a 12 second test at 64% throttle, the armed AC-75 used 25.0 kg of fuel and the empty C-75 used 31.3 kg. The aircraft differed in weight and final speed. Range, combat endurance and moving target accuracy remain unverified.

## C-75V Mercator

Start the engines, taxi clear of the roof and leave the gear down for takeoff. The following instructions apply to the C-75V only.

### Dorsal transport

Use **Dorsal** in the C-75V loadout strip. Select **4× Q-4D Hammerhead** for four folded drones in two pairs (about 9,896 kg total), **FS-20** for one Vortex (9,080 kg) or **FS-12** for one Revoker (8,680 kg). **None** removes the load and saddles. A new preview starts empty. Check the gross weight in the hangar before flying. The internal cargo bays are still available. Fuel, internal cargo and the dorsal load all count toward the 370,000 kg limit.

The optional AESA radar uses the same space. Fitting the radar removes the dorsal load and locks the picker. Remove the radar to select aircraft again.

The optional FS-20 Vortex Family mod adds the A, AHS, C, CHS, T and NA to this list when registered. Vortex Family 0.7.8.0 passed selection and weight checks for all six in the hangar. The earlier 0.6.0 flight tests used the stock FS-20 and FS-12. The C-75V works without Vortex Family.

This is a fixed ferry load for the current single-player sortie. It adds the aircraft's dry mass high on the fuselage and shifts the center of gravity. The carried model has no separate pilot, fuel, weapons, collision or damage model. It cannot launch, land, transfer inventory or persist through a saved game. Aerodynamic interference and the added airframe's own drag are not modeled.

The C-75V fits six individual lift jets in each wing root. Each outlet has a recessed socket, moving nozzle, sixteen petals and a separate glowing throat. Both sides use the same lift lever. The flight controller steers the nozzles automatically. For the earlier eight-jet layout, use the separate 0.2.0 package. Only one version can be active at a time.

## Pilot controls

This version follows the game's **Flight Assist** and **Brake** bindings. The keyboard examples below use F and B. Rebinding either action in Nuclear Option also changes the C-75V. Hold time for Flight Assist comes from the game. Old plugin shortcut entries are ignored. The controls apply only to the local single-player C-75V.

| Input | Result |
| --- | --- |
| Tap **F** | Arm manual lift on the ground. In VTOL, switch between manual lift and automatic lift control. |
| Hold **F** | Enter AUTO VTOL. In automatic flight, hold again for transition to cruise. During automatic landing, hold to abort to hover. |
| **Alt + ↑ / ↓** | Increase or decrease lift jet power manually. |
| Hold **B** in **FCS AUTO HOVER** | Request precision landing with gear down. |

## Manual lift and short takeoff

* Hold **Alt + Up** to raise lift power and **Alt + Down** to lower it. Either Alt key works. Release the keys to hold the selected power. Moving from 0 to 100% takes about four seconds. The arrows alone retain the game's own bindings. Release both arrows before using reverse.
* Start the engines. Tap **F** below 115 m/s to open the lift ports for manual use. Tap again at zero LIFT to close them. You can also apply Alt + Up directly. The main throttle drives the four cruise engines. LIFT sets the twelve additional jets. Watch actual thrust in kN and vertical speed in m/s. Allow time for the intakes to open and the lift jets to spool up.
* For a short roll with 35% fuel and an empty hold, try **40% LIFT** and full main throttle. Ease the nose up as speed builds and relax the stick after liftoff. Lift assist fades from 80 to 115 m/s of forward speed, then clears automatically. Avoid dropping lift abruptly at low airspeed.
* For vertical takeoff with manual power, keep the main throttle at idle and increase LIFT gradually. Adjust for weight and vertical speed. Manual power stays fixed when you release the keys, so a light aircraft can climb very quickly.
* At **100% LIFT** the lift jets engage afterburners once fully open and spooled, below 80 m/s in forward assist. Reducing LIFT cuts reheat immediately. Full cruise throttle alone leaves reheat off. Reheat uses extra fuel.

## Automatic VTOL

* Start at idle and hold **F** until AUTO VTOL appears, then release. Raise throttle to about **88%** for vertical takeoff. Use **60%** to hover. At 100% throttle in this mode the controller commands reheat. The system regulates vertical speed and does not follow terrain.
* Use small pitch and roll inputs to drift, yaw to turn and center the stick to brake. Tap **F** in AUTO VTOL to take over lift power at the current thrust setting. The panel changes to MANUAL VTOL and the forward engines remain suppressed. Alt + Up/Down also takes over lift power. Set 60% throttle and tap **F** again to resume automatic control.
* To transition from AUTO VTOL or FCS AUTO HOVER, climb clear of terrain, hold **F** until TRANSITION appears, apply full throttle and raise the gear. Maintain clearance until the transition finishes near 115 m/s. Manual lift changes are locked during this transition.
* To return, slow below **145 m/s** and leave room to brake. Hold **F** to deploy and set 60%. In one test, slowing from 130 m/s to below 1 m/s took about 3.78 km and 54.5 seconds. Keep monitoring altitude and terrain.
* Lower the gear. Try 50–55% for a gentle descent. Ease back to idle on touchdown. Hold **F** at idle on the ground to return to taxi mode.

## Precision flight control

Start the lift jets well clear of buildings. Hold **F** for AUTO VTOL, extend the gear and stabilize at **60% throttle**. Before arming, slow to less than 4 m/s horizontally and less than 2 m/s vertically. Allow the lift jets to spool fully. The FCS uses the same twelve jets and the measured mass and center of mass. It has no separate source of thrust.

* Center the stick and wait for **FCS AUTO HOVER**. Position hold engages automatically when stable. Use small pitch and roll inputs to move at up to 2.4 m/s per axis. Yaw changes heading. Release the stick and return the throttle to 60% to hold. A small throttle change (try 52% or 68%) trims altitude.
* Release any previously held brake, then hold **B** for at least 0.6 seconds or the game's long-press delay, whichever is longer. Wait for the landing indication. Outside the Feldspar approach it checks for level, fixed ground below all five gear stations and descends vertically. Start 7–105 m above the surface, keep the controls centered at 60% throttle and hold the brakes. The panel shows the horizontal offset and height above the landing point.
* Hold **F** during approach to abort into position hold. A tap also aborts an active approach. A deliberate stick input or throttle change also interrupts descent. Outside 46–77% throttle you resume normal AUTO VTOL control. Allow room for the aircraft to arrest the descent. Alt + Up/Down selects manual lift.
* After **FCS LANDED**, keep the brakes on, set idle and hold **F** to leave VTOL.

### Feldspar, Ignus Archipelago

Look for the stepped skyscraper with trees on open terraces and a circular platform projecting from its northwest face. Approach from the open side, pointing toward the tower. Try a hover 55 m out, 20–30 m above the deck, heading 140°. The platform is about 312 m above sea level. In FCS AUTO HOVER, hold **B** and check for **FCS FELDSPAR**. The approach activates within 100 m horizontally, within 22 m of the approach centerline and within 22° of the requested heading. It verifies the local tower collider, uses a fixed deck height across the edge and aims the nose gear toward the short walkway. Wings and tail will extend far beyond the platform.

This is a surveyed approach for one tower. For other sites, the pilot must check the clearance of the wings, nose, tail and approach path. The controller samples wheel support. It cannot plan around buildings, moving objects or traffic. In a previous 130 t bench run, starting at rest in midair with closed lift ports cost about 103 m of altitude before the sink stopped. That measurement describes one cold start. Approach the building only after establishing a stable hover.

## C-75V prototype limits

The six lift jets in each wing root share its damage state. The experimental flight model adds 15 t and uses nominal sea-level ratings of 400 kN dry and 472 kN with reheat per jet. Actual output varies with air density, engine response, attitude corrections and damage. These are gameplay settings. An automated offline test of version 0.6.0 landed on the Feldspar platform with an FS-20 on top, 130 t of cargo (MBT1 and MBT) and 27% starting fuel, about 367.2 t in total at spawn. This is one tested load and approach. The bench spawns the aircraft in flight, then uses the same FCS as the pilot for alignment and landing. Results vary with load distribution, altitude, damage and approach. No autonomous rooftop landing is provided. Optional aircraft mods have separate version requirements.

## Credits and source

Mercator Family by **Jpgamer4045d**. An unofficial mod for Nuclear Option by Shockfront Studios. The plugin uses the licensed game's models, materials, effects and cargo catalog at runtime. Install BepInEx, Harmony (included with BepInEx) and Blueprinter separately. The hose and receiver code is adapted from the author's FS-20 Buddy Store 0.4.0.

AI assistance was used for implementation, flight control logic, procedural geometry, textures, documentation and test tools. The source package includes the MIT license for the author's contributions, attribution, AI disclosure and build instructions. Game and dependency rights remain with their respective owners.
