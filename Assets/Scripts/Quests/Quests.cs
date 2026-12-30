using System;
using System.Collections.Generic;

namespace Arpeggio
{
    /// <summary>One request from the people of the valley.</summary>
    public class Quest
    {
        public string id, title, giver, story, goal; // goal: "{0}/{1}" shows progress
        public int count;
        public string signal;       // what moves it forward
        public int echoes;
        public string bonus;        // counter raised as extra reward
        public string bonusText;
    }

    /// <summary>All side quests, what moves them, and what they pay. State lives in ArpeggioSession, so it is saved with everything else.</summary>
    public static class Quests
    {
        public static readonly Quest[] All =
        {
            new Quest { id = "first_note", title = "The First Note", giver = "Master Toker", count = 1, signal = "do_played", echoes = 40,
                story = "Your master's flute still holds one voice. Play *Do* at the shore and see who remembers it.", goal = "Play Do at the water's edge" },
            new Quest { id = "lanterns", title = "Lanterns for the Lake", giver = "Ponta", count = 4, signal = "lantern", echoes = 90, bonus = "up_energy", bonusText = "+1 Energy",
                story = "Four of Ponta's lanterns went dark when the flute was stolen. Each one listens for a clear strike.", goal = "Lanterns lit  {0}/{1}" },
            new Quest { id = "letters", title = "Letters Without Songs", giver = "Hane", count = 5, signal = "letter", echoes = 150, bonus = "up_life", bonusText = "+1 Life",
                story = "Hane dropped five song letters in the storm. Somebody is still waiting for every one of them.", goal = "Letters found  {0}/{1}" },
            new Quest { id = "raiders", title = "Too Loud, Too Quiet", giver = "Master Toker", count = 8, signal = "raider", echoes = 120, bonus = "up_edge", bonusText = "Sharper Edge",
                story = "The raiders strike whatever makes a sound. Teach eight of them to listen.", goal = "Raiders defeated  {0}/{1}" },
            new Quest { id = "melody", title = "The Broken Chord", giver = "Old Kame", count = 3, signal = "melody", echoes = 140, bonus = "up_energy", bonusText = "+1 Energy",
                story = "The singing stones remember one melody. Listen first, then answer them.", goal = "Verses answered  {0}/{1}" },
            new Quest { id = "drum_run", title = "Faster Than Silence", giver = "Gama", count = 1, signal = "drum_run", echoes = 130, bonus = "up_wind", bonusText = "Quick Wind",
                story = "Gama says nobody has crossed the second run of rafts without falling. Nobody he has met, anyway.", goal = "Cross the second run without falling" },
            new Quest { id = "strings", title = "Five Golden Strings", giver = "The Valley", count = 5, signal = "string", echoes = 200, bonus = "up_life", bonusText = "+1 Life",
                story = "The great koto lost its strings. One hides in every place a cat has to climb or dive for.", goal = "Strings found  {0}/{1}" },
            new Quest { id = "kittens", title = "Lullaby, Backwards", giver = "Mama Koto", count = 3, signal = "kitten", echoes = 120, bonus = "up_life", bonusText = "+1 Life",
                story = "Three kittens have slept since the harp was stolen. Mama Koto has forgotten how to sing them awake.", goal = "Kittens awake  {0}/{1}" },
        };

        /// <summary>Raised when a quest starts, moves or ends. The text is ready to show.</summary>
        public static event Action<Quest, string> OnChanged;

        public static Quest Find(string id) => Array.Find(All, q => q.id == id);
        public static bool IsActive(string id) => ArpeggioSession.HasFlag("q_on_" + id) && !IsDone(id);
        public static bool IsDone(string id) => ArpeggioSession.HasFlag("q_done_" + id);
        public static int Progress(Quest q) => Math.Min(q.count, ArpeggioSession.Count("q_" + q.id));
        public static string GoalText(Quest q) => string.Format(q.goal, Progress(q), q.count);

        public static void Start(string id)
        {
            var q = Find(id);
            if (q == null || ArpeggioSession.HasFlag("q_on_" + id)) return;
            ArpeggioSession.SetFlag("q_on_" + id);
            // Things done before anyone asked still count.
            if (Progress(q) >= q.count) Finish(q); else OnChanged?.Invoke(q, "New quest");
        }

        public static void Signal(string signal, int amount = 1)
        {
            foreach (var q in All)
            {
                if (q.signal != signal || IsDone(q.id)) continue;
                bool on = IsActive(q.id);
                if (!on && (signal == "raider" || signal == "drum_run")) continue; // these only count once accepted
                ArpeggioSession.Add("q_" + q.id, amount);
                if (!on) continue;
                if (Progress(q) >= q.count) Finish(q); else OnChanged?.Invoke(q, GoalText(q));
            }
        }

