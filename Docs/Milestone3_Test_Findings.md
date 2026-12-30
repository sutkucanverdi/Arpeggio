# Arpeggio: bugs found during testing

Date: 27 December 2026. Tested version: 1.0 (`b6892fc`) and the fixes made on top of it.
For the testing parts of Milestone 3 and the final report.

## How the bugs were found

- **Player report:** a friend of a team member played version 1.0 and saw that the hat stayed in the cat's hand.
- **Random input test:** an automated script presses random buttons and checks rules that must always hold, for example "the hat is on the head when no button is held" or "the cat is never invisible for long".
- **Code review:** reading the scripts that control time, menus and damage.

The random input test and the code review were done with an AI assistant. They are automated checks, not playtests with people. Only finding 1 comes from a player outside the team. Findings 24 to 26 were noticed by a team member while playing.

One day earlier, on 26 December 2026, another informal player had stopped in Bamboo Pass: it was not clear that the way leads up, and that the wind throws the cat. That was a question of guidance, not a bug. The arrows, the smiling guide and the text cards we tried first were removed again. Leaves and a strip of cloth now rise with the wind, small lights mark the climb, and there is ground under the first wind. No new player has tried this version yet.

Players from outside the group also told us these things about earlier builds. They were remarks in conversations, and we did not write down who said which one.

| Remark | What the game does now |
|---|---|
| The dash is learned, but no place needs it | Four barricades close the road, and only Wind Dash breaks them |
| The hat can carry the cat down, but there is no reason to use it, because falls do not hurt | Long falls cost life, and the open hat prevents it |
| The place to save beside the Guardian looks like a bug | It is gone. The last Spirit Spring stands at the summit gate, and a new try starts with full life |

## Findings

| # | What went wrong | Found by | Cause | Fix |
|---|---|---|---|---|
| 1 | The hat stayed in the cat's hand after defending | Player report, then reproduced by the random input test | The hat was only put back on the head if the cat had already glided once in that scene | Every frame now starts with the hat on the head |
| 2 | The hat stayed open like a parachute while the map was open or the screen faded | Random input test | The gliding state was not cleared when play stopped | Gliding only counts while the game is being played |
| 3 | The cat could stay invisible while a menu or the map was open | Random input test | The hurt flicker stopped on a hidden frame | The cat is always shown when play stops |
| 4 | The cat disappeared for too long when hurt during slow motion | Random input test | The flicker followed the slowed game time | The flicker now follows real time |
| 5 | The cat hung in the air when a talk or a skill card opened during a jump | Random input test | Movement stopped completely during dialogue | The cat now lands first, and talks can only be started from the ground |
| 6 | The game could continue behind the pause menu | Code review | The end of slow motion set the game speed back to normal, even while paused | Slow motion now respects the pause menu |
| 7 | The final film could start under the pause menu right after the last hit on the boss | Random input test | The boss's fall was counted in real time, also during a pause | The fall now waits until the pause menu is closed |

Precaution, not an observed bug: the cat can no longer take damage after the boss is defeated.

Changed scripts: `CharacterMotion`, `SamuraiCatController`, `SamuraiCatGlide`, `GameFeelManager`, `GameManager`, `WarlordBossController`.

## Checks after the fixes

| Check | Result |
|---|---|
| Random input, 17 sessions, about 46 minutes in total, fixes added along the way | Findings 4, 5 and 7 appeared in this round. After the last fixes, 3 sessions (about 7 minutes) found nothing new |
| Random input with a gamepad (valley and boss, included above) | Worked with the gamepad; finding 7 came from one of these sessions |
| Shield rules against each enemy type and arrows | As designed |
| Full valley walk by a scripted bot | Reached the boss with 5 of 5 notes and no falls. Done before fixes 4, 5 and 7 |
| Final song, boss and final film in one run by a script | Completed. Done before fixes 4, 5 and 7 |
| Boss duel by a scripted bot | With the shield 2 wins of 2, without the shield 1 win of 3 |
| Windows build | Opened and ran for 25 seconds without errors |

## Not tested

