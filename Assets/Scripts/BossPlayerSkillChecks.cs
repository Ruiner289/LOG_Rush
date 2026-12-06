using System;using System.Collections.Generic;using System.Linq;
namespace LogRush.Original {
    public static class BossPlayerSkillChecks {
        public static ArenaReport Run(OriginalBattle w){
            var names=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);names.Add(name);};
            double critical=w.Stats.Critical;w.Stats.Critical=0;var p=w.Player;var m=p.Motor;
            Action reset=()=>{w.Reset();BossArenaLayout.Apply((FlatOriginalMap)p.Map);w.BeginBossTarget(800,.8,10000,10000);BossPlayerSkills.Apply(p);m.X=745;m.Y=367.5;m.Combat=0;w.UpdateBounds();};
            Action settle=()=>{for(int i=0;i<180;i++)w.Step(0,false,false,false);};
            Action<string> hit=name=>{check(w.Enemy.HP<10000,name+" hits actual boss body");check(w.BossTarget.X==800&&w.BossTarget.Y==400-63.380932*.8&&w.Enemy.Speed==0&&w.Enemy.JumpSpeed==0,name+" preserves boss knockback armor");};
            reset();check(m.RushLearned&&p.Recovery.EscapeTrained&&p.Cancels.AttackTrained&&p.Cancels.JumpTrained&&p.Cancels.GuardTrained,"boss loadout unlocks rush recovery and all cancel training");
            check(p.Magic.BaseLevel==3&&p.Bow.Type==5&&p.Bow.InfiniteArrows&&p.ThrustLevel==1&&p.DashLevel==1&&p.UpperLevel==1&&p.SpinLevel==1&&p.DiveLevel==1&&p.ChargeLevel==1,"boss loadout enables all implemented skill families");
            w.SP=37;w.PowerGauge=42;int arrows=p.Bow.Arrows=7;BossPlayerSkills.Apply(p,5);check(w.SP==37&&w.PowerGauge==42&&p.Bow.Arrows==arrows&&p.Bow.Type==5,"unlock profile does not refill resources or force equipment-only bonuses");
            foreach(string key in new[]{"A","S","W","Q"}){reset();w.Step(0,false,false,key=="A",false,false,key=="S",false,key=="W",key=="Q");settle();hit(key);}
            reset();m.Airborne=true;m.Frame=70;m.Y=300;w.Step(0,false,false,true);settle();hit("air A");
            reset();w.Step(0,false,true,false);w.ReceivePlayerHit(20,-3,false,2,800);for(int i=0;i<30&&!w.CounterReady;i++)w.Step(0,false,true,false);w.Step(0,false,true,true);check(p.Attack.Kind==AttackKind.Counter,"guard A starts counter with boss loadout");settle();hit("counter");
            reset();m.Rush=true;m.Frame=20;w.Step(1,false,false,true);check(p.Attack.Kind==AttackKind.Dash,"rush A starts dash attack");settle();hit("dash");
            reset();m.Rush=true;m.Frame=20;w.Step(1,false,false,false,false,false,true);check(p.Attack.Kind==AttackKind.Charge&&w.PowerGauge<100,"rush S starts charge and spends mental");settle();hit("charge");
            reset();m.X=800;m.Y=150;m.Airborne=true;m.Frame=70;w.Step(0,false,false,false,false,false,true);check(p.Attack.Kind==AttackKind.DiveWindup,"air S starts dive");settle();hit("dive");
            foreach(int type in new[]{1,2,3,4,5}){reset();BossPlayerSkills.Apply(p,type);m.X=650;for(int i=0;i<150;i++)w.Step(0,false,false,false,false,false,false,false,false,false,true);hit("bow"+type);check(p.Bow.Arrows==20&&p.Bow.InfiniteArrows,"boss bow"+type+" keeps infinite stock");}
            foreach(int magic in new[]{1,2,3}){reset();m.X=magic==3?665:550;w.Step(0,false,false,false,false,false,false,false,false,false,false,false,true);w.Step(magic==2?1:0,false,false,false,false,magic==3);check(magic==1?p.Magic.Active:magic==2?p.Magic2.Active:p.Magic3.Active,"E release selects magic"+magic);settle();hit("magic"+magic);}
            reset();for(int i=0;i<46;i++)w.Step(0,false,false,false,false,false,false,false,false,false,false,false,true);check(p.Boost.Active&&w.PowerGauge<100,"held E at full mental activates original boost");
            reset();w.ReceivePlayerHit(20,-3,false,2,double.NaN,true);w.Step(0,false,false,false);w.Step(0,true,false,false);check(p.Recovery.EscapedThisTick,"trained Space escape is available during boss combat");
            foreach(string target in new[]{"S","W","Q"}){reset();w.PowerGauge=0;for(int i=0;i<80;i++){w.Step(0,false,false,i==0);if(w.Events.Any(e=>e.Kind=="enemy-hit"))break;}check(p.Cancels.HitWindow&&w.PowerGauge>0,"boss hit opens cancel and restores mental before "+target);double before=w.SP;w.Step(0,false,false,false,false,false,target=="S",false,target=="W",target=="Q");check(p.Cancels.LinkedThisTick&&p.Cancels.LinkTarget==target&&w.SP<before,"boss hit-confirm links into "+target+" with normal stamina cost");}
            reset();w.PowerGauge=74;w.Step(0,false,false,false,false,false,false,false,false,false,false,false,true);w.Step(1,false,false,false);check(!p.Magic2.Active,"unlocking magic2 does not bypass its mental threshold");
            reset();m.DirectionPress(1);w.Step(1,false,false,false);m.DirectionRelease();w.Step(0,false,false,false);m.DirectionPress(1);w.Step(1,false,false,false);check(m.Rush,"double direction press and release enters trained rush");
            w.Stats.Critical=critical;w.Reset();BossArenaLayout.Restore((FlatOriginalMap)p.Map);
            return new ArenaReport{passed=true,assertions=names.Count,checks=names.ToArray(),scope="Shared boss loadout, all implemented player attack families against armored boss, five bows, magic1/2/3, boost, hit escape, paid hit-confirm links and normal mental thresholds. This is a model integration check, not full original-game skill completeness."};
        }
    }
}
