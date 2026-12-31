# Local playtest assets

The project runs with its original art if the optional Store assets are absent. To reproduce the upgraded playtest, download these four packages in Unity Package Manager under **My Assets**:

- 3D Character Sci-Fi Robots Bundle
- FPS Shooter Aiming
- MC Sample - Believable 3D Animations by MoCap Central
- Low Poly Weapon Series V 1

From the repository root, run `./Import-PlaytestAssets.ps1` in PowerShell. The script reads the Unity download cache and copies the assets used by FORMAT into ignored local folders. Refresh Unity, then use **FORMAT → Build Castle Bravo Playtest**. The build is written to `Builds/FormatCastleBravo`.