- The fixed version has not been played by a person yet.
- Nobody has checked the sound and music by ear in this round.
- The boss results come from very few duels, so they are only a first hint about difficulty.

## Second round, 29 December 2026

A team member played the current version and wrote down what was wrong or unclear. Items 8 to 16 come from those notes or from the work on them, items 17 to 19 were found while checking the result, items 20 and 21 while filming the backup recording of the demo, item 22 in the last random input test, item 23 while measuring the sound, items 24 to 26 by a team member while playing the result. The causes were found by reading the code, and the fixes were checked with scripts in a copy of the project.

| # | What went wrong | Found by | Cause | Fix |
|---|---|---|---|---|
| 8 | Spirit Arc did not break the yellow echo crystals | Player | Only sword blows were passed on to crystals | The arc now breaks crystals and lights sleeping lanterns |
| 9 | The monster in Bamboo Pass was so far behind that nobody saw it | Player | It started off screen and was slower than the cat | A new monster with a new chase: it stays about 5 to 6 metres behind and catches a cat that stops |
| 10 | Some bamboo stalks hung in the air | Player | Stalks were placed without looking for ground below them | Stalks without ground are extended down, cut or removed when the scene is built |
| 11 | The music volume did not react in the settings during a pause | Player | The volume followed game time, which stands still in a pause | It follows real time. The settings page was also rebuilt with sliders |
| 12 | The boss story started late after the gate | Player | A fixed wait of several seconds before the film | The film starts right after the gate |
| 13 | Two notes of the final song needed X and B together, which is hard with one thumb | Player | The chart had chords on these two buttons | Those chords are single notes now |
| 14 | Players did not understand what the song score is for | Player | The game never said it | The song shows the share of notes played, and the result says what it changes |
| 15 | After a failed part of the song, long notes could be counted twice | Script | The counter was not reduced for long notes that were let go too early | Every note remembers whether it was counted |
| 16 | Hane, the bird who carries letters, could not be seen any more | Player asked what had happened to the bird | Hane stood inside the trunk of the Elder Sakura, which was added later | Hane stands on the pier now. A script checks that no person or item is hidden inside scenery |
| 17 | On a laptop's built-in graphics (Intel UHD, 1920x1080) the game ran at 19 to 31 frames per second | Measurement on such a card | One picture quality for all computers, and no limit on the frame rate | Three picture qualities. The game guesses the level from the graphics card and goes down by itself when it is too slow |
| 18 | Edges looked jagged on every computer | Comparison of screenshots | No edge smoothing was switched on | Smoothing on all three levels |
| 19 | An old saved journey without Wind Dash could stand behind the new barricades with no way back to learn it | Code review | The barricades are newer than the save | A barricade opens for a cat that stands behind it without the dash |
| 20 | The tip about returning arrows showed "[J]" as plain text | Filming the demo | Short messages were drawn as text only. The key pictures existed only for the line at the top | Short messages use the same line with drawn keys, so they also follow changed keys and the controller |
| 21 | The tip at the Well of Echoes still promised "a new skill waits below" after the skill was learned | Filming the demo | The tip had no condition for its end | It goes away when the bell in the caves has been rung |
| 22 | On a very slow computer the hurt cat could stay invisible for about a quarter of a second instead of blinking, in the worst case until it could be hurt again | Random input test | The cat blinks ten times a second. With 10 to 12 pictures a second, two or more dark moments could follow each other | Below 25 pictures a second no two dark pictures follow each other. Measured at 12 pictures a second: 250 ms before, 83 ms now |
| 23 | In a new game and in the short demo the valley began without any music until the first voice was heard | Measuring the sound in a trial copy that runs in the browser | The opening film fades its song out before the valley opens, and nothing told the music that the film was over | The valley tells the music so when it opens. Measured on Windows with the same steps: silence before, music from the first two seconds after, with the film skipped and with the film seen to its end |
| 24 | With a controller the cat could not walk slowly. The lightest push already gave almost half of the running speed | A team member playing with a controller | The stick was read in a narrow range: 42 % of the running speed at the first touch, all of it at about three quarters of the way | The speed follows the stick from slow steps to a run, and the legs take shorter steps at a walk. Measured with a simulated controller: 1.6 m/s at the lightest push, 3.1 at half, 9.2 at a full push |
| 25 | At the first barricade the button E opened a talk with Master Toker, who was far away, and the picture showed the roof of a house | A team member while playing | If the cat slid out of his reach while they talked, the end of the talk still gave the button back to him | The button returns only if the cat is still in reach, and whatever is far away lets go of it. Reproduced by a script before the fix, gone after it |
| 26 | The cat ran on the back of the giant koi | A team member while playing | The legs followed the speed of the fish | The cat rides on one knee, leans with the fish and leaps off at the shore |
| 27 | One bamboo stalk at the entrance of Bamboo Crown ended in the air beside the cliff | A player's report, noted by Elif Beliz Özçimen (branch `m3/valley-nocturne`), then found by a script | The support of a deck started at the height of the ground, but the cliff ends before it | The stalk goes down into the mist |
| 28 | The climbing pole on the lantern pier hung one metre above the planks | The same script, which looked under all 401 stalks and poles | The pole began above the pier and had no foot | The pole stands on the pier |
| 29 | After a failed part of the final song, notes of the old part stayed on the road and under the flute | A team member while playing | The song went back in time, but notes that already lay on the road were only hidden near their own beat | All notes are cleared before the part starts again, and the screen counts down. A script failed three times on purpose: no old note was left |
| 30 | A double jump in the low hall of the Echo Caves cost a life, and the stone spikes above seemed to be the reason | Akın Akca while playing | The spikes only decorate. The danger area of the pool one floor higher reached six metres down, through the ceiling | The area ends inside the rock. Eleven double jumps along the hall by a script: no life lost, and the pool itself still costs one |
| 31 | The cat fell through the small roofs on the sides of the Lantern Tower, which look like a floor | Akın Akca while playing | The roofs were only a picture | The cat can stand and walk on all six |
| 32 | The dragon attacked on the first deck of the Bamboo Crown | Akın Akca while playing | The deck hangs over the last raft of the chase, just inside the height where the dragon hunts | It no longer hunts on these decks. On the rafts it still does |
| 33 | Quest news and the warning before the chase were easy to miss, and the tips named J, K and L although the mouse and Shift are easier | Akın Akca while playing | Small words on a soft shadow. The first key of an action was always the one shown | Quest news has larger words and slides in from the side with light and sparks, the edges of the screen turn faintly red while the dragon hunts, and the tips name left click, right click and Shift |
| 34 | At the summit the button for the song was offered only near the first bell. Whoever walked on found no way to begin | A team member while playing | The button worked within 3.4 metres of one spot, but the stage goes on for 15 metres. After a fall it could also stay away, here and beside the lost voices | It works from the first bell to the end of the stage, and it comes back after a fall. Tried by a script at nine places |

