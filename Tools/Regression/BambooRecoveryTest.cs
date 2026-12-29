// Compile with Voices.cs, VoicesHost.cs and Tools/RulesTest.cs
// using -main:Arpeggio.BambooRecoveryTest. No Unity scene required.
namespace Arpeggio {
    class BambooRecoveryTest {
        static void Main() { Voices.TestBambooRecovery(); }
    }
    public partial class Voices {
        public static void TestBambooRecovery() {
            var h = new TestHost();
            var g = new Voices(h);
            g.reset();
            g.enter(3);
            g.shrine(false);
            g.x = g.pos(7);
            g.y = g.surface(7);
            g.life = 2;
            g.Step(.01);
            Check(g.well == 7 && g.safe == 7 && g.life == 5, "activate spring");
            g.crack[8] = 1;
            g.chase = g.x;
            g.Step(.01);
            Check(g.wards == 0 && g.life == 5, "ward absorbs chase");
            Check(g.crack[8] == 0 && g.chase < g.x - 34, "restore path and chase gap");
            g.life = 1;
            g.loseFooting();
            Check(g.mode == 9, "defeat");
            h.key = "Enter";
            g.Step(.01);
            Check(g.mode == 2 && g.CurrentTile == 7 && g.ground, "retry at spring");
            h.key = "";
            for (int i = 0; i < 100; i++) g.Step(.01);
            Check(g.life == 5 && g.CurrentTile == 7 && g.crack[7] == 0, "safe first second");
            System.Console.WriteLine("PASS Bamboo spring, chase recovery and retry");
        }
    }
}
