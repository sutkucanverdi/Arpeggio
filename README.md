# Arpeggio: The Song the Valley Forgot

A 2.5D action platformer about harmony, made in Unity 6 by Group 6 for SENG216.

The Guardian of Silence has stolen a voice from each town in a sakura valley. You are Kuro-Neko, a samurai cat with a flute and one note left. Every voice you bring home adds its instrument to the music for good, until the whole valley plays again.

![Title screen](Docs/Screenshots/m3/title.jpg)

| | |
|---|---|
| ![Koi Lanterns](Docs/Screenshots/m3/koi.jpg) | ![Waterfall Temple](Docs/Screenshots/m3/falls.jpg) |
| ![Pillow Town](Docs/Screenshots/m3/pillow.jpg) | ![The song of the five voices](Docs/Screenshots/m3/song.jpg) |

## Play (Windows)

1. Download `Arpeggio_v1.0_Windows.zip` from the [latest release](https://github.com/sutkucanverdi/Arpeggio/releases/latest).
2. Extract the whole ZIP.
3. Open `Arpeggio.exe`. Unity is not needed.

Windows may show a SmartScreen warning because the game is not signed.

Short of time? *Short Demo* on the title screen is the first chapter, from the opening to the first voice that comes home. From its last page you can walk on, or go straight to the summit.

All keys can be changed in the settings. On a slow computer the game lowers the picture quality by itself; the settings can change it too.

| Action | Keyboard and mouse | Xbox controller |
|---|---|---|
| Move | A / D | Left stick: a light push walks, a full push runs |
| Climb golden rungs | W / S | Left stick |
| Jump, and again in the air | Space | A |
| Glide with the straw hat: break a long fall, ride a rising wind | hold F in the air | hold LT |
| Straw hat as a shield: costs 1 Energy a blow, nothing at the exact moment | hold F on the ground | hold LT |
| Spirit Slash | Left click or J | X |
| Spirit Arc | Right click or K | B |
| Wind Dash | Shift or L | RT |
| Chord Smash | Q | RB |
| Talk, use, save | E | Y |
| Listen to a lost voice until it comes along | Hold E | Hold Y |
| Call Do, the guide | G | press the right stick |
| Map and travel | M | View |
| Notebook | N | LB |
| Pause | Esc | Menu |
| The five strings of the summit song | D F Space J K | LB X A B RB |

On a PlayStation controller the buttons are in the same places, and the game shows their own signs. If it does not recognise the controller, choose it in *Settings > Controller buttons*. So far this was tried with a simulated controller only.

## What is in version 1.0

- One connected valley with twelve named places, climbs upwards and caves below, side quests, hidden letters and golden strings.
- English and Turkish. English is the default; the first row of Settings changes the language at once.
- The five voices are not picked up in passing. Hold the button, hear the phrase to its end, and the note comes along.
- Music in every region. Each place has its own theme on the same clock as the lullaby, and starts out muffled. Every voice you bring home adds its own instrument to all of them. Drums join when raiders are after you.
- Blows that land on the beat give back more energy, and the Guardian fights on the beat of the duel.
- Four save places, shown with a picture on the title screen. The game also saves by itself.
- The song of the five voices at the summit: a rhythm stage with five strings, played with everything you have found. Play it really well and the Guardian loses his armor.
- A Guardian fight in two movements, and free roaming after the ending.

### The voices and their instruments

| Voice | Where | Joins the music as |
|---|---|---|
| Do | the shore where the journey begins | drum |
| Re | Koi Lanterns, the lantern town | flute |
| Mi | Waterfall Temple | viola |
| Sol | Bamboo Pass | strings |
| La | Pillow Town | harp |

A new instrument steps forward for a few seconds, then it plays along in every region for the rest of the journey.

## New in the update of 29 December 2026 (Milestone 3)

- The Short Demo, own key bindings, and three picture qualities with smooth edges.
- Raiders have closed the road in four places. Only Wind Dash breaks through.
- A new chase in Bamboo Pass, and a new crossing in the Echo Caves with a rolling drum and a singing bridge.
- The summit song is played on a great flute.
- With a controller the cat walks as slowly or as fast as you push the stick, with steps to match.
- The scene of Master Toker and the ninja has its own sounds, and the cat rides the giant koi on one knee.
- A new journey begins with music. Before, the valley stayed silent until the first voice was heard.

What we found while testing, with cause and repair: [Milestone3_Test_Findings.md](Docs/Milestone3_Test_Findings.md). Sources, help from outside the group and known limitations: [ReadMe.txt](ReadMe.txt).

## Open the Unity project

1. Open this folder in Unity Hub with Unity `6000.6.6f1`.
2. Open `Assets/Scenes/00_MainMenu.unity` and press Play.

The three scenes are generated. Change the code in `Assets/Editor` and rebuild them from the `Arpeggio` menu instead of editing them by hand. `Tools/make_music.py`, `Tools/make_layers.py`, `Tools/make_concert.py` and `Tools/make_sfx.py` generate the region themes, the instruments of the voices, the summit song and the sound effects.

## Milestone 2

The playtested Milestone 2 build stays available as its own release: [milestone2-playtest](https://github.com/sutkucanverdi/Arpeggio/releases/tag/milestone2-playtest). It is an earlier design with a bamboo flute performance before the boss. The printable [paper prototype kit](Docs/Arpeggio_Chapter9_Paper_Prototype.pdf) belongs to the same milestone; the report calls this file `Arpeggio_Paper_Prototype_REVISED.pdf`. The `PaperProto_*` images and the older screenshots in `Docs/` come from earlier drafts.

## Credits

- Game design, story and development: Semih Utku Canverdi and Elif Beliz Özçimen.
- Thanks to the players from outside the group who tried builds and told us what they noticed: Demirhan Yorulmaz, İnci Sena, Emir Taha Gülcü and Ege Beçin.
- Region themes and sound effects: computed in code, written with a generative AI tool. Details of all the music are in [CREDITS.txt](Assets/Resources/Music/CREDITS.txt).
- 3D nature models: Quaternius (CC0), see [the licence](Assets/ThirdParty/Quaternius/License_CC0.txt).
- Generative AI tools were used for code and art during development.
