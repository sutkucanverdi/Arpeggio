# Arpeggio — SENG216 Milestone 2 Prototype

A stylized **3-Scene 2.5D Samurai Cat musical action-exploration platformer** built in **Unity 6 (`6000.6.6f1`, URP)** with *Ori*-inspired painted parallax backdrops, custom animated URP shaders, sculpted mountainous terrain, free **CC0 Quaternius 3D models**, **HD-2D hand-painted watercolor characters**, a **Chapter 9 textbook-faithful Paper Prototype**, and the **Milestone 2 Report**.

## 3-Scene Architecture
1. **`Assets/Scenes/00_MainMenu.unity`:** Live animated cherry-blossom valley backdrop, drifting sakura petals, ambient pentatonic music, sleek Title UI, and 3-panel **3D Layered Animated Manga Prologue** fading smoothly into Scene 1.
2. **`Assets/Scenes/01_MountainSanctuary.unity`:** Sculpted multi-elevation mountainous 2.5D world (`Courtyard → Spring Mountain → Chime Waterfall Gorge → Lantern Terrace → Silent Summit Ascent`) with custom URP parallax Valley-to-Waterfall backdrop blending, animated waterfall cascades, CC0 Quaternius 3D trees/rocks/arches/torches, HD-2D watercolor Samurai Cat (storing all 4 Sacred Notes inside his **woven backpack sack**) & 4 beast-warrior bandit types, **Arpeggio Bounce** Chime Bells, zero-clutter *Ori* HUD, translucent *Ori* World Map (`[M]`/`[Tab]`), and the 4-socket **Sanctum Gate & Portal**.
3. **`Assets/Scenes/02_BossSanctum.unity`:** Dedicated moonlit mountain peak Boss Arena backed by the Great Sakura Spirit Tree beneath a full moon, **Pre-Boss Manga Standoff Cutscene**, **Shogun Kurokiba** Boss battle, 4-Pedestal **Resonance Altar** (`Do → Mi → Sol → Si` emerging from the woven pack), and **Victory Epilogue Manga Cutscene**.

## How to Open & Build All 3 Scenes (Unity 6 `6000.6.6f1`)
1. Open this folder in **Unity Hub** using **Unity `6000.6.6f1`**.
2. Click **`Arpeggio → Rebuild All 3 Scenes`** from the top menu bar *(generates all 3 `.unity` scenes, sets `EditorBuildSettings` order `0 → 1 → 2`, and captures 1920×1080 screenshots into `Docs/Screenshots/`)*.
3. Open `Assets/Scenes/00_MainMenu.unity` (or play any of the 3 scenes standalone!) and press **Play (▶)**.

## Milestone 2 Deliverables (`Docs/`)
* `Docs/Arpeggio_Milestone2_Report.docx` — Complete English Milestone 2 Word report aligned with SENG216 rubric & Jeremy Gibson Bond (Ch. 7–10, Fig. 10.1).
* `Docs/Arpeggio_Chapter9_Paper_Prototype.pdf` — 2-page textbook-faithful Paper Prototype Kit (Page 1: `A–F × 1–4` branching mountain grid + Fig. 9.3–9.5 path/softlock audit; Page 2: Fig. 9.2 screen-swapping Paper GUI usability mockup).
* `Docs/Screenshots/` — Real 1920×1080 Unity 6 gameplay screenshots.
