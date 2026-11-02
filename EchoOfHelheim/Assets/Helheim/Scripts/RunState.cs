using System;

namespace Helheim
{
    public enum BellElement { Resonance, Frost, Fire }
    // Plain C# rules: also exercised by the standalone regression tests.
    public sealed class RunState
    {
        public int Health { get; private set; } = 5;
        public int Souls { get; private set; }
        public int Keys { get; private set; }
        public int Echo { get; private set; }
        public bool FrostUnlocked { get; private set; }
        public bool FireUnlocked { get; private set; }
        public bool PortalOpen { get; private set; }
        public bool Won { get; private set; }
        public float BellReadyAt { get; private set; }
        public int Tier => Echo >= 80 ? 2 : Echo >= 40 ? 1 : 0;
        public bool Finished => Health <= 0 || Won;
        public bool Ring(float time, bool frost)
            => Ring(time, frost ? BellElement.Frost : BellElement.Resonance);
        public bool Ring(float time, BellElement element)
        {
            if (Finished || time < BellReadyAt || (element == BellElement.Frost && !FrostUnlocked) || (element == BellElement.Fire && !FireUnlocked)) return false;
            BellReadyAt = time + 4f;
            Echo = Math.Min(100, Echo + 20);
            return true;
        }
        public void CollectSoul(int count = 1) { if (!Finished) Souls += count; }
        public void CollectKey() { if (!Finished && Keys < 3) Keys++; }
        public bool UpgradeFire()
        {
            if (Finished || FireUnlocked || !FrostUnlocked || Keys < 2 || Souls < 3) return false;
            Souls -= 3; FireUnlocked = true; return true;
        }
        public bool Upgrade()
        {
            if (Finished || FrostUnlocked || Keys < 1 || Souls < 3) return false;
            Souls -= 3;
            FrostUnlocked = true;
            return true;
        }
        public void Purify() { if (!Finished) { Echo = Math.Max(0, Echo - 60); Health = Math.Min(5, Health + 2); } }
        public void Hurt() { if (!Finished) Health = Math.Max(0, Health - 1); }
        public bool OpenPortal()
        {
            if (Finished || PortalOpen || !FireUnlocked || Keys < 3) return false;
            PortalOpen = true;
            Echo = 100;
            return true;
        }
        public void Escape() { if (PortalOpen && !Finished) Won = true; }
    }
}
