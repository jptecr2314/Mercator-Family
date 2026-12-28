# Mercator Family 0.1.5.5 Beta

**By Jp.T** · Nuclear Option

Open **C-75** at a Mercator base to choose between the original transport and six variants. Choose the **B-75** for internal bomb loads. Land vertically with the **C-75V**, move cargo at speed with the **C-75S**, fly a left-hand orbit in the **AC-75** gunship or refuel your team from the **KC-75** and **KC-75T**.

## Sky Sentry defense

On the AC-75, B-75, KC-75 and KC-75T, use **CIWS Dorsal**, **CIWS Side** and **CIWS Ventral** to select the two upper mounts, two lower side mounts and two belly mounts independently. The belly guns retract 20 cm into fixed external housings with gear down or below 25 m. They deploy above 45 m with gear up. Firing stays locked until fully extended. Each pair accepts two Sky Sentry 20 mm rotary guns (1,500 rounds each), two Sky Sentry 35 mm single-barrel autocannons (480 rounds each), or Empty. Mix calibres by pair. New presets and dispatched tankers keep the 20 mm guns by default. Existing saved loadouts keep their original equipment.

Retract the landing gear and enable automatic turret control. If CIWS is your only station, clear your target list for automatic defense. Designate a target for manual control, or switch turrets to **Hold fire** to aim freely. With several stations, select a different station for automatic defense or select a CIWS group to control that calibre. Designate a target and hold fire for assisted aim, or slew the guns yourself. The guns use friendly tracking data and prioritize incoming missiles, nearby missiles and then enemy aircraft. When you designate a missile, each gun aims from its own muzzle. Once aligned, it fires a tighter group. The 20 mm uses the native CIWS proximity setting. The mounts share incoming threats across available guns and overlap near the horizon. A mount holds fire if the target leaves its sector or the refueling equipment or assigned receiver is in the way. Keep using countermeasures. No Courier installation is needed.

## Install or update