Changes that came from the same notes: own key bindings, places that need Wind Dash, more realistic temple gates, arrows that visibly spring off the hat, new lines for Master Toker, new sounds for his scene with the ninja, a slightly easier final song. The crossing with the crystals in the Echo Caves was replaced: a fallen drum is pushed home and struck, and a lever lets down a bridge of wooden bars. The Short Demo was rebuilt because it jumped from place to place: it is now the first chapter, without jumps, and ends with a film and a page of its own.

### How the final song became easier

People who played the song for the first time said that it was hard. The team member who had played it many times had got used to it and did not notice this any more. The values changed twice on 29 December. Speed and number of notes (150) stayed the same.

| Value | 27 December | 29 December, first change | 29 December, final |
|---|---|---|---|
| Time around a note in which it counts | 0.13 seconds before or after | 0.15 | 0.165, and 0.20 in the first part |
| Time for "Perfect" | 0.055 seconds | 0.060 | 0.060 |
| Harmony lost by a missed note | 5 % of the bar | 3.8 % | 2.8 % |
| Harmony lost by a wrong hole | 1.2 % of the bar | 1.2 % | 0.8 % |
| Harmony won by a note in a streak | Always the same | Up to 1.75 times as much, after 30 notes without a miss | The same |
| Part of the notes that breaks the Guardian's armor | 85 % | 80 % | 80 % |
| Notes on X and B together | Some | None | None |