        private static void Finish(Quest q)
        {
            ArpeggioSession.SetFlag("q_done_" + q.id);
            ArpeggioSession.AddEchoes(q.echoes);
            if (!string.IsNullOrEmpty(q.bonus)) ArpeggioSession.Add(q.bonus, 1);
            ArpeggioMusicManager.Instance?.PlayGateUnseal();
            GameManager.Instance?.Player?.RefreshLimits(true);
            OnChanged?.Invoke(q, "Quest complete");
        }

        /// <summary>How often finished quests have raised a counter. The same counter also holds what the master taught.</summary>
        public static int Given(string bonus) { int n = 0; foreach (var q in All) if (q.bonus == bonus && IsDone(q.id)) n++; return n; }

        public static int DoneCount() { int n = 0; foreach (var q in All) if (IsDone(q.id)) n++; return n; }

        public static List<Quest> Known()
        {
            var l = new List<Quest>();
            foreach (var q in All) if (IsActive(q.id)) l.Add(q);
            foreach (var q in All) if (IsDone(q.id)) l.Add(q);
            return l;
        }

        /// <summary>The road itself, told as the next thing to do.</summary>
        public static (string title, string goal, string story) Main()
        {
            string story = "The Guardian of Silence stole a voice from each of four towns. Bring them home, then play the lullaby at the summit.";
            if (ArpeggioSession.HasFlag(ArpeggioSession.FinishedFlag)) return ("The Song the Valley Remembers", "The valley is yours. Look for what you missed, or meet the Guardian again at the *summit*", "Five voices came home and the Guardian laid down his silence. People still have wishes, and the letters and golden strings still hide.");
            bool N(NoteId n) => ArpeggioSession.NotesInSack[(int)n];
            if (!ArpeggioSession.HasFlag(DoStoneBridge.Flag)) return ("The Song the Valley Forgot", "Cross the water with *Do*", story);
            if (!N(NoteId.Re)) return ("The Song the Valley Forgot", "Find *Re*, the flute, beyond the Koi Lanterns", story);
            if (!N(NoteId.Mi)) return ("The Song the Valley Forgot", "Find *Mi*, the viola, in the Waterfall Temple", story);
            if (!N(NoteId.Sol)) return ("The Song the Valley Forgot", "Find *Sol*, the strings, past the Bamboo Pass", story);
            if (!N(NoteId.La)) return ("The Song the Valley Forgot", "Wake the kittens and free *La*, the harp", story);
            return ("The Song the Valley Forgot", "Climb to the gate and play the lullaby", story);
        }
    }

    /// <summary>Techniques the master teaches for echoes.</summary>
    public class Technique
    {
        public string id, name, effect;
        public int[] cost;
        public Func<UnityEngine.Sprite> icon;
        public int most; // 0 = no limit. No lesson is sold that would change nothing any more
        /// <summary>What the master has taught, without the gifts of the valley: whoever helps first can still learn everything afterwards.</summary>
        public int Level => Math.Max(0, ArpeggioSession.Count(id) - Quests.Given(id));
        public bool Maxed => Level >= cost.Length || most > 0 && ArpeggioSession.Count(id) >= most;
        public int NextCost => Maxed ? 0 : cost[Level];

        public static readonly Technique[] All =
        {
            new Technique { id = "up_life", name = "Fuller Heart", effect = "One more Life cell", cost = new[] { 100, 200, 320 }, most = 5, icon = () => ProceduralUiIcons.HeartGlyph },
            new Technique { id = "up_energy", name = "Deeper Breath", effect = "One more Energy cell", cost = new[] { 100, 200, 320 }, most = 5, icon = () => ProceduralUiIcons.CrystalGlyph },
            new Technique { id = "up_edge", name = "Sharper Edge", effect = "The third strike of a combo hits harder", cost = new[] { 150, 260 }, icon = () => ProceduralUiIcons.SlashGlyph },
            new Technique { id = "up_arc", name = "Long Echo", effect = "Spirit Arc deals more damage", cost = new[] { 150, 240 }, icon = () => ProceduralUiIcons.ArcGlyph },
            new Technique { id = "up_wind", name = "Quick Wind", effect = "Wind Dash returns sooner", cost = new[] { 120, 200 }, icon = () => ProceduralUiIcons.DashGlyph },
            new Technique { id = "up_step", name = "Third Step", effect = "Jump once more in the air", cost = new[] { 300 }, icon = () => ProceduralUiIcons.StepGlyph },
            new Technique { id = "up_ear", name = "Keen Ear", effect = "Raiders leave more echoes", cost = new[] { 110, 180 }, icon = () => ProceduralUiIcons.EarGlyph },
        };
    }
}
