using System;
namespace LogRush.Original {
    // Boss practice loadout: unlock implemented skills without changing their normal costs or equipment bonuses.
    public static class BossPlayerSkills {
        public static void Apply(OriginalController player,int bowType=5){
            player.ThrustLevel=player.DashLevel=player.UpperLevel=player.SpinLevel=player.DiveLevel=player.ChargeLevel=1;
            player.MinimumUpperUses=player.MinimumSpinUses=2;
            player.Motor.RushLearned=true;player.Recovery.EscapeTrained=true;
            player.Cancels.AttackTrained=player.Cancels.JumpTrained=player.Cancels.GuardTrained=true;
            player.Magic.BaseLevel=3;player.Bow.InfiniteArrows=true;player.Bow.Type=Math.Max(1,Math.Min(5,bowType));
        }
    }
}