Why these values: an imagined beginner who hits about half of the notes was calculated 1500 times. With the values of 27 December the song broke three times, with the final values less than once on average. For a practised player almost nothing changes. This is a calculation with assumed numbers, not a test with people. In the game itself a script that plays like a beginner hit 91 of 150 notes, and the song was not interrupted. New players have not tried the final values yet.

The screen before the song now says in a line of its own that 80 % of the notes break the Guardian's armor. Before, this stood in small letters behind another sentence.

Help that was already there: after each break the time around a note grows by 18 %, and after the third break the song is not interrupted any more. So nobody can get stuck in it, and the Guardian can also be fought with his armor on.

### Item 33 needed two tries

First the warning stood in large red letters in the middle of the screen, and the quest news on a dark plate. Both were easy to see, but in the game they looked like foreign objects and broke the mood, so a team member had them removed the same evening. In the final version the words come in without a box, with a short shower of light, and the danger is shown by a faint red at the edges.

| Check after the changes | Result |
|---|---|
| Settings and key bindings with mouse, keyboard and gamepad, 29 checks | All passed |
| Spirit Arc against the crystals of the valley | 33 of 34 tried broke. The last try was stopped by a story scene, and one more crystal could not be reached by the script |
| Full valley walk by a scripted bot | Reached the boss with 5 of 5 notes, no falls, 4 of 4 barricades broken with the dash |
| Final song by a script | 150 of 150 notes. With about one note in five left out, 119 of 150, and the song was not interrupted |
| Random input, 2 sessions, about 5 minutes | Nothing new |
| Full valley walk with a gamepad, by a scripted bot, in two parts | Reached the boss with 5 of 5 notes and no falls |
| New crossing: push, strike, fall into the water, save and load again | As designed |
| Short Demo by a scripted bot, English and Turkish | Reached its last page; walking on, the summit and the way back to the title work. The bot needed 2:50, a new player will need longer |
| Landing place of all 14 Spirit Springs (Milestone 2 finding P1-2) | The cat stood on solid ground at all 14, nothing overlapped |
| Random input after the changes to the crossing and the demo, 2 sessions, about 5 minutes | Nothing new |
| Random input on the final version, 3 sessions, about 8 minutes: title and valley, summit song, duel | Item 22. Otherwise nothing new |
| Random input after items 22 and 23 were fixed, 2 sessions, about 4 minutes: title and valley, duel | Nothing new |
| The steps of the live demo by a script: title, first chapter up to the first climb, change to the summit, 40 seconds of the song | 1 minute 18 seconds without a pause |
| Everything that answers to E in the valley (33 things, 3 places each) after item 25 | All 99 tries answered |
| Foot of every bamboo stalk and climbing pole in the valley (401) after items 27 and 28 | None ends in the air where the player can see it. Eight feet hang out of sight, far below the road or behind the ground |
| Random input after items 25 and 26, 1 session, 100 seconds | Nothing new |
| All 13 danger areas of the valley after item 30 | No other one reaches into a place where the cat can stand |
| Random input after items 29 to 34, 6 sessions, about 8 minutes: valley, summit | Once the hurt cat was reported as hidden for more than half a second, right after a fall. The same input again and another session did not show it. Otherwise nothing new |
| Frames per second on Intel UHD graphics, 8 places | High 16 to 25 (with the new edge smoothing), Medium 30 to 47, Low 59 to 88 |

Not tested: these fixes have not been played by a person yet, and nobody has checked the new sounds by ear.

## Third round, 30 December 2026

This round came after the Milestone 3 document was finished, so the 34 findings named there do not include it. A friend of a team member tested version 1.0 and sent a list of 17 points with the places in the code. An AI assistant then read the code for every point and wrote one automated check for each point that can be tested. The same checks ran on the old and on the new code.

