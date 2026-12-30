ARPEGGIO: THE SONG THE VALLEY FORGOT
SENG216 Introduction to Game Design & Development, Group 6
Milestone 3: Playable Digital Prototype

Group members:  Semih Utku Canverdi, Elif Beliz Özçimen, Batın Abiş, Akın Akca, Bera İsmail Hamsici
Unity version:  6000.6.6f1 (Universal Render Pipeline)
Platform:       Windows, 64 bit
Repository:     https://github.com/sutkucanverdi/Arpeggio


1. START HERE
-------------
Playable build:  extract the whole folder and open Arpeggio.exe. Unity is not needed.
                 Windows may show a SmartScreen warning because the game is not signed.
Unity project:   open the project folder with Unity 6000.6.6f1, open Assets/Scenes/00_MainMenu.unity and press Play.

Short of time?   Choose "Short Demo" on the title screen. It is the first chapter of the game, from the opening to the
                 first voice that comes home. It has a clear end page, and from there you can walk on, go straight to
                 the final song and the Guardian, or return to the title.
Language:        English is the default. Turkish is the first row of Settings.
Slow computer?   Settings > Picture quality. The game also picks a level by itself.


2. THE GAME
-----------
The Guardian of Silence has stolen one voice from each town of a sakura valley. You are Kuro-Neko, a samurai cat with a
flute and only one note left, Do. Every voice you bring home (Re, Mi, Sol, La) adds its own instrument to the music for
good: Re the flute, Mi the viola, Sol the strings, La the harp. Do brings the drum. At the summit you play the song of the
five voices with everything you have found, and then face the Guardian.

How to win:      find the four missing voices, play the song at the summit, defeat the Guardian of Silence.
How to lose:     without Life the cat wakes up at the last Spirit Spring. Notes and skills are never lost.
                 Water and deep falls cost Life. At the summit the duel starts again, and the song stays played.
What you see:    lanterns are Life, blue crystals are Energy, the five medals are the voices you have found.
                 A line on the right names the next step when it changes. The map [M] and the notebook [N] show the rest.
The song:        if you play 80% of its notes or more, the Guardian loses his armor and critical hits become
                 twice as likely (50% instead of 25%).


3. CONTROLS
-----------
All keys can be changed in Settings > Key bindings. The game shows the keys on the screen when they are needed.

                               Keyboard and mouse          Xbox controller
Move / climb                   A D / W S (or arrows)       left stick (a light push walks)
Jump, again in the air         Space                       A
Hat: glide in the air,
     shield on the ground      hold F                      hold LT
Spirit Slash                   left click or J             X
Spirit Arc                     right click or K            B
Wind Dash                      Shift or L                  RT
Chord Smash                    Q                           RB
Talk, use, save                E                           Y
Listen to a voice              hold E                      hold Y
Call Do, the guide             G                           press the right stick
Map / notebook                 M / N                       View / LB
Pause                          Esc                         Menu
The song at the summit         D F Space J K               LB X A B RB

PlayStation controller: the buttons are in the same places, and the game shows their own signs.
If it does not recognise the controller, choose it in Settings > Controller buttons.
So far this was tried with a simulated controller only.


4. ASSETS WE DID NOT MAKE
-------------------------
3D models:   Quaternius, public domain (CC0), https://quaternius.com/
             The stone columns come from there. More models of the same packs are in Assets/ThirdParty but are not used.
             Licence: Assets/ThirdParty/Quaternius/License_CC0.txt
Sound font:  TimGM6mb by Tim Brechbill and David Bolton (GPL-2), https://packages.debian.org/sid/timgm6mb-soundfont
             Used with FluidSynth (https://www.fluidsynth.org/) to record the lullaby. Only the recording is in the game.
Fonts:       Candara and Constantia, which come with Windows. They are not copied into the game.
Engine:      Unity 6 with the packages Universal RP, Input System and Unity UI.

Made for this project:
Lullaby "Valley Nocturne": composed by Elif Beliz Özçimen, made with OpenAI Codex.
All other music and all sound effects are computed by our scripts in the folder Tools. No samples are used.
All other 3D models are built by our editor scripts in Assets/Editor.

Generative AI: AI tools were used throughout development: for most of the program code, for the scripts that build the
models, the music and the sounds, for the painted backgrounds and leaf textures, for automated tests, and to help draft
and edit documents. Semih Utku Canverdi worked with Claude Opus 5.5 and 5.6 (Anthropic), Elif Beliz Özçimen with
GPT-6.3 Astra and Codex (OpenAI). The idea, the design decisions and the choice of what to keep or to throw away are the
group's own.


5. HELP FROM OUTSIDE THE GROUP
------------------------------
Two external playtesters tried the Milestone 2 build. Their findings are in the Milestone 2 report.
Demirhan Yorulmaz, İnci Sena, Emir Taha Gülcü and Ege Beçin played builds informally and told us what they noticed. Such
remarks led to clearer guidance in the bamboo and the wind, to barricades that only the dash breaks, to long falls that
hurt unless the hat is open, to the removal of the Spirit Spring beside the Guardian, and to the repair of a visible mistake
(the hat stayed in the cat's paw after defending).
Nobody outside the group wrote code or made assets for the game.


6. SOURCES WE USED
------------------
Bond, J. G. (2023). Introduction to Game Design, Prototyping, and Development (3rd ed.). Pearson.
Games that inspired us: Ori and the Will of the Wisps (Moon Studios, 2020), Guitar Hero (Harmonix, 2005).
We did not follow any tutorials, videos or other websites. The pages of the assets we used are linked in section 4.


7. KNOWN BUGS AND LIMITATIONS
-----------------------------
- Windows only. There is no WebGL build.
- The current version has been checked with scripted tests. It has not been through a structured playtest with people
  from outside the group yet. That is planned for the final submission.
- Computers with graphics built into the processor use the low picture quality.
- Voices speak in text only. There is no voice acting.
- The strength of the Guardian was tuned with few duels. It may still be too hard or too easy for new players.


8. FOR THE INSTRUCTOR
---------------------
- The repository is public and opens without an invitation. We will add the instructor as a collaborator as soon as we have
  the GitHub user name.
- The three scenes are generated by code. Assets/Editor builds them (menu Arpeggio), so please read the builders instead
  of the scene files. The game itself is in Assets/Scripts: Core, Player, Combat, World, Quests, Audio, UI and Story.
- The flute screen of Milestone 2 is gone on purpose. The song of the five voices at the summit took its place. The design
  summary explains this and the other changes.
- The build of Milestone 2 is still available: https://github.com/sutkucanverdi/Arpeggio/releases/tag/milestone2-playtest
