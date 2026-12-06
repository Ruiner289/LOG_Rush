using LogRush.Original;
namespace LogRush {
    public struct BossActionSnapshot {public int serial;public bool magic1,magic2,magic3;}
    public static class BossActionRecords {
        public static BossActionSnapshot Capture(OriginalController c)=>new BossActionSnapshot{serial=c.Attack.Serial,magic1=c.Magic.Active,magic2=c.Magic2.Active,magic3=c.Magic3.Active};
        public static string AttackName(OriginalAttack a){if(a.IsUpper)return "uppercut";if(a.IsSpin)return "spin_slash";if(a.IsDive)return "dive_attack";switch(a.Kind){case AttackKind.Ground:return "basic_ground_combo";case AttackKind.Air:return "basic_air";case AttackKind.Counter:return "counter";case AttackKind.Thrust:return "thrust";case AttackKind.Dash:return "dash_attack";case AttackKind.Charge:return "charged_dash";default:return a.Kind.ToString();}}
        public static void Observe(BossPlayRecords records,BossActionSnapshot before,OriginalBattle battle){
            var c=battle.Player;
            if(before.serial!=c.Attack.Serial)records.Skill(AttackName(c.Attack));
            if(!before.magic1&&c.Magic.Active)records.Skill("magic1");
            if(!before.magic2&&c.Magic2.Active)records.Skill("magic2");
            if(!before.magic3&&c.Magic3.Active)records.Skill("magic3");
            foreach(var e in battle.Events){if(e.Kind=="bow-fire")records.BowShot();else if(e.Kind=="boost-start")records.Skill("rage");else if(e.Kind=="roll")records.Skill("roll");else if(e.Kind=="escape")records.Skill("hit_escape");}
        }
    }
}