| # | What went wrong | Fix |
|---|---|---|
| 35 | A death or "begin again" in the first half second of a scene stopped the game for good | A request during a fade was dropped. It now waits until the fade is over |
| 36 | Leaving the summit song for the title screen, or beginning again, left the music silent | The stage now stops its song and gives the music back when it closes |
| 37 | The map did not stop time, and it opened on the koi, during a lost voice, while a skill was given and on the stage of the song | Time stands still behind the map, and it stays closed at these moments |
| 38 | A step of the song could vanish under the cat behind the menu or the map | A step that is there stays there, and 0.7 seconds longer |
| 39 | A voice of an old region could play on when three regions were crossed quickly | A theme and its four voices now always stop together. The old fault was seen in the code but did not show in 14 tries |
| 40 | Skipping the duel in the Short Demo left danger marks, dark notes and gray colors behind | The Guardian clears them before he leaves |
| 41 | In the Short Demo, after a defeat at exactly half of the Guardian's life, he could not be hurt any more | The next blow starts the second movement |
| 42 | "Return to the last Spirit Spring" on the back of the koi still ended on the far shore | The koi lets go of a cat that has left, and finishes its leap alone |
| 43 | Quest gifts used up the lessons of Master Toker: 8 cells or 10, depending on the order | Gifts and lessons are counted apart. Ten cells either way, and no lesson is sold that would add nothing |
| 44 | The card of the Wind Dash said it was free, but it costs 1 Energy | The card tells the price |
| 45 | In slow motion the raiders drew back their blows at full speed | They are now as slow as the rest of the world |
| 46 | One line at the summit portal stayed English in the Turkish version | Translated |
| 47 | In the Short Demo the cat could already move behind the black picture before the summit | It waits until the picture is there |
| 48 | On the title screen the koi leapt through the red boat | It leaps through the open water behind it |
| 49 | After a change of language the sentence on the screen stayed in the old one | It changes at once |
| 50 | A quick tap on a volume bar made a sound but changed nothing | The bar follows the tap |
| 51 | In the lessons, holding the mouse on a medal did nothing until the mouse moved | The click itself chooses the medal |
| 52 | A journey saved in an older version woke up at the old place of its spring after a fall | The place is read again when the journey is loaded |

Two points were not changed:

- **The Guardian's answer to hiding behind the hat** counts anew with every attack. This is meant so: two blows of one attack taken behind the hat bring the heavy one next.
- **The cat's position in depth** is corrected by switching its collider off for a moment. In 200 seconds of random input this never happened on the ground, so it stays as it is.

New: the game now also shows the signs of a PlayStation controller. It recognises a DualShock 4 and a DualSense by itself, and the settings have a line "Controller buttons" for the rest.

| Check | Result |
|---|---|
| The checks for items 35 to 47 and 49 to 52, on the old and on the new code | Old code: every one showed its fault except number 39. New code: all passed |
| The leap of the koi on the title screen and in the opening film, by pictures | It passes behind the red boat and falls back into the water |
| PlayStation signs with a simulated DualShock 4 and DualSense, 8 checks | All passed |
| Random input, 7 sessions, about 18 minutes: title, valley, summit, two of them with a gamepad | Nothing new |
| Final song by a script, once in full and once with notes left out | Both reached the duel and the last film |
| Duel by a script | Won, second movement included |
| Short Demo by a script, with a jump over the middle of the walk | Both ways to the end work, the saves stay untouched |
| Settings and key bindings, pause during scenes and films | All passed |

Not tested: these fixes have not been played by a person yet, and nobody has tried a real PlayStation controller.

The Short Demo was taken out of the game on 30 December 2026, after Milestone 3 was handed in. Findings 23, 40, 41 and 47 speak about the version that still had it.

The whole journey was then walked by a script again, and it stopped at the Lantern Tower:

| # | What went wrong | Cause | Fix |
|---|---|---|---|
| 53 | Every leap from the last house landed on the lowest roof of the Lantern Tower, in front of a wall, with the way in out of sight below | Since finding 31 the cat can stand on that roof | The roof over the door is gone and a lantern hangs there. All eight test leaps now end at the door. The other five roofs still carry the cat |

After this fix the script went from the shore to the summit with all five voices.
