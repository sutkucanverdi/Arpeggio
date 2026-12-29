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

Changes that came from the same notes: own key bindings, places that need Wind Dash, more realistic temple gates, arrows that visibly spring off the hat, new lines for Master Toker, new sounds for his scene with the ninja, a slightly easier final song. The crossing with the crystals in the Echo Caves was replaced: a fallen drum is pushed home and struck, and a lever lets down a bridge of wooden bars. The Short Demo was rebuilt because it jumped from place to place: it is now the first chapter, without jumps, and ends with a film and a page of its own.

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
| Frames per second on Intel UHD graphics, 8 places | High 16 to 25 (with the new edge smoothing), Medium 30 to 47, Low 59 to 88 |

Not tested: these fixes have not been played by a person yet, and nobody has checked the new sounds by ear.
