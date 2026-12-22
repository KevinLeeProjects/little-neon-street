# Little Neon Street

Run a Korean street food cart outside Exit 3 from 6 p.m. to midnight. A short queue is a good time to cook ahead, but unsold stock can eat into the night's earnings. Choose when to restock, adjust prices and decide whether a group order is worth tying up the counter.

![The cart at the start of a shift, with the Korean night market and counter controls visible](docs/street.png)

## Start a shift

1. Open this directory in Unity Hub using **6000.7.1f1**, the version in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. Let Unity restore packages. Open [Title.unity](Assets/Scenes/Title.unity) and press Play.
3. Pick a save slot, name your cart and customize the owner. Follow the practice shift or skip to Night 1.
4. Buy a pack under **Supplies**, cook tteokbokki at the **Counter** and open for business. Check **Unlocks** after your fifth sale.

Drag or use WASD to pan. Scroll to zoom, press **F** to return to the cart and **Space** to pause.

## Progression

| Portions sold | What opens next |
| ---: | --- |
| 5 | Odeng, menu pricing and automatic cooking and serving |
| 15 | Hotteok and group orders |
| 30 | Individual ingredients, supplier tiers, stock automation and financial reports |

The game awards at most one milestone per selling night. Extra sales carry over toward the next goal.

## How it works

[FoodCart.cs](Assets/Scripts/FoodCart.cs) holds the simulation state. [Trading.cs](Assets/Scripts/Trading.cs) draws the service interface. [FirstBlock.cs](Assets/Scripts/FirstBlock.cs) composes moving sprites over a precomputed street scene. The Unity game and Windows preview share these systems.

## Test without opening Unity

On Windows with .NET Framework and Windows PowerShell, run the following from the repository root.

```powershell
powershell.exe -NoProfile -File Tools\TestPreview.ps1 -SkipBake
```

The script builds a local preview and checks gameplay, tutorial progression and save handling. Launch `Preview\LittleNeonStreet.exe` after the build. Omit `-SkipBake` to rebuild the street from the source artwork under `Tools/Art`. The repository includes the baked scene, original AI-generated source art and music.
