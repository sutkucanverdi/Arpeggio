# Bamboo and Harmony review

## Floating bamboo — open visual report

A player reported a suspended bamboo stalk. The exact location is unknown.
No screenshot of the stalk or live reproduction is available yet. A visible gap
could make background scenery look like a climbable pole.

Review target: [integrated game, 8e21757](https://github.com/sutkucanverdi/Arpeggio/tree/8e21757359d7c3ccd9c6a09bce5e31302c2375e1/Assets/Editor).
The prototype on this branch uses a different map.

1. Walk through Bamboo Pass in both directions. Record the nearest landmark and capture the whole frame if a stalk appears detached.
2. Check Bamboo Crown near the wind column on the way to Sol. In ValleyHeights.BuildCrown the 16 decorative clumps start at x=657 with spacing 2.7. Inspect the separate deck supports at x=670.2 and 675.6 as well. These are search locations, not confirmed defects.
3. Compare the same view from the ground and the first deck. Record whether the gap follows the camera. At the same position compare low and high graphics quality.
4. If visible in the editor, identify the mesh and record its world position. ValleyUntangle.RootBamboo checks direct children named Bamboo and ValleyMeshes.Bamboo extends selected roots by four local units. Check whether the affected mesh passes that filter and whether the supporting surface is visible in the gameplay camera.
5. Acceptance: stalk bases meet visible terrain or disappear behind scenery throughout the climb. Traversable poles and deck edges remain readable. Recheck the route to Sol without rebuilding the scene.

## Prototype checks run with Mono

The following tests exercise the 48-note prototype at 51e53fb using the existing TestHost. They do not render Unity or verify audio playback.

| Check | Result |
| --- | --- |
| Bamboo spring at tile 7, ward use, collapsing path reset and retry after defeat | Passed |
| Harmony inputs 234 ms and 236 ms either side of the beat, wrong key, timeout and recovery on the third note | Passed |
| Existing RulesTest suite including 1,000 deck trials and 49 score totals | Passed |

Run from the repository root with Mono installed. Output stays in a temporary directory.

```sh
set -e
out=$(mktemp -d)
for t in Voices BambooRecoveryTest HarmonyTimingTest; do
  mcs -main:Arpeggio.$t -out:"$out/$t.exe" Assets/Scripts/Core/Voices.cs Assets/Scripts/Core/VoicesHost.cs Tools/RulesTest.cs Tools/Regression/*.cs
  mono "$out/$t.exe"
done
```

Review and test code prepared with OpenAI Codex assistance.
