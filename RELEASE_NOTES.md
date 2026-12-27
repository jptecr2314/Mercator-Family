# Mercator Family 0.1.5.2 Beta

**By Jp.T** · Nuclear Option 0.35.4

## KC-75 and KC-75T

- Players with compatible probes can receive fuel at separate wing stations. Follow the side and basket shown on your HUD. Receivers with dorsal doors take turns at the centre boom.
- Jet refuelling keeps the speed selected in TNK. Slow receivers still request their own lower speeds.
- The host can change **Refuel request timeout (seconds)** under **KC-75** in the BepInEx configuration manager. Try 600 for practice or 0 for the original timers.
- Use the same build on the host and all clients.

## AC-75 gunship

Use **Gun Bay / Fwd** to fit a 120 mm guided howitzer in place of the autocannon. **Twin 120** equips both stations with howitzers. Each carries 120 rounds. The default gunship still carries the 30 mm rotary and the aft 120 mm.

- All six AC-75 presets and the loadout menu omit the GX-5. The original C-75 keeps its power module.
- Both port mounts sit farther from the wing. The forward gun now swings up to 50° toward the nose and the rear gun up to 50° toward the tail. PORT shows which way the target has left the firing arc.
- The AC-75 rolls into a turn more quickly and responds sooner when you reverse the bank. The six propfans are unchanged.
- The two mounts still fire to the left. Watch the PORT indicator and bank into a left orbit to keep the target clear of the wing.
- The aft gun sits lower and farther aft. Both side guns have updated tracking rates. The HUD follows the native aim solution and shows alignment and wing limits.
- Select **Target Orbit** on the radial menu with a designated surface target to your left. The pilot retains weapon selection and firing.
- Fit the retractable 30 mm and 57 mm lower guns separately or choose **Full battery**. Each has its own ammunition and damage interlock. Both work with Courier and Bastion disabled.

## Getting started

Install **BepInEx 5.4.23.6 x64** and **Blueprinter 2.2.2** for Nuclear Option 0.35.4. Close the game and install or update Mercator Family in NOMM. For manual installation, merge the BepInEx folder from **Mercator-Family.zip** into your game folder. Keep one copy of the plugin.

Choose **C-75** in the hangar. Use **TNK** on the expanded map to assign a tanker orbit, or **REFUEL** on the radial menu to request fuel. **Auto Contact** assists with the final approach.

Multiplayer remains experimental. In tests with two local game instances, a KR-67 and a T/A-30 received fuel simultaneously, both with Auto Contact enabled and with it off. Internet latency and a fully occupied tanker remain untested.

Optional receiver support for aircraft by Aryx requires the originals. AI assisted with code, geometry, textures, documentation and testing.
