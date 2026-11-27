# Unity Slot Machine

A 3-reel slot machine built in Unity 6 (C#, uGUI, legacy `Text`) and shipped as a WebGL build.

## Game Overview

Pick a bet, press **SPIN**, and win when **all three reels show the same symbol** on the pay line
(the centre row). Payout = `bet × symbol multiplier`.

| Symbol | Weight | Chance to land | Payout | Share of RTP |
|---|---|---|---|---|
| Seven | 5 | 5 % | ×50 | 0.6 % |
| Bell | 15 | 15 % | ×20 | 6.8 % |
| Cherry | 30 | 30 % | ×10 | 27.0 % |
| BAR | 50 | 50 % | ×5 | 62.5 % |
| **Total** | 100 | — | — | **96.9 %** |

- **Win chance:** 15.6 % of spins (sum of the cubed weights).
- **RTP:** ≈ 97 % of all money wagered comes back over time.
- **Starting balance:** 1000 coins. **Bets:** 10 / 50 / 100.

**Controls**

| Input | Action |
|---|---|
| Big ▶ button (right) or the lever | Spin |
| ◀ / ▶ buttons under **BET** | Decrease / increase the bet |
| Popup **YES** | Restart with a fresh balance |
| Popup **NO** | Dismiss the popup |

**Menu commands** (Unity Editor, `Slot Game` menu): create folders → create symbol assets →
build the main scene → run the 100,000-spin RNG simulation → apply WebGL player settings.

## Instructions to Run the WebGL Build

1. **Play online:** _&lt;add your GitHub Pages link here&gt;_
2. **Play locally** — browsers block WebGL from `file://`, so serve the folder over HTTP:
   ```
   cd Build/WebGL
   python -m http.server 8000
   ```
   then open <http://localhost:8000>.
   (Any static server works — compression is Disabled, so no special headers are needed.)

**To rebuild it yourself**

1. Open this folder in Unity Hub (Unity 6000.x). If the editor asks to upgrade, accept.
2. Run `Slot Game → 3. Build Main Scene` (this also configures sprites and creates the symbols).
3. Press **Play** and check the game works.
4. `File → Build Settings → WebGL → Switch Platform`.
5. In `Project Settings → Player → WebGL → Publishing Settings` confirm
   **Compression Format = Disabled** (or run `Slot Game → 5. Apply WebGL Player Settings`).
6. `File → Build Settings → Build…` and choose the `Build/WebGL` folder in this repository.

## Bonus Features

- **Free spins on three BARs** — three BARs on the pay line pay ×5 *and* award 3 free spins.
  They play automatically (controls stay locked), cost no bet, and pay like a normal spin.
  Re-triggering during a free spin adds 3 more. Implemented in `WinEvaluator` + a
  free-spin chain in `SlotMachineController`.
- **Lever pull animation** (`LeverAnimator`) — the handle swings out and eases back on every spin.
- **Payline highlight** (`WinLineFlash`) — a thin gold line marks the centre row and flashes on a win.
- **Animated win counter** (`UIManager.SetWinAnimated`) — the win amount counts up on a payout.
- **Sprite-swap button feedback** — normal / hover / pressed / disabled states from the button sheets.
- **Optional audio** (`AudioManager`) — drop clips into `Assets/Sounds` and assign them in the
  Inspector; the game runs silently if none are assigned.

## Thought Process / Approach

- **Result first, animation second.** `RandomSymbolSelector` (weighted RNG, `System.Random`)
  decides all three symbols *before* the reels move; `Reel` then animates and lands on that exact
  result. Fairness therefore never depends on frame rate, timing or animation length.
- **The strip is visual only.** Each reel scrolls a fixed 8-symbol strip (different order per
  reel) purely for looks — the winning symbols come from the RNG, not from where the strip stops.
- **Single responsibility / OOP.** `Reel` = animation, `WinEvaluator` = rules, `WalletManager` = money,
  `UIManager` = display (no rules), `SlotMachineController` = flow, `SymbolData` (ScriptableObject)
  = paytable data. New symbols or payouts are Inspector edits, no code changes.
- **Reel motion.** Five pooled `Image` rows scroll over a circular strip (no gaps, no per-frame
  allocations). The stop deceleration is derived from the travel distance so the ease-out starts at
  exactly the spin speed (no visible jerk), plus a small `EaseOutBack` bounce to settle on the line.
- **Measured, not guessed.** The builder reads `slot-machine5.png` pixels to find the three real
  reel windows and `slot-machine2.png` for the lever pivot, then positions and clips the reels to
  those exact rectangles (`RectMask2D`). The cabinet front (`slot-machine4.png`) has transparent
  windows, so symbols appear inside the machine.
- **Layering:** window backgrounds → reels → pay line → cabinet front → lever → HUD → popup.
- **Proving the numbers.** `Slot Game → 4. Run RNG Simulation (100,000 spins)` runs the real
  `RandomSymbolSelector` + `WinEvaluator`, prints measured win rate and RTP next to the analytic
  expectation, and flags anything outside tolerance.
- **Guardrails.** No `FindObjectOfType` in `Update`, no allocations in the spin loop, all tunables
  are `[SerializeField]` values or named constants, and the stop callback can never be swallowed
  (which would otherwise deadlock the spin coroutine).

## Project Structure

```
Assets/
  Scripts/        runtime classes (SlotGame namespace)
    Editor/       menu tools: sprite slicing, scene builder, RNG simulation, WebGL settings
  Sprites/        provided art (all Sprite 2D and UI; sheets sliced into states)
  ScriptableObjects/  Seven / Bell / Cherry / Bar paytable assets (generated)
  Scenes/         Main.unity (generated by Slot Game → 3. Build Main Scene)
  Prefabs/  Animations/  UI/  Sounds/   (folder scaffolding, ready for additions)
Packages/         Unity package manifest
ProjectSettings/  Unity project version
Build/WebGL/      committed WebGL build
Reference/        target_look.gif reference
```