- **Requirements** — Nuclear Option Cold Front, BepInEx 5.4.23.6 x64 and Blueprinter 2.2.1 or 2.2.2. For Nuclear Option 0.35.4 use Blueprinter 2.2.2. Install the dependencies separately.
- **NOMM** — Close the game. Find **Mercator Family**, choose Install or Update and enable it. Keep only one installation.
- **Manual** — Extract the BepInEx folder from Mercator-Family.zip into your game folder. Replace the previous plugin. The file should be at BepInEx/plugins/MercatorVTOL/MercatorVTOL.dll.
- **Saves** — Keep the mod enabled for missions that use its aircraft. Disable it and restart before joining an unmodded server.
- **Optional aircraft** — The six variants work without other aircraft packs. See the [Aryx receiver guide](#optional-companion-for-aircraft-by-aryx) for additional options.

### B-75 Mercator

Choose **C-75 → B-75**. Each opening has its own loadout selector. Set **Fwd Left Bay**, **Fwd Right Bay**, **Aft Left Bay** and **Aft Right Bay** independently, or leave any of them empty. The rear racks have more headroom. Use the game's normal weapon selector and release control. The game groups identical bombs into one firing station.

| Full rack | Each forward opening | Each aft opening | Total |
| --- | ---: | ---: | ---: |
| PAB-80LR | 288 | 396 | 1,368 |
| ALM-C450 | 18 | 24 | 84 |
| AGM-68 | 60 | 72 | 264 |
| AShM-300 | 16 | 20 | 72 |
| PAB-125 | 360 | 468 | 1,656 |
| PAB-250 | 144 | 180 | 648 |
| PAB-250LR | 108 | 144 | 504 |
| GPO-500 | 48 | 72 | 240 |
| GPO-2P Auger | 16 | 24 | 80 |
| Demolition Bomb | 4 | 4 | 16 |

#### Optional weapon packs

Enable either pack or both in NOMM before starting the game. The four B-75 menus pick up compatible stores at startup. Keep the matching packs enabled when reopening a mission that uses them. For multiplayer, use identical packs and versions on every machine. These combinations have only been checked offline.

Thanks to Aryx for [Aryx Weaponry Pack](https://github.com/Aryx3D/AryxWeaponryPack) 1.1.4 and TheStrykerMGS for [Stryker Munitions Pack](https://github.com/TheStrykerMGS/RykerIndustries-munition-pack) 0.1.4. Both are separate downloads. The B-75 uses their original weapon definitions in game. The optional stores appear in the bay selectors and leave the 13 standard presets unchanged.

The game filters the list by mission settings, rank, escalation and the warheads available at your base. Aryx marks the HSM-N Sunfall as event content. It requires a mission with event content enabled as well as nuclear authorization. The counts below are per door. Check the total weight after selecting stores and fuel.

| Pack | Store | Each forward bay | Each aft bay |
| --- | --- | ---: | ---: |
| Aryx | CBO-400 | 75 | 90 |
| Aryx | PGM-400LR | 60 | 84 |
| Aryx | PAB-3000LR | 8 | 12 |
| Aryx | AGM-27 Pyre | 324 | 432 |
| Aryx | AGM-76 Atlatl | 224 | 288 |
| Aryx | AGM-111 Nemesis | 8 | 12 |
| Aryx | HSM-750 Starfall | 2 | 3 |
| Aryx | HSM-N Sunfall (20 kt) | 2 | 3 |
| Aryx | Tusko-N 1.5kt | 32 | 40 |
| Aryx | GSB-N Repentance (3 Mt) | 4 | 4 |
| Stryker | SGB-400 | 72 | 84 |
| Stryker | ALCM-75 | 126 | 162 |

**Mixed strike** puts PAB-80LR glide bombs and ALM-C450 cruise missiles forward, with AGM-68 and AShM-300 missiles aft. The 13 presets also include full loads of each type.

**Maximum count** carries 207 t of PAB-125s. Check gross weight and fuel. Full racks can exceed the aircraft's rated weight and affect performance. **Patrol** starts with 144 PAB-250s across four single-tier racks. **Mixed** combines 32 GPO-500s forward and 72 PAB-250s aft. The bomber retains four turbofans, both optional rocket mounts, the dorsal radar option and a boom receiver.

**New in this version** — Both tankers carry pilot director lights on the belly and a separate signal ring on each wing pod.

Fly the C-75S through MIL into progressive afterburner. Look for the two short marks on the THROTTLE arc. Refueling cues sit above the fuel gauge and follow your speed units. All seven Mercators share faction stock by default.

[First flight](#first-flight) · [Tankers](#kc-75-and-kc-75t-mercator) · [Fast transport](#c-75s-mercator) · [Gunship](#ac-75-mercator) · [VTOL](#c-75v-mercator)

## Hangar and controls

### Faction stock

By default all seven Mercators draw from the same faction stock. If the mission gives your side three C-75s and one KC-75, you have four aircraft to allocate across the family. Reserving one AC-75 leaves three. The family button shows that total once. The tanker-only filter does not change it.

Set **Inventory → Shared airframe stock** to **false** in `BepInEx/config/jp.nuclearoption.mercatorvtol.cfg` and restart for separate counters. Use the same setting on the host and all clients. Switching modes keeps the existing per-model counts. The FS-20 mod is optional and its stock stays separate.

### Check your download

Compare the SHA-256 of your ZIP with the matching line in SHA256SUMS.txt. If security software blocks the download, leave it blocked and report the version and detection name.

### Paint schemes

The six variants accept the stock **C-75 Mercator** livery tag on their shared airframe surfaces. New nacelles, propellers and other custom parts use separate materials. If a paint is missing, compare with the stock C-75 in the same faction and check the livery installation. For a report, include its name, faction and a comparison screenshot.

### Finding the controls

**TNK** assigns an orbit. Look on the left below HUD first, then on the right. The button takes the first spare position. The hint appears for eight seconds on first opening the expanded map and reappears on hover. If another mod occupies every page, Mercator leaves those controls intact.

**Refueling on the HUD** — Look above the fuel scale. L IN and R IN identify the inner wing stations. LEFT, RIGHT, UP and DOWN tell you which way to fly. Corrections and GAP are in metres. Tanker speed and closure follow the game's speed units (km/h or kt). Positive closure means you are moving in. MATCH SPEED takes priority over fine alignment. AUTO means the approach controller is flying. Once connected, watch the transfer rate (FLOW on remote clients), kilograms received and space left in attached, intact tanks. The tanker sees delivery totals. The indication follows the native HUD font, colour and visibility. The tactical display remains available for fine alignment.

The four wing hoses ease into flow, supply up to 12 kg/s each and slow down near full. The centre boom supplies up to 24 kg/s. Fuel burned by the engines during contact accounts for a smaller net gain. Existing FS-20 and KR-67 probes remain under their own mods' control.

**REFUEL** calls for fuel. In Controls, bind **Radial Menu** to a keyboard or HOTAS button. Open the wheel, point to **REFUEL** for 0.4 seconds, return the stick to centre, then select **Request Refueling**. A quick release on REFUEL lets you reopen the menu within five seconds. Use **Cancel Request** to leave the queue. Choose **Auto Contact** for an assisted final approach to a KC-75 or KC-75T.

### First flight

| To do this | Start here |
| --- | --- |
| Launch a Hammerhead | In the C-75V loadout, remove the dorsal radar and select **Dorsal → 4× Q-4D**. Fly level, gear up, at 150 m AGL and 95 m/s or more. Hold **Alt + O** for 0.5 s, release and wait for separation. The rack has a separate control outside the weapon wheel. FS-12 and FS-20 are transport only. |
| Plan a tanker orbit | Expand the tactical map. Look for the **TNK** hint next to a side button, choose the model and click **Pick centre**. Select the point and press **Request tanker**. |
| Request fuel | Use a friendly KC-75 or a mission with spare KC-75s and AI slots. Retract movable gear and fly above 120 m AGL and 75 m/s (65 m/s for the Chicane, Ibis and RAH-72). Open **Radial Menu**, hold **REFUEL** for 0.4 s, then select **Request Refueling**. Follow the assigned **LEFT/RIGHT INNER/OUTER** cue with a probe or **JOIN BOOM** with a fuel door. |
| Fly the tanker | Start at 55% for a runway departure. Fly above 500 m AGL. Match the assigned speed below. In **REFUEL**, choose **Available for Refueling**, **Deploy Station**, then **Clear for Contact** when ready. Use **End Service** before receiving fuel yourself. |
| Find the gunship controls | Select an AC-75 gun and put the target below the left wing. Follow **PORT** on the display. Both guns can point straight left. Adjust your orbit if the display shows **Wing limit**. |

### If clicking C-75 gives you only the stock aircraft

1. Use **Mercator-Family.zip** from the release assets. The source archive is for developers. Check for one copy of `BepInEx/plugins/MercatorVTOL/MercatorVTOL.dll`.
2. Check a fresh `BepInEx/LogOutput.log` after starting the game. Look for Blueprinter, **Loading [Mercator Family 0.1.5.5]** and **Registered C-75V Mercator**. If the log did not update, check the BepInEx installation first. If only one variant is missing, check the first registration error and which C-75 mounts are present.
3. If a variant is missing, check for older copies of the plugin and other mods that change the cargo bays or weapon mounts.
4. For a shorter selector, set **Inventory → Tanker only** to **true** in `BepInEx/config/jp.nuclearoption.mercatorvtol.cfg` and restart. This shows the original C-75 and both tankers locally. Leave it off to see all seven. All aircraft stay registered for saved missions and multiplayer.

The weight indicator is advisory. You can still launch above the rated mass. Excess weight affects acceleration, climb and hover margin. Check runway length and available lift before departure.

**AI operations.** Assign the C-75V to a full-size runway. Its AI uses the standard Mercator landing profile and may go around when traffic is ahead. The pilot controls vertical flight, including precision landing. Leave the simulation at normal speed for approaches.

## Flying together

Use the same game, plugin versions and inventory settings on the host and every client. Leave **Multiplayer → Matching sessions** enabled. Restart after changing mods. Multiplayer is experimental and unverified for this release.

## Choosing a Mercator

Prices cover the airframe only. The original C-75 keeps its in-game price and description.

| Model | Price | Mission |
| --- | ---: | --- |
| C-75 | $280m | Move heavy armour and supplies between airfields in the standard twin-boom transport. |
| KC-75 | $307m | Four jet engines for fast rendezvous. Carry 42 tonnes of extra fuel and use the centre boom or four wing hoses. |
| KC-75T | $307m | Six engines from the AC-75, each driving two counter-rotating ten-blade scimitar propellers. Same extra fuel, boom, hoses and controls as the jet. |
| C-75S | $328m | Deliver urgent cargo between runways. Four independently vectored engines add agility and afterburners provide bursts of speed at high fuel cost. |
| B-75 | $342m | Configure four internal bomb racks independently. |
| AC-75 | $352m | Circle a target to the left and support ground forces with two side-firing stations, with an optional 120 mm howitzer forward and a choice of 120 mm or 155 mm guns aft. |
| C-75V | $374m | Reach landing zones without a runway using twelve lift jets and Auto Hover. Fit the dorsal rack to ferry aircraft. |

## KC-75 and KC-75T Mercator

### Flying the lights

On a boom approach, line up with the yellow stripe. The letters light up as the boom deploys, with a warmer white backlight after sunset. They stay lit between steering cues and switch off when the boom stows. The left row commands **D**own or **U**p. The right row commands **F**orward or **A**ft. Red means a larger correction, amber a smaller one. Each centre bar is white when aligned and turns green during fuel transfer. Watch both rows even after contact. Before final alignment the lights guide you below the boom for canopy clearance. They also work during Auto Contact.

For a probe, watch your assigned wing pod. Its ring lights amber when the hose is out and green during transfer. Unused stations stay dark. The host sends each station's signals to the other players.

### Tanker operations

Both tankers draw from the Mercator pool unless shared stock is disabled. The Ibis, Chicane, Cricket, Brawler, Tarantula, Compass, Vagrant, OA-27 and RAH-72 prefer the KC-75T. Other receivers prefer the KC-75 jet. The Brawler still uses the centre boom at 160 m/s.

The radio service checks available tankers within 50 km first. It prefers the requested model, then weighs distance and queue length within that model. If only the other model is available, it can answer immediately. If neither is available, the first caller determines which model HQ tries to launch. HQ checks team reserves, AI slots and compatible bases. If the preferred model cannot launch, HQ can try the other. An outbound tanker can serve additional callers. After a long taxi the radio request allows at least 90 seconds from the first observed takeoff roll or climb to reach 350 m above ground. This allowance applies once per call. The TNK orbit has no such countdown. Keep the same mod build on all peers. Both tankers can also receive fuel through a dorsal door when their own equipment is stowed and service has ended.

Start with the **55% fuel** preset and clear the external mounts for a runway departure in the jet. Allow extra runway at higher weights. Full fuel is available for air starts.

Choose KC-75 for runway operations. Two auxiliary tank assemblies replace the cargo and bomb bays. Each pair of cylinders rests on fixed crossmembers above the belly doors. The fuel slider fills the whole aircraft, including 42,000 kg of additional storage at 100%. The tanker draws from healthy auxiliary cells at up to 24 kg/s through the boom or 12 kg/s per wing hose and keeps 52,500 kg in reserve.

### Send an AI tanker to a map orbit

1. Join a faction, expand the tactical map and press **TNK** on the side of the map. Choose **KC-75 Jet** or **KC-75T Prop**. Each faction can maintain one planned orbit of each type.
2. Choose **Pick centre**, then click the map. Right-click cancels placement. The amber ring shows your proposed orbit. Keep the entire ring at least 1.8 km inside the map.
3. Set altitude above sea level (1,500–8,500 m), radius (6–24 km), speed (120–215 m/s for jets, 120–180 m/s for propfans) and left (counterclockwise) or right (clockwise) turns. Try 3,000 m, 10 km and 160 m/s to start. Allow more room for faster aircraft and terrain.
4. Press **Request tanker**. Your team needs AI dispatch enabled, aircraft above reserve and a compatible friendly airbase. When all enabled AI slots are occupied, the order waits for a deployment slot. You can edit the queued orbit or press **Cancel** and confirm. A queued order consumes no aircraft. The pilot taxis out and takes off. Check the status, measured altitude, speed and fuel while it climbs. The cyan ring marks the assigned orbit.
5. Use **Move centre** or change the settings and press **Apply changes** to retask the same aircraft. **Return** requires confirmation. Press **TNK** again to close the page. Closing the map leaves the order active.

The tanker stays on station without a mission countdown. For fuel, use the separate **REFUEL** radio call and fly to the tanker. A jet request keeps the speed selected on TNK. Helicopters and other slow receivers still use their lower service speeds. Terrain and flight safety can override your settings. A tight turn may take more space than the planned radius.

An incoming missile interrupts contact and gives control back to the game's defensive AI. After the alert clears, the tanker regroups for 18 seconds, favouring a friendly airborne jammer if one is active, then tries to recapture the orbit. Countermeasures depend on the alert, available equipment and native AI. A damaged engine, major structural damage, depleted transfer cells or the 52.5 t reserve can end the mission. Approach, go-arounds and landing use the game's pilot.

For practice, open **F1 → Mercator Family → KC-75 → Refuel request timeout (seconds)** with a BepInEx Configuration Manager installed. Set 600 for ten minutes per waiting, queue or approach phase. The host controls this setting for everyone. Zero restores the original timers. Auto Contact follows the approach limit. Safety checks and reserve limits still apply.

### Pick the right station

* **Station selection** — Fly to the station named on your HUD. Compatible players can request separate wing baskets at the same time. The single boom serves one receiver at a time. Wide aircraft need the entire area clear. A free approach selects one compatible station and holds it while you close in. If flying the tanker, **Deploy Station** arms service and waits for an assignment. **Stow Stations** reels in the equipment.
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

The stock FS-20B only needs the required dependencies. The optional [FS-20 Vortex Family](https://github.com/jptecr2314/FS-20-Vortex-Family/releases) supplies its own probes and Buddy controls. Remove the old standalone FS20Buddy.dll when using that family.

For additional Ifrit variants, use a matching KR-67 Ifrit Family build with receiver support. Its own probe controls take precedence.

1. Place an allied KC-75 in the mission or have a teammate fly one. Give the tanker fuel in the auxiliary cells and allow room for a wide turn. A serviceable AI tanker orbits while waiting for calls. At reserve or under missile threat, the game's pilot takes over. The nearest available tanker within 50 km gets priority, with a penalty for a busy queue.
2. Fly the receiver above 120 m AGL with retractable gear up, above 75 m/s (65 m/s for the Chicane, Ibis and RAH-72) and below 98.5% fuel. Hold **REFUEL** in the radial menu for 0.4 seconds. Centre the stick, then release over **Request Refueling**. You can also release on REFUEL and reopen the menu within five seconds.
3. **AWAITING AI LAUNCH** means HQ is looking for a deployment opportunity. During **TAXI / CLIMB**, allow the aircraft to reach 350 m above ground. You can cancel the request at either stage.
4. Follow the bearing, distance, altitude and speed. On clearance, **JOIN BOOM** directs you to the centre and the four wing calls identify the side and basket, for example **JOIN RIGHT INNER**. You can use **Open Fuel Door** or **Extend Probe** for a manual opening. **Close Fuel Door**, **Retract Probe**, **Cancel Request** or **Disconnect** ends the request.
5. Within 400 m, clearance and a deployment command let the probe or door start opening. The tactical screen can show **AAR RX** or **AAR TX** when target and landing video are inactive. Move the diamond toward the centre. Watch the gap and closure rate. Confirm a green ring and a rising kilogram count. When the AI tanker banks, follow the bank cue and match its turn. You retain control during manual refuelling.

### Auto Contact

Select **REFUEL → Auto Contact** in the receiving aircraft. This sends one normal request if you do not have one already. While **AUTO ARMED** is displayed, fly the rendezvous yourself. Join behind the assigned KC-75 or KC-75T, with gear up and hover off. Aim for 100–200 m astern at the same speed and heading. Centre the controls.

After clearance, the assist can engage within 300 m, with less than 65 m lateral and 45 m vertical offset and at most 12 m/s of relative velocity. It matches the tanker and waits for deployment. A dorsal receiver stays low until its fuel door is under the boom, then rises for contact. A probe receiver lines up with the basket. **AUTO / CONNECTED** shows fuel delivered. The tanker still controls clearance and fuel flow.

In single-player, you can pause while connected to the boom. Fuel transfer stops during the pause and resumes if the receiver remains inside the contact envelope.

Use **REFUEL → Take Control** to resume manual flight with the request intact. A firm stick or rudder input or the brake also overrides active guidance. Use **Cancel Request** or **Disconnect** to end the operation. On handover, power starts at the last assisted setting. Release a held throttle key before commanding power again. Be ready to fly when the tanker breaks away, contact is lost, or transfer ends.

### Semi-Auto Contact

Choose **REFUEL → Semi-Auto Contact** for the same rendezvous and automatic alignment with pilot control of the last few metres. **Auto Contact** still closes the gap on its own. **Request Refueling** leaves you in full manual control.

1. Join with the same speed and heading as the tanker. Wait for **SEMI / FINAL** and **THR + / -**. The assist holds short of the basket or below and behind the boom.
2. Use your normal throttle controls. Hold increase to close, decrease to back away. With an axis, move the lever either side of its position at the start of final approach. Release the key or return to that position to hold the new spacing. The assist limits the adjustment and waits for alignment before moving in.
3. Keep closing until **HOLD** appears. Allow the probe to seat or the door to rise under the boom. Once connected, formation hold takes over. A brief **HOLD** during network resynchronization means the connection is retained while the pump pauses. Wait for flow and the kilogram count to resume. Use **Take Control** to fly manually or **Disconnect** to end refuelling.

### Fly the KC-75

Watch the KC-75 cue for the current radial menu binding and the next step. The offer command requires gear up, at least 350 m above terrain, speed above 60 m/s, usable auxiliary fuel above reserve and clear reels. A higher, steady orbit gives the receiver time to join. If you select End Service, use the same menu to reopen the station.

For coordinated service, fly level above 500 m AGL. Aim for **78 m/s** with the Ibis, Chicane or RAH-72, **95 m/s** with the Cricket, Tarantula or OA-27 and **160 m/s** otherwise. These are in-game groundspeed targets. Check weight, terrain and available lift before slowing down. Break away if either aircraft cannot maintain level flight. Hold **REFUEL**, select **Available for Refueling**, then **Deploy Station**. When the assigned pilot is in position, use **Clear for Contact**. Clear each pilot in turn. **Breakaway** releases the selected receiver. **Stow Stations** interrupts all contacts. **End Service** closes the station.

The queue clears one receiver at a time. Automatic proximity mode allows independent contacts. Large aircraft and rotorcraft use the tanker alone to keep adjacent stations clear. Four probe-equipped fighters can use the wing hoses. There is no centre basket.

### AI and optional Vortex integration

An AI KC-75 flying without a map order can accept a friendly request within 50 km. It adjusts speed for the assigned receiver on the service leg and aims for a 10.5 km orbit, usually entering the turn after contact. Near the map boundary or after a long approach the turn may start earlier. A turn needs space and cannot guarantee clearance from a boundary or terrain.

Unengaged AI fighters using the existing Vortex or Ifrit receiver at 16–38% fuel may join. The queue accounts for fuel, pilot requests, distance and waiting time. AI receivers aim for 82% and then drop back. A damaged station, low reserve, an unstable approach, a threat or a timeout can interrupt a sortie. Disable **KC-75 / AI receivers** in the plugin configuration to stop automatic fighter requests. Mercator also respects the Vortex Family AI receivers setting when the integration is active.

**No tanker?** Check the response on the requesting pilot's HUD. **WAITING FOR AI SLOT** means the team is at capacity. A radio request waits for up to 180 seconds for a slot and can take an available tanker sooner. An orbit order stays queued until cancelled or dispatched, provided dispatch remains possible. **AI LIMIT** or **NO FREE AI SLOT** at request time means the mission currently allows no AI aircraft for your faction. **NO SPARE AIRFRAME** means the faction needs spare Mercator stock above its AI reserves (the requested tanker model when sharing is disabled). It also needs a compatible airbase within 50 km. A teammate can offer service even if the mission has no AI slots. Hosts can set **KC-75 / AI dispatch** to **false** to restrict requests to existing tankers. Only pilot requests can trigger a launch.

The KC-75 handles eligible calls when available. Otherwise the Vortex Family's own Buddy system can handle the request. When flying online, confirm that the KC-75 pilot is offering service before making a coordinated request.

## C-75S Mercator

Look for the two short KR-67 ticks at the top of the THROTTLE arc. They mark the MIL / afterburner boundary. The C-75S follows the FS-12 throttle schedule. Full dry power starts at 88% lever travel. Between 88% and 90%, hold MIL. The upper segment commands proportional reheat. At 95% lever travel the HUD reads AFTERBURNER 50%. Inhibited reheat keeps the pointer below the divider. The flight controller still steers each nozzle independently.

Use a runway. The S keeps the C-75 cargo bays, engine inlets, thrust reversers and wing stations. Swept pylons carry four slimmer nacelles, each with the FS-12 Revoker nozzle, glow and flame from the installed game. All three move together on each engine. With reverse stowed, advance the normal throttle above **90%** for reheat. Reheat builds as the engines spool up and reaches its full setting at **100%**. Reduce to **90% or less** for dry operation. Reheat adds up to 50% of the static dry rating per engine and uses extra fuel. Reverse and engine failure cut reheat. The engine damage volumes move and scale with the pods. The S does not have the V's lift jets or dorsal transport rack.

The flight controller automatically steers all four nozzles using the existing pitch, yaw and roll controls. It uses the current centre of mass and the filtered control inputs with or without afterburner. Maximum travel is a 20° cone at 100°/s. Upward exhaust travel is limited to 10° for wing clearance. Authority rises between 35 and 75 m/s and fades between 145 and 270 m/s. Lateral deflection is inhibited below 3 m radar altitude. Reverse centres the nozzles. A failed engine stops vectoring independently.

Keep flight assist on for load-sensitive pitch and roll control. The existing all-moving stabilizers respond faster and assist roll. The flaperon on the rising wing moves down by up to 12° while both spoilers on the descending wing rise by up to 33°. The normal airbrake command retains priority. With the gear down the extra wing control is reduced to 40%. The controller also backs off with heavy loads and at high speed. Allow extra room for recovery when loaded. The pitch limiter is a soft target and can overshoot.

## AC-75 Mercator

Use a runway. Each of the six engines drives two counter-rotating rows of ten propeller blades. Leave extra room for takeoff with heavy loads.

The AC-75 has dedicated wing fairings, intake vanes, two rows of ten swept blades per engine, recessed exhausts and two gun ports on the left. The pivots sit 22.4 cm inside the skin at the same height, 18.85 m apart. Each mount has a recessed bearing, a flexible seal and a removable panel. An empty station restores its original skin. The plugin reads the installed aircraft mesh at runtime and the port cutouts require a graphics device with GPU readback support. The rotary choices spin with the selected gun. The 20, 25 and 30 mm stations use the installed gun meshes. The aft station uses the Tarantula side mount as a base. The destroyer provides the railgun, and the mobile artillery vehicle provides the barrel and cradle for the 120 and 155 mm guns. An ochre band on the mounting ring identifies the nuclear option.

The AC-75 uses the installed gun barrels and the original MADGMS 35 mm model. A flexible weather boot joins each receiver to a painted surround on the aircraft. The surround follows the adjacent livery. The centre of the boot follows the gun in elevation and traverse. The two artillery options retain the HLT-MArt cradle. The naval railgun now uses a shorter, deeper profile with its muzzle matched to the barrel tip.

Choose **Gun Bay / Fwd → 35 mm Autocannon** for the single-barrel alternative from the author's AFV8 MADGMS. It uses the game's 35 mm ammunition, firing rate and sounds. No additional mod is required.

After resupply the AC-75 now counts the loaded rounds separately from spare magazines. A reload already under way keeps its timer. When a side gun is selected, the AI pilot follows the aircraft’s direction of travel. Turret aiming and manual flight controls stay independent. On short final below 14 m, the AI also raises its aim point if descent is too steep. The normal controls, brakes and damage model remain active. Use normal speed for landings.

The Gun Bay replaces the cargo loadout. Select each station separately in the hangar. The former middle port station has been retired. The GX-5 has also been removed from this gunship. Older missions keep both remaining side guns, rocket mounts and dorsal radar.

| Station | Standard | Alternatives |
| --- | --- | --- |
| Forward | 30 mm rotary · 2,700 rounds | 20 mm rotary · 4,500, 25 mm autocannon · 3,000, 35 mm autocannon · 1,080 or 120 mm howitzer · 120 |
| Aft | 120 mm howitzer · 120 rounds | 155 mm railgun · 72, 155 mm guided artillery · 90, 155 mm nuclear artillery · 18, or Empty |

For a different aft gun, open **Gun Bay / Aft** in the loadout menu. The railgun fires directly and recharges in seven seconds. The conventional 155 mm gun takes six seconds to reload. Designate a target for either artillery model. The nuclear choice is marked **155 NUC**. It requires mission permission. A full load of 18 rounds costs three tactical warheads. Each warhead supplies up to six rounds. Only complete groups of six unused rounds return to stock. Select the station yourself and use manual fire. Allow twelve seconds to reload. No preset selects it automatically.

The PORT indicator shows the selected station, ammunition and aiming cue. Judge the sector against the airframe as it banks. The native firing interlock still checks alignment and obstructions. Both guns rest level with the airframe. The 30 mm uses the game’s rotary gun pod sound and fires at 3,000 rounds per minute. With 2,700 rounds you have 54 seconds of continuous fire. Use short bursts to conserve ammunition.

Choose **Twin 120** for a 120 mm howitzer in each position. Each station has its own 120 rounds and its own reload cycle. Select **Gun Bay / Fwd** to pair the front howitzer with a different rear gun. The Heavy preset pairs the 35 mm autocannon with the 120 mm howitzer. JAL, JATO and dorsal radar remain optional. The gunship carries 180 flares. The nose camera uses the game's EO/IR system and a dedicated tracking head in place of the laser. This variant has no lift pack or dorsal aircraft carrier.

Choose a gun with the weapon selector. Bank left around the target and keep it abeam. Aim with your view or designate a target. At level aim the forward gun covers 50° toward the nose and 24° toward the tail from the left beam. The aft gun covers 13° toward the nose and 50° toward the tail. Abeam, both can depress 52° relative to the fuselage. The forward mount can aim 8° above the beam and the aft mount 3.5° under the outer wing. Ease the left bank if the HUD shows **EASE BANK**. If the wing blocks the shot, keep the target closer to the left beam. The HUD checks the native aiming solution for lead and drop. **TRACK** shows the remaining pointing error. **ALIGNED** means the gun is pointing at the solution and its station is ready. It does not guarantee a hit. For the 30 mm, **LONG / CLOSE IN** warns beyond 2 km slant range because rounds can expire before impact. Other guns can engage automatically when the game's turret auto control is enabled. Leave unwanted gun positions empty to carry just one weapon.

**Target Orbit**

Designate a hostile surface target to your left. Approach a left turn at 1–9 km horizontal range, at least 550 m above the target and 200 m above terrain, with the gear up and airspeed above 306 km/h. Open the radial menu and choose **Target Orbit**. The assist captures the current altitude and radius, then schedules speed for the turn. The HUD shows the requested radius and speed. The pilot still chooses the weapon and fires.

Select **Target Orbit** again, clear the designation, use the brake or give a firm stick input to take over. The assist releases when the target is destroyed. Fly clear of terrain and threats yourself. It does not perform automatic terrain avoidance.

**Optional lower stations**

Pick **Full battery** or fit **Lower / Fwd** (30 mm, 9,000 rounds) and **Lower / Aft** (57 mm, 720 rounds) separately. Both turrets are included in Mercator Family. Neither Courier nor Bastion is required. Keep the same mod set on all peers.

The lower guns deploy above 55 m AGL with the gear fully up. Wait for the doors and lifts. Lowering the gear or descending below 30 m stows the guns. Each mount uses its own ammunition, turret and roof section. Severe damage to the supporting section locks the affected gun. The V-FWD and V-AFT HUD labels distinguish the lower guns from the port pair.

The 120 mm gun reloads one round at a time in about five seconds. Keep the target designated while the guided shell is in flight. The AC-75 and KC-75T use engine-driven propeller audio, with separate cockpit and flyby sounds.

## C-75V Mercator

Start the engines, taxi to a clear area and leave the gear down for takeoff. The following instructions apply to the C-75V only.

### Dorsal transport

Use **Dorsal** in the C-75V loadout strip. Select **4× Q-4D Hammerhead** for four folded drones in two pairs (about 9,896 kg total), **FS-20** for one Vortex (9,080 kg) or **FS-12** for one Revoker (8,680 kg). **None** removes the load and saddles. A new preview starts empty. Check the gross weight in the hangar before flying. The internal cargo bays are still available. Fuel, internal cargo and the dorsal load all count toward the advisory 370,000 kg rating.

The optional AESA radar uses the same space. Fitting the radar removes the dorsal load and locks the picker. Remove the radar to select aircraft again.

The optional FS-20 Vortex Family adds the A, AHS, C, CHS, T and NA to the list when available. The C-75V can fly without this pack.

Hold **Alt + O** for half a second and let go for each Q-4D. The lift display shows the remaining count. The rack stays loaded until you give the command.

* **On the ground**, stop with gear down on a flat apron. Leave room behind the ramp for the drones. A blocked or unsupported pad cancels the unload. The four parked aircraft arrive unarmed with empty tanks and engines off. A small rooftop may lack enough space.
* **In flight**, retract the gear, fly level at 95 m/s or faster and stay at least 150 m above the ground. Keep the airspace above the rack clear. Each drone lifts off the saddle, then joins the friendly AI with empty weapon stations and 40% fuel drawn from the carrier. Keep at least 400 kg in the Mercator before each release. Wait three seconds after separation and release the keys between commands.

The rack adds the dry mass of the remaining airframes and shifts the centre of gravity. Single fighters stay attached for the sortie. Mounted models have no independent crew, weapons, fuel, collision or damage simulation. The rack does not transfer base inventory or persist through saves. Added drag and interference are not simulated.

Six lift jets sit in each wing root. Both sides use the same lift lever. The flight controller steers the nozzles automatically.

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
* To return, slow below **145 m/s** and leave room to brake. Hold **F** to deploy and set 60%. Monitor altitude and terrain while slowing down.
* Lower the gear. Try 50–55% for a gentle descent. Ease back to idle on touchdown. Hold **F** at idle on the ground to return to taxi mode.

## Precision flight control

Start the lift jets well clear of buildings. Hold **F** for AUTO VTOL, extend the gear and stabilize at **60% throttle**. Before arming, slow to less than 4 m/s horizontally and less than 2 m/s vertically. Allow the lift jets to spool fully. The FCS uses the same twelve jets and the measured mass and center of mass. It has no separate source of thrust.

* Center the stick and wait for **FCS AUTO HOVER**. Position hold engages automatically when stable. Use small pitch and roll inputs to move at up to 2.4 m/s per axis. Yaw changes heading. Release the stick and return the throttle to 60% to hold. A small throttle change (try 52% or 68%) trims altitude.
* Release any previously held brake, then hold **B** for at least 0.6 seconds or the game's long-press delay, whichever is longer. Wait for the landing indication. Outside the Feldspar approach it checks for level, fixed ground below all five gear stations and descends vertically. Start 7–105 m above the surface, keep the controls centered at 60% throttle and hold the brakes. The panel shows the horizontal offset and height above the landing point.
* Hold **F** during approach to abort into position hold. A tap also aborts an active approach. A deliberate stick input or throttle change also interrupts descent. Outside 46–77% throttle you resume normal AUTO VTOL control. Allow room for the aircraft to arrest the descent. Alt + Up/Down selects manual lift.
* After **FCS LANDED**, keep the brakes on, set idle and hold **F** to leave VTOL.

### Feldspar, Ignus Archipelago

Look for the stepped skyscraper with trees on open terraces and a circular platform projecting from its northwest face. Approach from the open side, pointing toward the tower. Try a hover 55 m out, 20–30 m above the deck, heading 140°. The platform is about 312 m above sea level. In FCS AUTO HOVER, hold **B** and check for **FCS FELDSPAR**. The approach activates within 100 m horizontally, within 22 m of the approach centerline and within 22° of the requested heading. It verifies the local tower collider, uses a fixed deck height across the edge and aims the nose gear toward the short walkway. Wings and tail will extend far beyond the platform.

Approach the building only after establishing a stable hover. At other sites, check clearance for the wings, nose, tail and approach path. The controller checks wheel support and cannot steer around buildings or traffic. The six jets on each side share damage with their wing root.

## Credits

Mercator Family is an unofficial Nuclear Option mod by **Jp.T**. The game supplies the original aircraft, materials, weapons and effects at runtime. The receiver code builds on FS-20 Buddy Store. The optional aircraft listed above are by Aryx and are distributed separately.

AI assisted with code, geometry, textures, documentation and testing. Mercator-Family-source.zip includes the MIT license, attribution and build instructions.
