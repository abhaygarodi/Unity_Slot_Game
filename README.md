# Jackpot Slots: a Unity Slot Machine

A classic three-reel slot machine built in **Unity 6** with the art provided for the assignment.
It has smooth, physically-inspired reel motion, a cryptographically secure RNG, payouts that are verified mathematically, and a set of bonus features from classic slots: a progressive jackpot, free spins, anticipation, and slam stop.

**Play it in the browser:** https://abhaygarodi.github.io/Unity_Slot_Game/ (or run [`Build/WebGL`](#running-the-webgl-build) locally)

![Three BARs on the payline in the WebGL build: WIN 400 at a bet of 10](Docs/screenshot.png)

---

## Contents

1. [Game overview](#game-overview)
2. [Running the WebGL build](#running-the-webgl-build)
3. [Opening the project in Unity](#opening-the-project-in-unity)
4. [Bonus features](#bonus-features)
5. [Thought process and approach](#thought-process-and-approach)
6. [Project structure](#project-structure)
7. [Regenerating content from scratch](#regenerating-content-from-scratch)
8. [Credits](#credits)

---

## Game overview

* **3 reels, 1 payline** (the centre row, marked by the red line and the arrows).
* **Winning rule:** you win when **all three reels show the same symbol** on the payline.
* Start with **1,000 credits**. Bets are **10 / 25 / 50 / 100**.
* Credits, bet, jackpot pool, free spins and the mute setting are **saved between sessions**.

### Paytable

| Combination on the payline | Pays | Bonus | Chance per spin |
|---|---|---|---|
| 7 · 7 · 7 | **100 × bet** | **+ the whole progressive jackpot** | 0.10 % (1 in 1,000) |
| BAR · BAR · BAR | **40 × bet** | | 0.34 % (1 in 296) |
| Bell · Bell · Bell | **15 × bet** | **+ 5 free spins** | 1.56 % (1 in 64) |
| Cherry · Cherry · Cherry | **3 × bet** | | 12.50 % (1 in 8) |

* **Hit frequency:** 14.5 % (about one winning spin in seven).
* **Return to player (RTP):** 91.6 % from line wins and free spins. In the long run the progressive jackpot pays back its 2 % contribution on top (about 93.6 %).

These numbers are calculated exactly from the reel strips (see [Fair RNG and verified maths](#2-fair-rng-and-verified-maths)) and confirmed by a 500,000-spin simulation in the test suite. The in-game paytable recomputes them live from the config asset.

### Controls

| Action | Mouse / touch | Keyboard |
|---|---|---|
| Spin | **SPIN** button or **pull the lever** | `Space` / `Enter` |
| Stop the reels early (slam stop) | **STOP** (same button while spinning) | `Space` |
| Skip a win presentation | | `Space` |
| Change bet | ◀ ▶ arrows next to BET | `←` `→` |
| Paytable | **PAYTABLE** | `P` |
| Sound on/off | **SOUND** | `M` |
| Close popup | ✕ on the popup | `Esc` |
| Reset game | ✕ **RESET** (top right) | |
| **Reviewer test mode:** force next spin to land 3 × Cherry / Bell / BAR / 7 | | `1` `2` `3` `4` |

> **Tip for reviewers:** the jackpot hits on 1 spin in 1,000. Press `4` then `Space` to see it right away, or `2` then `Space` to trigger free spins.

---

## Running the WebGL build

The ready-to-play build is committed in [`Build/WebGL`](Build/WebGL).

Browsers refuse to run WebGL content from `file://`, so serve the folder over HTTP. Any static server works. For example:

```bash
# Python 3 (preinstalled on most systems)
cd Build/WebGL
python -m http.server 8000
# then open http://localhost:8000
```

```bash
# or Node.js
npx serve Build/WebGL
```

The build uses gzip compression **with decompression fallback**, so it also works on hosts that don't send `Content-Encoding` headers, such as GitHub Pages or the Python server above.

**Play online:** the same build is published to GitHub Pages at **https://abhaygarodi.github.io/Unity_Slot_Game/** by the workflow in [`.github/workflows/deploy-webgl.yml`](.github/workflows/deploy-webgl.yml).

---

## Opening the project in Unity

1. Install **Unity 6.3 LTS** (built with `6000.3.30f1`; any 6000.3 patch works) with **WebGL Build Support**.
2. In Unity Hub choose **Add → Add project from disk** and select this folder.
3. Open **`Assets/Scenes/SlotMachine.unity`** and press **Play**.

**Tests:** open **Window → General → Test Runner → EditMode → Run All**. There are 33 tests covering the RNG, the payout rules, session settlement, free spins, the jackpot and an RTP simulation.

**Tuning:** select **`Assets/Data/SlotMachineConfig`** to edit reel strips, bets and jackpot settings, or a symbol in **`Assets/Data/Symbols`** to change its payout. Reel feel (speed, braking, overshoot) is on the `Reel` prefab, and spin and presentation timings are on the `SlotMachine` object in the scene.

---

## Bonus features

| Feature | Details |
|---|---|
| **Progressive jackpot** | 2 % of every paid bet feeds a pool (shown above the machine). Three 7s pay 100 × bet **plus** the whole pool, which then reseeds at 1,000. |
| **Free spins** | Three Bells award 5 free spins at the bet that triggered them. They auto-play, can re-trigger, and the bet is locked meanwhile. |
| **Anticipation** | When the first two reels line up a valuable symbol (Bell, BAR or 7), the last reel spins longer with a siren and a "COME ON...!" message. |
| **Slam stop and skip** | Pressing SPIN/Space while spinning stops the reels quickly; pressing it during a win presentation skips the count-up. |
| **The lever** | Click the cabinet's lever to spin. It animates on every spin. |
| **Celebrations** | Rolling credit meters with coin ticks, pulsing and glowing winning symbols, BIG WIN and JACKPOT popups with a fountain of coins and synthesized fanfares. |
| **Near-miss feedback** | "SO CLOSE!" when only the last reel misses. |
| **Persistence** | Progress is saved in PlayerPrefs (IndexedDB in the browser). |
| **Out-of-credits flow** | Automatically lowers the bet if you can't afford it, and offers a free demo top-up (YES/NO popup) when you're broke. |
| **Reviewer test mode** | Keys 1–4 force the next outcome so every feature can be checked in seconds. It can be turned off on the `SlotMachine` object. |

---

## Thought process and approach

### 1. Model first, presentation second

The project is split into two layers that never mix:

```
Assets/Scripts/Core     pure C# (no UnityEngine reference allowed: noEngineReferences = true)
                        RNG · reel strips · payout rules · wallet · jackpot · session · RTP maths
Assets/Scripts/...      Unity layer: reels, HUD, popups, audio, persistence, input
```

`SlotSession` plays the role a game server plays for a real slot machine. When the player spins, it settles the **entire** round in one step: it takes the stake, draws the outcome from the RNG, evaluates it, and pays the wallet and jackpot. Only **then** do the reels start moving, already knowing where they will land. That means:

* the animation can never influence an outcome, and closing the tab mid-spin can't lose a win (the state is saved before the reels move);
* the rules are unit-tested without Unity running.

### 2. Fair RNG and verified maths

* **RNG:** `CryptoRandomNumberGenerator` wraps the platform's cryptographically secure generator (`System.Security.Cryptography`, which maps to `crypto.getRandomValues` in the browser). Past spins can't be used to predict future ones. It uses **rejection sampling** to avoid modulo bias, so every reel stop is exactly equally likely. A chi-square test checks uniformity.
* **Weighted virtual reel strips:** each reel has 20 equally likely stops: 10 Cherry, 5 Bell, 3 BAR and 2 Seven. Rarer symbols simply appear less often, which is how real machines weight outcomes. What you see above and below the payline is the real strip, in order.
* **Maths:** the chance of three of a symbol is the product of its frequencies on each reel, e.g. 7·7·7 = (2/20)³ = 0.1 %. Free spins form a geometric series (each spin awards 0.078 free spins on average, so one paid spin leads to 1 / (1 − 0.078) ≈ 1.085 spins). `RtpCalculator` derives this, and a 500,000-spin Monte Carlo test checks that real play matches it.
* The RNG sits behind `IRandomNumberGenerator`, so tests and the simulation use a seeded generator and are reproducible.

### 3. Reel animation

`ReelView` scrolls a small pool of 5 symbol cells through a masked window. Its motion is a small state machine, and each phase is an exact function of time, so it looks identical at any frame rate:

1. **Wind-up:** a short backward kick, like a mechanical reel being released.
2. **Accelerate:** constant acceleration to top speed (22 symbols/s), with a vertical stretch and fade as a motion-blur cue.
3. **Brake:** a cubic ease-out whose starting velocity equals the spin speed, so there is no visible jolt. It aims slightly past the target...
4. **Settle:** ...and springs back onto the exact stop.

Reels start and stop left to right. When braking begins, the strip is re-indexed while it is a blur, so every reel brakes over the same distance and stop timing stays even. This is the same technique video slots use. Everything the player can actually read (the slowing symbols and the final window) comes from the real strip.

Authored, fixed-length motion (lever pull, popup in and out, win pulse, button breathing) uses **Animator clips** in `Assets/Animations`, where it is easy to tweak. Reel spinning is driven from **code** because it depends on runtime data: the RNG's target stop and the moment the player hits STOP.

### 4. Object-oriented, data-driven structure

* **Single responsibility:** the controller orchestrates, `ReelView` animates, `HudView` displays and raises events, `SlotAudio` plays sounds, and `SaveService` persists. Views contain no game rules.
* **Abstraction and polymorphism:** `IRandomNumberGenerator` has secure and seeded implementations. `PopupView` is an abstract base (open/close, input blocking, shared animation) for `WinPopup`, `ConfirmPopup` and `PaytablePopup`.
* **Data-driven:** symbols and the machine are `ScriptableObject`s. Change a payout or a reel strip in the Inspector and the game, the paytable and its RTP figures all follow.
* **Assembly definitions** enforce the layering: `SlotGame.Core` (pure C#), `SlotGame` (runtime), `SlotGame.Editor`, and `SlotGame.Tests.EditMode`.

### 5. Using the provided art

The art comes as aligned 816×624 layers. I measured the reel windows, lever and display panel from the images' alpha channels and composed the machine back to front: window backdrop → reels → payline → cabinet frame (with transparent windows) → lever. Additions on top of the art: a generated shading gradient that makes the flat reels read as cylinders, and a soft glow behind winning symbols. Sprite sheets are sliced per button state by [`Tools/prepare_art.py`](Tools/prepare_art.py). The raw art is kept untouched in [`ArtSource/`](ArtSource).

The scene, prefabs, animations and data assets are generated by an editor script ([`SlotGameProjectBuilder`](Assets/Scripts/Editor/ProjectBuilder/SlotGameProjectBuilder.cs)) from those measurements, so everything is pixel-aligned and reproducible. The output is ordinary Unity assets that can be edited by hand.

### 6. Audio

The art pack has no sound, so [`Tools/generate_sfx.js`](Tools/generate_sfx.js) synthesizes every effect from oscillators, filtered noise and envelopes: lever ratchet, reel hum loop, reel-stop thunks, chimes, a brass fanfare and coin pings. The output is reproducible and licence-free.

### 7. Trade-offs and next steps

* **One payline:** this keeps the brief's "all slots show the same symbol" rule unambiguous. The model evaluates a list of symbols, so more lines would mean evaluating more symbol lists, not changing the rules.
* **Legacy Input Manager** for keyboard shortcuts, isolated in `KeyboardShortcuts` so it could be swapped for the Input System package.
* **Next:** PlayMode tests for the reel animation, a settings panel (turbo spins, autoplay), and an addressable symbol pack to swap themes.

---

## Project structure

```
Assets/
├── Animations/           Animator controllers + clips (lever, popups, symbol win, spin button)
├── Art/                  Game-ready sprites (machine layers, symbols, background, effects)
├── Data/                 ScriptableObjects: SlotMachineConfig + one asset per symbol
├── Prefabs/
│   ├── Machine/          SymbolCell, Reel (nested SymbolCells)
│   └── UI/               TextButton, PaytableRow, WinPopup, ConfirmPopup, PaytablePopup
├── Scenes/               SlotMachine.unity
├── Scripts/
│   ├── Core/             Pure C# game model (RNG, reels, payouts, economy, session, RTP)
│   ├── Data/             ScriptableObject definitions
│   ├── Gameplay/         SlotMachineController, ReelView, SymbolView, LeverView, input
│   ├── UI/               HUD, counters, coin shower, popups
│   ├── Audio/            SlotAudio
│   ├── Persistence/      SaveService
│   └── Editor/           Import rules, project builder, WebGL build script
├── Sounds/               Synthesized sound effects
├── Tests/EditMode/       NUnit tests for the core model
├── UI/                   UI sprites (panels, buttons) and font material presets
└── WebGLTemplates/       Custom web page: scales the game to fit any browser window at 16:9
ArtSource/                Original assignment art, untouched
Build/WebGL/              Playable WebGL build
Docs/                     README screenshot
.github/workflows/        Publishes Build/WebGL to GitHub Pages
Tools/                    Art preparation (Python) and sound synthesis (Node.js) scripts
```

---

## Regenerating content from scratch

Everything under `Art/`, `UI/Sprites/`, `Sounds/`, `Animations/`, `Data/`, `Prefabs/` and `Scenes/` can be regenerated:

```bash
python Tools/prepare_art.py        # needs Pillow (pip install pillow)
node Tools/generate_sfx.js
```

Then in Unity use **Tools → Slot Game**:

1. **Import TextMesh Pro Essentials**
2. **Build Scene, Prefabs and Animations**
3. **Build WebGL**

or from the command line:

```bash
Unity -batchmode -quit -projectPath . -executeMethod SlotGame.EditorTools.SlotGameProjectBuilder.BuildAll
Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SlotGame.EditorTools.WebGLBuilder.Build
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml
```

---

## Credits

* **Art:** provided with the assignment (cabinet, lever, symbols, buttons, panels, background).
* **Sound effects:** synthesized for this project by `Tools/generate_sfx.js`.
* **Font:** Liberation Sans, the TextMesh Pro default (SIL Open Font License).
