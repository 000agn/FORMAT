# Local playtest assets

The project runs with its original art if the optional Store assets are absent. To reproduce the upgraded playtest, download these optional packages in Unity Package Manager under **My Assets**:

- FPS Shooter Aiming
- MC Sample - Believable 3D Animations by MoCap Central
- Low Poly Weapon Series V 1

From the repository root, run `./Import-PlaytestAssets.ps1` in PowerShell. The script reads the Unity download cache and copies the assets used by FORMAT into ignored local folders. Refresh Unity, then use **FORMAT → Build Castle Bravo Playtest**. The build is written to `Builds/FormatCastleBravo`.

## Fitting the weapons in Unity

1. In Unity 6000.7.1f1, open **Window → Package Manager → My Assets**. Download the optional packages above. Run the import script, then use **Assets → Refresh**. If you use a custom Unity cache, pass its Asset Store directory with `-Cache`. The script preserves existing files. Keep edited parts in prefab variants or wrappers.
2. Open **Assets → Format → Scenes → LondonLinePelham**. The original robot builders load **Pistol_R** twice for the Skirmisher and **AR_X** once for the Assault. The two playable rifles use **AR_W** and **AR_X**. The importer places these in `Assets/Format/Resources/LocalStore/Weapons`. Leave their magazine, bolt and barrel names intact.
3. For a custom fit, use Prefab Mode to add empty children to the weapon. **MuzzleSocket** sits at the bore exit. **TriggerGrip** and **SupportGrip** mark hand contacts. **BrakeSocket** and **ExtensionSocket** share the muzzle, **GripSocket** sits under the rail and **OpticSocket** sits above the receiver. Align positive Z down the barrel and positive Y up. Keep socket scales at one. Each marker is optional.
4. Create an empty prefab root per accessory, with the asset pack mesh as its child. Rotate and scale the child until the root sits on the contact point. On a scope or reflex sight, put a child named **SightCenter** at the centre of the clear aperture. For built-in optics put **SightCenter** directly under the weapon. Use a clear lens and remove any duplicate fixed optic from your variant. The unmarked rifle fallback aims just above the solid mesh.
5. In the Scene view select the rifle, or use the Hierarchy search `t:GruntRifle` to include inactive weapons. In **Grunt Rifle → Optional fitting prefabs**, assign **Brake**, **Grip**, **Extension** and **Optic**. Repeat for the other rifle. Shared defaults also load from `LocalStore/Weapons/Attachments` using those four filenames. The slots are created at runtime. Re-enter Play Mode after editing assignments.
6. In Play Mode click **Primary** and choose a rifle. Deploy, collect RAM with **E** and sell it at the trader with **E**. At the weapons bench use **B** for the gunsmith. Click **Buy + Fit**, **Remove** or **Equip**, then confirm with **Enter**. Purchases and selection are saved per primary on this device. The brake and extended barrel share a slot. Magazine capacity and reload upgrades still use **E** and **F** at the bench.
7. The HUD is generated in Play Mode under **Operator HUD → Safe area**. Check it in the Game view at 1280×720, 1024×768 and an ultrawide resolution. The canvas uses **Scale With Screen Size → Expand**. No scene references need assigning.

## Defence playtest

Press **L** near the main entrance with the opening clear. The illuminated perimeter marks the active hold. A defender inside pauses capture. Empty points begin recovering after five seconds. A successful hack opens the shutter and takes A. The next holds are the ticket hall and Platform 2. After C falls, destroy the purple drones before a ten-second upload completes. Clearing the last regular wave stops replacements and leaves any existing uplinks in the final sweep.

The current test settings are 14 seconds for the shutter hack, nine seconds for an open hold and 12 seconds between Uplink launches. For a batch regression check, run the Unity editor with `-batchmode -projectPath <project> -executeMethod LondonLineCheck.Launch -logFile Logs/Defence.log` and let the check exit Play Mode. Look for `CHECK complete 0`.
