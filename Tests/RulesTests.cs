using System;
using Helheim;

static class RulesTests
{
    static int count;
    static void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL: " + name); count++; Console.WriteLine("PASS: " + name); }
    static void Main()
    {
        var s = new RunState();
        Check(!s.Ring(0, true), "Locked frost cannot ring or spend cooldown");
        Check(s.Ring(0, false) && s.Echo == 20, "Resonance adds echo");
        Check(!s.Ring(3.99f, false) && s.Echo == 20, "Cooldown prevents duplicate echo");
        Check(s.Ring(4, false) && s.Tier == 1, "Alert boundary at 40");
        Check(!s.Upgrade(), "Upgrade requires both resources");
        s.CollectKey(); Check(!s.Upgrade(), "Key alone cannot upgrade");
        s.CollectSoul(3); Check(s.Upgrade() && s.Souls == 0 && s.Keys == 1, "Upgrade consumes souls but retains progress key");
        Check(!s.Upgrade(), "Upgrade cannot charge twice");
        Check(!s.Ring(5, true), "Switching bell does not bypass shared cooldown");
        Check(s.Ring(8, true), "Unlocked frost can ring");
        s.Ring(12, true); Check(s.Tier == 2, "Danger begins at 80");
        s.Ring(16, true); Check(s.Ring(20, true) && s.Echo == 100, "At echo cap required puzzles remain possible");
        s.Hurt(); s.Hurt(); s.Purify(); Check(s.Echo == 40 && s.Health == 5, "Purification reduces echo and restores health");
        Check(!s.OpenPortal(), "One shard cannot open final gate");
        s.CollectKey(); Check(!s.OpenPortal(), "Two shards cannot skip fire puzzle");
        Check(!s.Ring(30, BellElement.Fire), "Locked fire cannot ring");
        Check(!s.UpgradeFire(), "Fire upgrade requires souls");
        s.CollectSoul(3); Check(s.UpgradeFire() && s.Souls == 0, "Second upgrade spends three souls");
        Check(!s.UpgradeFire(), "Second upgrade cannot charge twice");
        Check(s.Ring(30, BellElement.Fire) && !s.Ring(31, true), "Fire shares frost cooldown");
        s.CollectKey(); Check(s.OpenPortal() && s.Echo == 100, "Three shards and fire open gate");
        s.Escape(); Check(s.Won && s.Finished, "Portal passage wins");
        Check(!s.Ring(100, false), "No actions after victory");
        var dead = new RunState(); for (int i = 0; i < 8; i++) dead.Hurt();
        Check(dead.Health == 0 && dead.Finished, "Death clamps health");
        dead.Purify(); Check(dead.Health == 0, "Cannot revive via shrine after death");
        var fresh = new RunState(); Check(fresh.Health == 5 && fresh.Echo == 0 && fresh.Keys == 0 && fresh.Souls == 0 && !fresh.FireUnlocked && !fresh.FrostUnlocked && !fresh.PortalOpen && !fresh.Won && fresh.BellReadyAt == 0, "Restart has clean progression");
        Console.WriteLine($"{count} rule checks passed.");
    }
}
