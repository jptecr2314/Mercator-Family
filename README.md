# Mercator Family · 0.1.4.5 Beta

Experimental aircraft family for Nuclear Option Cold Front (Steam builds 27525286 and 27560655). Use BepInEx 5.4.23.6 and Blueprinter 2.2.1 or 2.2.2. For the optional Aryx aircraft, see the [receiver guide](#optional-companion-for-aircraft-by-aryx). Install those dependencies separately. With the game closed, merge the included BepInEx folder into the game folder. Replace any earlier MercatorVTOL.dll. Keep only one copy. Keep the mod enabled for saves using JP_C75V, JP_C75S, JP_AC75, JP_KC75 or JP_KC75T. Remove BepInEx/plugins/MercatorVTOL and restart before joining an unmodded server.

Choose **C-75** in the inventory at a Mercator base. Select the original **C-75**, the **C-75V** VTOL transport, the **AC-75** gunship, the **C-75S** fast transport, the **KC-75** jet tanker or the **KC-75T** turboprop tanker. Each has its own purchase and stock.

**Download check** — Use the [official releases](https://github.com/jptecr2314/Mercator-Family/releases). Compare the ZIP's SHA-256 with the value on the matching release. If security software blocks a download, leave it blocked. Report the release, detection name and security intelligence version without posting private paths. A matching hash confirms file identity only.

### Paint schemes

The five variants accept the stock **C-75 Mercator** livery tag on their shared airframe surfaces. New nacelles, propellers and other custom parts use separate materials. If a paint is missing, compare with the stock C-75 in the same faction and check the livery installation. For a report, include its name, faction and a comparison screenshot.

### Finding the controls

**TNK** assigns an orbit. Look on the left below HUD first, then on the right. The button takes the first spare position. The hint appears for eight seconds on first opening the expanded map and reappears on hover. If another mod occupies every page, Mercator leaves those controls intact.

**REFUEL** calls for fuel. In Controls, bind **Radial Menu** to a keyboard or HOTAS button. Open the wheel, point to **REFUEL** for 0.4 seconds, return the stick to centre, then select **Request Refueling**. A quick release on REFUEL lets you reopen the menu within five seconds. Use **Cancel Request** to leave the queue. Choose **Auto Contact** for an assisted final approach to a KC-75 or KC-75T.

### First flight

| To do this | Start here |
| --- | --- |
| Launch a Hammerhead | In the C-75V loadout, remove the dorsal radar and select **Dorsal → 4× Q-4D**. Fly level, gear up, at 150 m AGL and 95 m/s or more. Hold **Alt + O** for 0.5 s, release and wait for separation. The rack has a separate control outside the weapon wheel. FS-12 and FS-20 are transport only. |
| Plan a tanker orbit | Expand the tactical map. Look for the **TNK** hint next to a side button, choose the model and click **Pick centre**. Select the point and press **Request tanker**. |
| Request fuel | Use a friendly KC-75 or a mission with spare KC-75s and AI slots. Retract movable gear and fly above 120 m AGL and 75 m/s (65 m/s for the Chicane, Ibis and RAH-72). Open **Radial Menu**, hold **REFUEL** for 0.4 s, then select **Request Refueling**. Follow **JOIN LEFT INNER** with a probe or **JOIN BOOM** with a fuel door. |
| Fly the tanker | Start at 55% for a runway departure. Fly above 500 m AGL. Match the assigned speed below. In **REFUEL**, choose **Available for Refueling**, **Deploy Station**, then **Clear for Contact** when ready. Use **End Service** before receiving fuel yourself. |
| Find the gunship controls | Select an AC-75 gun and put the target below the left wing. Follow **PORT** on the display. The middle guns stop 16° below horizontal to clear the propellers. |

### If clicking C-75 gives you only the stock aircraft

1. Use **Mercator-Family.zip** from the release assets. The source archive is for developers. Check for one copy of `BepInEx/plugins/MercatorVTOL/MercatorVTOL.dll`.
2. Check a fresh `BepInEx/LogOutput.log` after starting the game. Look for Blueprinter, **Loading [Mercator Family 0.1.4.5]** and **Registered C-75V Mercator**. If the log did not update, check the BepInEx installation first. If only one variant is missing, check the first registration error and which C-75 mounts are present.
3. A previous build could stop at an AutoAim parameter called `toDestination`. Check for a duplicate older DLL if that message returns. A bay extension can add or move cargo slots. The tanker and gunship still need their original rocket and dorsal fittings. The gunship also needs the forward power socket.
4. For a shorter selector, set **Inventory → Tanker only** to **true** in `BepInEx/config/jp.nuclearoption.mercatorvtol.cfg` and restart. This shows the original C-75 and both tankers locally. Leave it off to see all six. All aircraft stay registered for saved missions and multiplayer.

The weight indicator is advisory. You can still launch above the rated mass. Excess weight affects acceleration, climb and hover margin. Check runway length and available lift before departure.

**AI operations.** Assign the C-75V to a full-size runway. Its AI uses the standard Mercator landing profile and may go around when traffic is ahead. The pilot controls vertical flight, including precision landing. Leave the simulation at normal speed for approaches.

## Flying together

1. Put the same Mercator ZIP on the host and **every client**. Use matching game, BepInEx, Blueprinter and aircraft mod builds. Restart after changing the set. In the Mercator configuration, leave **Multiplayer → Matching sessions** enabled.
2. Start a private session and join normally. After game authentication, Mercator compares the aircraft registry, plugin builds and equipment. An incompatible client may disconnect or time out before loading. If this happens, check BepInEx/LogOutput.log for the Mercator admission messages and compare the installed builds.
3. Pick **C-75** in the inventory, select your variant and use a compatible airfield. Each pilot flies their own aircraft. The host handles dorsal releases, assigns KC-75 stations and meters fuel. The other players see the lift jets, thrust vectoring, rack, boom and hose positions. The game handles gunfire and damage.

Multiplayer is a local-network beta. Two game processes on one computer were used for development. Internet latency, public servers, dedicated servers and multi-crew handovers during contact remain unverified. A matching registry is a compatibility check, not anti-cheat.

## Availability

The inventory and hangar use the current session when offering variants. Use single-player, the Mission Editor or a matching multiplayer session. The AC-75 measures the three gun openings on the installed C-75 once at registration. The plugin builds the mounts and openings in memory. The FS-12 nozzles and dorsal aircraft come from the running game.

## Choosing a Mercator

Prices cover the airframe only. The original C-75 keeps its in-game price and description.

| Model | Price | Mission |
| --- | ---: | --- |
| C-75 | $280m | Move heavy armour and supplies between airfields in the standard twin-boom transport. |
| KC-75 | $307m | Four jet engines for fast rendezvous. Carry 42 tonnes of extra fuel and use the centre boom or four wing hoses. |
| KC-75T | $307m | Six engines from the AC-75, each driving two counter-rotating ten-blade scimitar propellers. Same extra fuel, boom, hoses and controls as the jet. |
| C-75S | $328m | Deliver urgent cargo between runways. Four independently vectored engines add agility and afterburners provide bursts of speed at high fuel cost. |
| AC-75 | $352m | Circle a target to the left and support ground forces with three side-firing stations, with a choice of 120 mm and 155 mm guns aft. |
| C-75V | $374m | Reach landing zones without a runway using twelve lift jets and Auto Hover. Fit the dorsal rack to ferry aircraft. |

## KC-75 and KC-75T Mercator

Both models have independent stock. The Ibis, Chicane, Cricket, Brawler, Tarantula, Compass, Vagrant, OA-27 and RAH-72 prefer the KC-75T. Other receivers prefer the KC-75 jet. The Brawler still uses the centre boom at 160 m/s.

The radio service checks available tankers within 50 km first. It prefers the requested model, then weighs distance and queue length within that model. If only the other model is available, it can answer immediately. If neither is available, the first caller determines which model HQ tries to launch. HQ checks team reserves, AI slots and compatible bases. If the preferred model cannot launch, HQ can try the other. An outbound tanker can serve additional callers. Keep the same mod build on all peers. Both tankers can also receive fuel through a dorsal door when their own equipment is stowed and service has ended.

For an unassisted departure in the jet, start with the **55% fuel** preset and clear external mounts. In an earlier North Boscali trial we began raising the nose at 53 m/s and reached 2 m above the runway after about 1,200 m. Leave room to climb. At 75% and 100% fuel the same runway was too short in unassisted trials. Full fuel is available for air starts.

Choose KC-75 for runway operations. Two auxiliary tank assemblies replace the cargo and bomb bays. Each pair of cylinders rests on fixed crossmembers above the belly doors. The fuel slider fills the whole aircraft, including 42,000 kg of additional storage at 100%. The tanker draws from healthy auxiliary cells at up to 24 kg/s through the boom or 12 kg/s per wing hose and keeps 52,500 kg in reserve.

### Send an AI tanker to a map orbit

1. Join a faction, expand the tactical map and press **TNK** on the side of the map. Choose **KC-75 Jet** or **KC-75T Prop**. Each faction can maintain one planned orbit of each type.
2. Choose **Pick centre**, then click the map. Right-click cancels placement. The amber ring is your draft. Keep the entire ring at least 1.8 km inside the map.
3. Set altitude above sea level (1,500–8,500 m), radius (6–24 km), speed (120–215 m/s for jets, 120–180 m/s for propfans) and left (counterclockwise) or right (clockwise) turns. Try 3,000 m, 10 km and 160 m/s to start. Allow more room for faster aircraft and terrain.
4. Press **Request tanker**. Your team needs AI dispatch enabled, aircraft above reserve and a compatible friendly airbase. When all enabled AI slots are occupied, the order waits for a deployment slot. You can edit the queued orbit or press **Cancel** and confirm. A queued order consumes no aircraft. The pilot taxis out and takes off. Check the status, measured altitude, speed and fuel while it climbs. The cyan ring marks the assigned orbit.
5. Use **Move centre** or change the settings and press **Apply changes** to retask the same aircraft. **Return** requires confirmation. Press **TNK** again to close the page. Closing the map leaves the order active.

The tanker stays on station without a mission countdown. For fuel, use the separate **REFUEL** radio call and fly to the tanker. Its speed adapts to the assigned receiver. Terrain and flight safety can override your settings. A tight turn may take more space than the planned radius.

An incoming missile interrupts contact and gives control back to the game's defensive AI. After the alert clears, the tanker regroups for 18 seconds, favouring a friendly airborne jammer if one is active, then tries to recapture the orbit. Countermeasures depend on the alert, available equipment and native AI. A damaged engine, major structural damage, depleted transfer cells or the 52.5 t reserve can end the mission. Approach, go-arounds and landing use the game's pilot.

In matching multiplayer, clients issue requests from the pilot seat. The host checks orders and owns the simulation. The requesting pilot can move or recall their station. The host can override orders. Clients receive updates about their own faction.

### Pick the right station

* **Station selection** — An assigned receiver deploys its own station. A free approach selects one compatible station and holds it while you close in. If flying the tanker, **Deploy Station** arms service and waits for an assignment. **Stow Stations** reels in the equipment.
* **Boom damage** — Hard contact, projectiles and blast can damage the spar, telescoping tube or fins. At half integrity, delivery drops from 24 to 12 kg/s. A broken boom disconnects immediately. The wing hoses remain available. Repair the ramp at base to restore the boom.
* **Centre boom** — C-75 Mercator, SFB-81 Darkreach, AB-4 Alkyon, A-19 Brawler, FS-12 Revoker and Q-4D Hammerhead. The Revoker's fuel door sits behind the cockpit. The Mercator variants, FS-32SV, Courier, AAC-29 and BG-280 retain their existing doors. The optional A-10 adapter requires an identifiable nose and remains experimental.
* **Wing baskets** — EW-25 Medusa, KR-67 Ifrit, FS-20 Vortex, T/A-30 Compass, VT-7 Vagrant, CI-22 Cricket, UH-90 Ibis, SAH-46 Chicane and VL-49 Tarantula. Vortex and Ifrit Family probes take priority when present. The Monarch keeps its own fitting. The Ibis and Chicane extend longer probes forward. From left to right the hoses extend 15, 39, 18 and 36 m. Keep clear of the rotors.
* **Experimental** — the hidden UFO uses the boom with exclusive access to the tanker.
* **Receiving in another KC-75** — select **End Service**, wait for the boom and hoses to stow, then request a tanker. Disconnect and close the door before offering service again.

For a proximity join, approach a friendly tanker from behind within 145 m, above 60 m radar altitude and faster than 60 m/s. Retract the gear on aircraft with retractable wheels. Match heading and reduce relative speed below 15 m/s. Allow six seconds for deployment. Once the hoses are out, line up within 8 m of the basket axis. A probe can start opening up to 60 m behind the basket. Slow to less than 3 m/s relative speed for the final approach. Only physical contact starts fuel transfer.

**Flying the AB-4** — put the open door about 14 m aft of the boom pivot and 9 m below it. Keep the wings level and reduce relative speed below 3 m/s. A green ring and a rising kilogram count confirm transfer. Ease back beyond the extension limit to disconnect, or select **Disconnect**.

**How the boom follows you** — the automatic operator steers with two independently moving fins. Local airflow and air density determine how much lift and drag each fin produces. The boom takes time to turn, especially at low airspeed. Make small corrections and let the nozzle settle. The telescoping tube handles changes in distance. The swivel at its end aligns the nozzle with the open receptacle and seats the collar against its rim. The green indicator on the nozzle confirms fuel flow. Abrupt movement can break contact and stop fuel flow. Use the same build on the host and every client.

### Optional companion for aircraft by [Aryx](https://github.com/Aryx3D)

Install only the original aircraft you want to fly. All seven aircraft and their assets belong to Aryx and are distributed separately. Mercator fits a receiver to each supported aircraft in flight. Keep matching mods on the host and clients.

| Original aircraft by Aryx | Connection | Preferred tanker | Speed |
| --- | --- | --- | --- |
| [OA-27 Cavalier](https://github.com/Aryx3D/Aryx-OA-27-Cavalier/releases) | Boom, behind the canopy | KC-75T | 95 m/s |
| [RAH-72 Knockout](https://github.com/Aryx3D/Aryx-RAH-72-Knockout/releases) | Basket, nose probe | KC-75T | 78 m/s |
| [F-16M King Viper](https://github.com/Aryx3D/Aryx-F-16M/releases) | Boom | KC-75 | 160 m/s |
| [F-22E Strike Raptor](https://github.com/Aryx3D/Aryx_F22E_StrikeRaptor/releases) | Boom | KC-75 | 160 m/s |
| [MC-260 Chimera](https://github.com/Aryx3D/Aryx-MC260-Chimera/releases) | Boom | KC-75 | 160 m/s |
| [FS-41 Eclipse](https://github.com/Aryx3D/Aryx-s-FS-41-Eclipse/releases) | Basket | KC-75 | 160 m/s |
| [F-99 Shrike](https://github.com/Aryx3D/Aryx-s-F-99-Shrike/releases) | Basket | KC-75 | 160 m/s |

In the Eclipse, align the probe on the right side of the cockpit with a wing basket. The probe extends automatically. In the Cavalier, follow **JOIN BOOM** and bring the upper fuselage just behind the cockpit under the nozzle. Use the AAR RX display to judge distance. The Knockout and Chimera need the tanker to themselves. The MiG-15 keeps its original configuration.

### Request a tanker

The stock FS-20B works with Mercator and its required dependencies. Install the optional [FS-20 Vortex Family](https://github.com/jptecr2314/FS-20-Vortex-Family/releases/tag/fs20-v0.7.9.1) for the other variants. Its integrated receiver, radial menu and probe take precedence. Remove the old standalone FS20Buddy.dll if using Vortex Family.

**Optional Ifrit receivers.** Use KR-67 Ifrit Family **0.1.13, port hatch r2** on every machine. That build supplies the left probe and registers the original Ifrit plus the B, both KRB aircraft, NGAD, EKT, X2, U and Z with the tanker. The 0.1.12 build lacks this adapter. Vortex Family is optional. Use one copy of each mod and keep the same set on both ends.

1. Place an allied KC-75 in the mission or have a teammate fly one. Give the tanker fuel in the auxiliary cells and allow room for a wide turn. A serviceable AI tanker orbits while waiting for calls. At reserve or under missile threat, the game's pilot takes over. The nearest available tanker within 50 km gets priority, with a penalty for a busy queue.
2. Fly the receiver above 120 m AGL with retractable gear up, above 75 m/s (65 m/s for the Chicane, Ibis and RAH-72) and below 98.5% fuel. Hold **REFUEL** in the radial menu for 0.4 seconds. Centre the stick, then release over **Request Refueling**. You can also release on REFUEL and reopen the menu within five seconds.
3. If no KC-75 can answer, the host can use a normal AI deployment. **AWAITING AI LAUNCH** allows 30 seconds for an opportunity. **TAXI / CLIMB** allows up to 180 seconds for departure and climb above 350 m AGL. These timers count simulation time until the request expires. You can cancel during either stage. An aircraft already launched stays in the mission.
4. Follow the bearing, distance, altitude and speed. On clearance, **JOIN BOOM** directs you to the centre and **JOIN LEFT INNER** to the long left hose. You can use **Open Fuel Door** or **Extend Probe** for a manual opening. **Close Fuel Door**, **Retract Probe**, **Cancel Request** or **Disconnect** ends the request.
5. Within 400 m, clearance and a deployment command let the probe or door start opening. The tactical screen can show **AAR RX** or **AAR TX** when target and landing video are inactive. Move the diamond toward the centre. Watch the gap and closure rate. Confirm a green ring and a rising kilogram count. When the AI tanker banks, follow the bank cue and match its turn. You retain control during manual refuelling.

### Auto Contact

Select **REFUEL → Auto Contact** in the receiving aircraft. This sends one normal request if you do not have one already. While **AUTO ARMED** is displayed, fly the rendezvous yourself. Join behind the assigned KC-75 or KC-75T, with gear up and hover off. Aim for 100–200 m astern at the same speed and heading. Centre the controls.

After clearance, the assist can engage within 300 m, with less than 65 m lateral and 45 m vertical offset and at most 12 m/s of relative velocity. It matches the tanker and waits for deployment. A dorsal receiver stays low until its fuel door is under the boom, then rises for contact. A probe receiver lines up with the basket. **AUTO / CONNECTED** shows fuel delivered. The tanker still controls clearance and fuel flow.

Use **REFUEL → Take Control** to resume manual flight with the request intact. A firm stick or rudder input or the brake also overrides active guidance. Use **Cancel Request** or **Disconnect** to end the operation. On handover the game resumes your manual throttle setting. Be ready to fly when the tanker breaks away, contact is lost, or transfer ends.

### Fly the KC-75

Watch the KC-75 cue for the current radial menu binding and the next step. The offer command requires gear up, at least 350 m above terrain, speed above 60 m/s, usable auxiliary fuel above reserve and clear reels. A higher, steady orbit gives the receiver time to join. If you select End Service, use the same menu to reopen the station.

For coordinated service, fly level above 500 m AGL. Aim for **78 m/s** with the Ibis, Chicane or RAH-72, **95 m/s** with the Cricket, Tarantula or OA-27 and **160 m/s** otherwise. These are in-game groundspeed targets. Check weight, terrain and available lift before slowing down. Break away if either aircraft cannot maintain level flight. Hold **REFUEL**, select **Available for Refueling**, then **Deploy Station**. When the assigned pilot is in position, use **Clear for Contact**. **Breakaway** and **Stow Stations** interrupt service. **End Service** closes the station.

The queue clears one receiver at a time. Automatic proximity mode allows independent contacts. Large aircraft and rotorcraft use the tanker alone to keep adjacent stations clear. Four probe-equipped fighters can use the wing hoses. There is no centre basket.

### AI and optional Vortex integration

An AI KC-75 flying without a map order can accept a friendly request within 50 km. It adjusts speed for the assigned receiver on the service leg and aims for a 10.5 km orbit, usually entering the turn after contact. Near the map boundary or after a long approach the turn may start earlier. A turn needs space and cannot guarantee clearance from a boundary or terrain.

Unengaged AI fighters using the existing Vortex or Ifrit receiver at 16–38% fuel may join. The queue accounts for fuel, pilot requests, distance and waiting time. AI receivers aim for 82% and then drop back. A damaged station, low reserve, an unstable approach, a threat or a timeout can interrupt a sortie. Disable **KC-75 / AI receivers** in the plugin configuration to stop automatic fighter requests. Mercator also respects the Vortex Family AI receivers setting when the integration is active.

**No tanker?** Check the response on the requesting pilot's HUD. **WAITING FOR AI SLOT** means the team is at capacity. A radio request waits for up to 180 seconds for a slot and can take an available tanker sooner. An orbit order stays queued until cancelled or dispatched, provided dispatch remains possible. **AI LIMIT** or **NO FREE AI SLOT** at request time means the mission currently allows no AI aircraft for your faction. **NO SPARE AIRFRAME** means the faction needs KC-75 stock above its reserves. It also needs a compatible airbase within 50 km. A teammate can offer service even if the mission has no AI slots. Hosts can set **KC-75 / AI dispatch** to **false** to restrict requests to existing tankers. Only pilot requests can trigger a launch.

The KC-75 handles eligible calls when available. Otherwise the Vortex Family's own Buddy system can handle the request. When flying online, confirm that the KC-75 pilot is offering service before making a coordinated request.

## C-75S Mercator

The TVC strip shows the four nozzles in order from port to starboard. A dot follows each nozzle. Amber dots show reheat and a dash marks an inhibited nozzle. TVC and A/B show the number of available vectors and lit afterburners. The flight controller drives each nozzle automatically.

Use a runway. The S keeps the C-75 cargo bays, engine inlets, thrust reversers and wing stations. Swept pylons carry four slimmer nacelles, each with the FS-12 Revoker nozzle, glow and flame from the installed game. All three move together on each engine. Advance the normal throttle to **100%** with reverse stowed. Reheat builds as the engines spool up. Reduce to **99% or less** for dry operation. Reheat adds up to 50% of the static dry rating per engine and uses extra fuel. Reverse and engine failure cut reheat. The engine damage volumes move and scale with the pods. The S does not have the V's lift jets or dorsal transport rack.

The flight controller automatically steers all four nozzles using the existing pitch, yaw and roll controls. It uses the current centre of mass and the filtered control inputs with or without afterburner. Maximum travel is a 20° cone at 100°/s. Upward exhaust travel is limited to 10° for wing clearance. Authority rises between 35 and 75 m/s and fades between 145 and 270 m/s. Lateral deflection is inhibited below 3 m radar altitude. Reverse centres the nozzles. A failed engine stops vectoring independently.

Keep flight assist on for load-sensitive pitch and roll control. The existing all-moving stabilizers respond faster and assist roll. The flaperon on the rising wing moves down by up to 12° while both spoilers on the descending wing rise by up to 33°. The normal airbrake command retains priority. With the gear down the extra wing control is reduced to 40%. The controller also backs off with heavy loads and at high speed. Allow extra room for recovery when loaded. The pitch limiter is a soft target and can overshoot.

## AC-75 Mercator

Use a runway. Each of the six engines drives two coaxial ten-blade scimitar propellers in opposite directions. Both rows follow that engine's RPM. The new propeller visuals retain the existing thrust and fuel consumption curves. An earlier takeoff test at about 259.5 t, with 38% fuel and no JATO, reached 2 m above the strip after approximately 961 m. Allow more room for other loads or conditions.

The AC-75 has dedicated wing fairings, intake vanes, two rows of ten swept blades per engine, recessed exhausts and three gun ports cut into the port side of the AC-75. All three pivots sit 22.4 cm inside the skin at the same height, approximately 8.5 m apart. Each mount has a recessed bearing, a flexible seal and a removable panel. An empty station restores its original skin. The plugin reads the installed aircraft mesh at runtime and the port cutouts require a graphics device with GPU readback support. The rotary choices spin with the selected gun. The 20, 25 and 30 mm stations use the installed gun meshes. The Tarantula provides the 57 and 76 mm side mounts. The destroyer provides the railgun, and the mobile artillery vehicle provides the barrel and cradle for the 120 and 155 mm guns. An ochre band on the mounting ring identifies the nuclear option.

The AC-75 uses the installed gun barrels and the original MADGMS 35 mm model. A flexible weather boot joins each receiver to a painted surround on the aircraft. The surround follows the adjacent livery. The centre of the boot follows the gun in elevation and traverse. The two artillery options retain the HLT-MArt cradle. The naval railgun now uses a shorter, deeper profile with its muzzle matched to the barrel tip.

Choose **Gun Bay / Fwd → 35 mm Autocannon** for the single-barrel alternative from the author's AFV8 MADGMS. It uses the game's 35 mm ammunition, firing rate and sounds. The standard 30 mm loadout and earlier gun selections keep their original positions. No additional mod is required.

After resupply the AC-75 now counts the loaded rounds separately from spare magazines. A reload already under way keeps its timer. When a side gun is selected, the AI pilot follows the aircraft’s direction of travel. Turret aiming and manual flight controls stay independent. On short final below 14 m, the AI also raises its aim point if descent is too steep. The normal controls, brakes and damage model remain active. Use normal speed for landings.

The Gun Bay takes the place of the cargo loadout. Select each station separately in the hangar.

| Station | Standard | Alternatives |
| --- | --- | --- |
| Forward | 30 mm rotary · 900 rounds | 20 mm rotary · 1,500, 25 mm autocannon · 1,000 or 35 mm autocannon · 360 |
| Middle | 57 mm cannon · 180 rounds | 76 mm guided cannon · 100 |
| Aft | 120 mm howitzer · 40 rounds | 155 mm railgun · 24, 155 mm guided artillery · 30, 155 mm nuclear artillery · 6, or Empty |
| Power | GX-5 module | Empty |

For a different aft gun, open **Gun Bay / Aft** in the loadout menu. The railgun fires directly and recharges in seven seconds. The conventional 155 mm gun takes six seconds to reload. Designate a target for either artillery model. The nuclear choice is marked **155 NUC**. It needs a tactical warhead and mission permission. One warhead supplies six rounds. Select the station yourself and use manual fire. Allow twelve seconds to reload. No preset selects it automatically.

The PORT indicator shows the selected station, ammunition and aiming cue. Judge the sector against the airframe as it banks. The native firing interlock still checks alignment and obstructions. The three guns now rest below the wing. The 25 mm and 30 mm guns use separate start, sustained and stop sounds.

The Heavy preset pairs the 20 mm and 76 mm. JAL, JATO and dorsal radar remain optional. The gunship carries 180 flares. The nose camera uses the game's EO/IR system and a dedicated tracking head in place of the laser. This variant has no lift pack or dorsal aircraft carrier.

Choose a gun with the game's weapon selector. In cockpit view, look left and down toward the target. The turrets follow the pilot's view or a designated target. Keep the target within the port arc and wait for alignment before firing. The forward and middle guns need extra depression to clear the propellers. At zero traverse, the forward gun covers 20–52 degrees below horizontal, the middle gun 16–52 degrees and the aft gun 12–52 degrees. The firing cones narrow toward the sides. Other guns can engage automatically when the game's turret auto control is enabled. Leave unwanted gun positions empty to carry just one weapon.

The 120 mm gun reloads one round at a time in about five seconds. The shell uses the native guided projectile system. A single shot hit a designated stationary AFV8 in the offline test with both other gun stations empty. The AC-75 and KC-75T keep the turbine simulation. Each engine drives its own propeller sound through startup, throttle changes and shutdown. The cabin has a muffled mix and distant flybys use a separate low-frequency loop. The gun ports modify only the rendered AC-75 skin. Blades and mounts use their parent parts for damage and collision. The clearance measurements concern the displayed geometry. They do not validate structural strength or individual blade strikes. The test flights used scripted pilot inputs in a private offline session. In a 12 second test at 64% throttle, the armed AC-75 used 25.0 kg of fuel and the empty C-75 used 31.3 kg. The aircraft differed in weight and final speed. Range, combat endurance and moving target accuracy remain unverified.

## C-75V Mercator

Start the engines, taxi clear of the roof and leave the gear down for takeoff. The following instructions apply to the C-75V only.

### Dorsal transport

Use **Dorsal** in the C-75V loadout strip. Select **4× Q-4D Hammerhead** for four folded drones in two pairs (about 9,896 kg total), **FS-20** for one Vortex (9,080 kg) or **FS-12** for one Revoker (8,680 kg). **None** removes the load and saddles. A new preview starts empty. Check the gross weight in the hangar before flying. The internal cargo bays are still available. Fuel, internal cargo and the dorsal load all count toward the advisory 370,000 kg rating.

The optional AESA radar uses the same space. Fitting the radar removes the dorsal load and locks the picker. Remove the radar to select aircraft again.

The optional FS-20 Vortex Family mod adds the A, AHS, C, CHS, T and NA to this list when registered. Vortex Family 0.7.8.0 passed selection and weight checks for all six in the hangar. The earlier 0.6.0 flight tests used the stock FS-20 and FS-12. The C-75V works without Vortex Family.

Hold **Alt + O** for half a second and let go for each Q-4D. The lift display shows the remaining count. The rack stays loaded until you give the command.

* **On the ground**, stop with gear down on a flat apron. Leave room behind the ramp for the drones. A blocked or unsupported pad cancels the unload. The four parked aircraft arrive unarmed with empty tanks and engines off. A small rooftop may lack enough space.
* **In flight**, retract the gear, fly level at 95 m/s or faster and stay at least 150 m above the ground. Keep the airspace above the rack clear. Each drone lifts off the saddle, then joins the friendly AI with empty weapon stations and 40% fuel drawn from the carrier. Keep at least 400 kg in the Mercator before each release. Wait three seconds after separation and release the keys between commands.

The rack adds the dry mass of the remaining airframes and shifts the centre of gravity. Single fighters stay attached for the sortie. Mounted models have no independent crew, weapons, fuel, collision or damage simulation. The rack does not transfer base inventory or persist through saves. Added drag and interference are not simulated.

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
