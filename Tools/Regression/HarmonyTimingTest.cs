// Standalone prototype test. Compile with Voices.cs, VoicesHost.cs and
// Tools/RulesTest.cs using -main:Arpeggio.HarmonyTimingTest
namespace Arpeggio {
    class HarmonyTimingTest {
        static void Main() { Voices.TestTiming(); }
    }
    public partial class Voices {
        public static void TestTiming() {
            var h = new TestHost();
            var g = new Voices(h);
            foreach (double offset in new[] { -.236, -.234, .234, .236 }) {
                g.rhythm();
                h.time = 4.5 + offset;
                h.key = g.keys[g.note(0)];
                g.Step(.01);
                Check(g.hits == (System.Math.Abs(offset) < .235 ? 1 : 0), "window " + offset);
                Check(g.index == (offset < -.235 ? 0 : 1), "consumption " + offset);
            }
            g.rhythm();
            h.time = 4.5;
            h.key = g.keys[(g.note(0) + 1) % 5];
            g.Step(.01);
            Check(g.hits == 0 && g.index == 1, "wrong key");
            h.key = "";
            h.time = 5.50;
            g.Step(.01);
            Check(g.hits == 0 && g.index == 2, "missed second note");
            h.key = g.keys[g.note(2)];
            h.time = 6.0;
            g.Step(.01);
            Check(g.hits == 1 && g.index == 3 && g.mode == 5, "recover on beat three");
            System.Console.WriteLine("PASS Harmony timing, missed notes and recovery");
        }
    }
}
