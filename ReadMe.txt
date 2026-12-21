ARPEGGIO — Kayıp Şehirlerin Ezgisi | SENG216 • Group 6 • Milestone 3

OYUNCU
Arşivi çıkar. Arpeggio.html dosyasını bilgisayarda güncel Chrome veya Edge
ile aç. İnternet bağlantısı gerekmez. Enter ile başla. Ses için V.
A / D ve çift Space ile avluyu geç. E ile taşları yükselt. J ile saldır.
M harita, H yardım, Esc duraklatma. Dört şehri istediğin sırayla bitir.
Şehir girişinde J kesin bir koruma verir. K eşit olasılıkla iki veya sıfır verir.
• Koi — Kayıklarla çatılar arasında ilerle, dev balıkla karşıya geç.
• Şelale — J ve K ile üç altın çanı çal.
• Bambu — Çöken zeminde arkandaki ruhtan kaç.
• Yastık — Yastıklardan sek, E ile üç yavruyu kurtar. Q ile zırh kır.
Harmony Bar yalnızca zirvede açılır. Yenilince Enter ile tekrar dene.

PLAY
The valley has lost four voices. Play Do at the river and enter the gate.
Visit all four towns in any order. In the courtyard jump twice with Space.
J slashes, Q delivers a heavy blow and L dashes. E interacts. H shows help,
M shows the map, V toggles sound. Esc pauses field play and the duel.
Each completed town adds one synchronized stem to the score.
J guarantees one ward. K grants two on d4 results 3 or 4, otherwise zero.
Cross boats in Koi, ring three bells at the waterfall, outrun the spirit
in Bamboo and rescue three kittens in Pillow City.
Death restarts the current challenge, retaining completed towns.
The Harmony Bar only appears at the summit before the duel.
Play Do/Re/Mi/Sol/La with D/F/Space/J/K within 235 ms of the beat. A wrong
key in the window spoils only that note. 36/48 earns Gold. R retries the
song at the result screen. Enter proceeds even after zero hits.

The duel runs in real time. J slash, K ranged, Q break armor, L dash.
Space dodges a Wave for free before your action. Dash a Slam for a free
counter. A Slash rolls a d4 and crits on 4, or on 3–4 with Gold. A blocked
Slash gives energy. Use Q twice against two armor layers. On death, Enter
retries the duel. At victory R returns to the menu. A new game clears progress.

UNITY PROJECT
Unity 6000.6.6f1. Add the extracted project folder via Unity Hub. Open
Assets/Scenes/00_MainMenu.unity and press Play. Keyboard required. Use
Arpeggio > Build Windows Playtest (.exe) with Windows Build Support installed.
The 00_MainMenu GameManager starts CitySpiritsPlayer at runtime. The M2
scene objects are deactivated. Directly opening the other scenes runs legacy
content. Do not rebuild the scenes for M3. Existing .unity files are unchanged.
The offline HTML client is a separate Canvas/Web Audio export of the shared
C# gameplay rules. It is not a Unity WebGL or Windows build.

SOURCES AND HELP
Group 6 base project, story panels, backdrops and character illustrations
https://github.com/sutkucanverdi/Arpeggio/tree/ee94ab75ac98ca88d41efaa90a4843c7a8705eb7
Assets/Resources/Voices/p*.bytes directly reuse the group textures.
Legacy Quaternius models, CC0, https://quaternius.com/ (license in
Assets/ThirdParty/Quaternius/License_CC0.txt). Unity packages and versions
are listed in Packages/manifest.json. Prior inspirations and original AI
disclosure are in the group's M2 report, section 7.
OpenAI Codex assisted with code, Turkish dialogue, procedural music, layout,
automated tests, documentation and the automated demo. Rebuild audio in order with Python, NumPy and SoundFile.
1. Tools/score.py generates the combat track and effects.
2. Tools/nocturne.py replaces the field and Harmony music. Its original
36-second A minor theme uses FluidSynth 2 with the TimGM6mb soundfont
(Tim Brechbill and David Bolton, GPL-2, Debian timgm6mb-soundfont).
Only rendered audio is included. No soundfont is distributed.
https://www.fluidsynth.org/  https://packages.debian.org/timgm6mb-soundfont
https://numpy.org/ • https://python-soundfile.readthedocs.io/
Tools/web.py produces the HTML client from the compact shared C# source
and Tools/page.html. Run from the project root with Python 3. The HTML file is written to Build. The release
includes pre-generated assets. Tools/RulesTest.cs is a standalone test host.

LIMITATIONS
Desktop keyboard, Turkish UI, 16:9 design space. Progress lasts one run.
The new campaign uses parallax sprites and custom platform physics, with
fixed paths and a route selector. Desktop Chromium was tested via automation.
Unity-specific rendering, import, build, hardware latency and first-time
human session length remain unverified. The demo is an automated run, not
human evaluation. No member-specific M3 contributions have been assumed.
