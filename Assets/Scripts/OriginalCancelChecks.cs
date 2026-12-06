using System;
using System.Collections.Generic;
using System.Linq;

namespace LogRush.Original {
    [Serializable] public sealed class CancelReport {public bool passed;public int assertions;public string[] checks;public string scope;}
    public static class CancelChecks {
        public static CancelReport Run(OriginalBattle w){
            int count=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{count++;if(!ok)throw new InvalidOperationException("Cancel: "+name);names.Add(name);};
            var p=w.Player;var m=p.Motor;var c=p.Cancels;double crit=w.Stats.Critical;w.Stats.Critical=0;
            Action reset=()=>{w.Reset();w.ClearEnemies();c.ClearTraining();p.ThrustLevel=1;p.WeaponAttackSpeed=w.Weapon._as;p.Recovery.EscapeTrained=false;w.EnemyPassive=true;};
            Action<int,bool> window=(target,trained)=>{reset();c.JumpTrained=c.GuardTrained=trained;for(int i=0;i<600;i++){bool a=i==0||p.Attack.ComboWindow&&p.Attack.Frame<target;w.Step(0,false,false,a);if(p.Attack.Active&&p.Attack.Frame==target){w.Step(0,false,false,false);return;}}throw new InvalidOperationException("window unreachable "+target);};
            foreach(int frame in new[]{5,9,14,22}){
                window(frame,true);check(c.JumpReady&&c.GuardReady,"source permissions are latched at basic frame "+frame);double sp=w.SP;m.Speed=3;w.Step(0,true,false,false);
                check(m.Frame==60&&!p.Attack.Active&&m.OldSpeed==3&&w.SP==sp,"trained jump cancel enters preparation with momentum and no charge at "+frame);
                window(frame,true);w.SP=40;w.Step(0,false,true,false);check(m.Frame==40&&!p.Attack.Active&&Math.Abs(w.SP-(40-(15-p.WeaponAttackSpeed)))<1e-8,"trained guard cancel uses raw weapon speed cost at "+frame);
            }
            window(5,false);w.Step(0,true,true,false);check(m.Frame==80&&p.Attack.Active,"untrained attack window cannot jump or guard cancel");
            window(5,true);c.JumpReady=false;w.Step(0,true,true,false);check(m.Frame==80&&!c.GuardedThisTick,"held Space suppresses guard cancel even when its own jump is denied");
            window(5,true);double cost=15-p.WeaponAttackSpeed;w.SP=cost;w.Step(0,false,true,false);check(m.Frame==40&&w.SP==0,"guard cancel accepts exact resource threshold");
            window(5,true);w.SP=cost-.0001;w.Step(0,false,true,false);check(m.Frame==80&&!c.GuardedThisTick,"guard cancel checks before later general regeneration");
            window(5,true);p.WeaponAttackSpeed=5;w.SP=30;w.Step(0,false,true,false);check(w.SP==20,"weapon base AS rather than boosted attack speed controls cancel cost");
            window(5,true);p.WeaponAttackSpeed=15;w.SP=0;w.Step(0,false,true,false);check(m.Frame==40&&w.SP==0,"authored zero guard-cancel cost is preserved");
            reset();c.GuardTrained=true;p.Recovery.Hit(true,false,-3,2,false);w.Step(0,false,false,false);check(c.GuardReady,"hit2 late phase opens trained guard permission");w.Step(0,false,true,false);check(m.Frame==40&&!p.Recovery.Active,"trained guard cancel interrupts ground hit2 recovery");
            reset();c.GuardTrained=true;w.ReceivePlayerHit(20,-3,true,5,double.NaN,true);for(int i=0;i<160&&p.Recovery.Phase!=RecoveryPhase.Down;i++)w.Step(0,false,false,false);check(c.GuardReady,"nug permission survives into its landing tick");w.Step(0,false,true,false);check(m.Frame==40&&!p.Recovery.Active,"trained landing guard cancel can precede ordinary down jump permission");
            c.AttackTrained=true;c.ConfirmHit();for(int i=0;i<17;i++)c.BeginTick(80);check(c.HitWindow&&c.HitAge==17,"confirmed-hit window survives tick 17");c.BeginTick(80);check(!c.HitWindow,"confirmed-hit window closes at tick 18");
            c.ConfirmHit();c.AttackTrained=false;c.BeginTick(80);check(!c.HitWindow,"untrained confirmed-hit permission closes before next input");
            c.AttackTrained=true;c.ConfirmHit();c.BeginTick(230);check(!c.HitWindow,"source special-state range suppresses hit cancel");
            Action hit=()=>{w.SpawnGroup(new[]{245.0});w.Enemy.State=20;w.Enemy.Recover=-1;w.EnemyDisplay.SetState(20);for(int i=0;i<30;i++){w.Step(0,false,false,i==0);if(w.Events.Any(e=>e.Kind=="enemy-hit"))return;}throw new InvalidOperationException("fixture did not hit");};
            reset();c.AttackTrained=true;hit();check(c.HitWindow&&c.HitAge==0,"actual native sword collision confirms the hit window");w.Step(0,false,false,false,false,false,true);check(m.Frame==140&&p.Attack.Kind==AttackKind.Thrust&&c.LinkedThisTick&&!c.HitWindow,"trained confirmed hit links into real S thrust and consumes permission");
            reset();hit();w.Step(0,false,false,false,false,false,true);check(m.Frame==80&&p.Attack.Kind==AttackKind.Ground,"untrained actual hit does not bypass the action lock");
            reset();c.AttackTrained=true;w.Step(0,false,false,true);w.Step(0,false,false,false,false,false,true);check(m.Frame==80&&!c.HitWindow,"a whiff never opens an S-link window");
            reset();p.ThrustLevel=0;w.Step(0,false,false,false,false,false,true);check(m.Frame!=140&&w.SP==w.Stats.MaxSP,"unlearned thrust neither starts nor charges");
            reset();m.Airborne=true;m.Y=250;m.Frame=70;w.Step(0,false,false,false,false,false,true);check(m.Frame==70&&p.Attack.Kind!=AttackKind.Thrust,"ground thrust cannot start in the air");
            reset();w.SP=5;m.Combat=0;w.Step(0,false,false,false,false,false,true);check(m.Frame!=140&&w.SP>=5,"failed S purchase does not spend resource");
            reset();w.SP=50;w.Step(0,false,false,false,false,false,true);check(m.Frame==140&&w.SP==50+w.Stats.MaxSP/200-(20-p.WeaponAttackSpeed)&&p.Attack.Frame==1,"idle S starts native thrust and pays its source cost once");
            for(int i=0;i<150&&p.Attack.Active;i++)w.Step(0,false,false,false);check(!p.Attack.Active&&!m.Action&&m.X==210,"thrust completes its source forward moves and signed backsteps");
            reset();w.SpawnGroup(new[]{245.0});w.Enemy.State=20;w.Enemy.Recover=-1;w.EnemyDisplay.SetState(20);int hits=0;double damage=0;string sound=null;
            for(int i=0;i<100;i++){w.Step(0,false,false,false,false,false,i==0);foreach(var e in w.Events.Where(e=>e.Kind=="enemy-hit")){hits++;damage=e.Damage;sound=e.Sound;}}
            check(hits==1&&Math.Abs(damage-OriginalStats.IncomingDamage(OriginalStats.ThrustDamage(w.Stats.Attack,1+w.Weapon._jjirgi),20))<1e-8&&sound=="cut3","thrust frame four hits once with source damage and cut3 sound");
            foreach(int frame in new[]{8,9}){reset();w.Step(0,false,false,false,false,false,true);for(int i=0;i<150&&p.Attack.Frame!=frame;i++)w.Step(0,false,false,false);w.Step(0,false,false,false,false,false,false,true);check(p.Attack.Kind==AttackKind.Ground&&p.Attack.Frame==16&&m.Frame==80,"held A at thrust frame "+frame+" links to fourth strike without requiring a fresh press");}
            var latch=new OriginalActionLatch();bool a,s;latch.Take(true,true,out a,out s);check(a&&!s,"shared A/S latch gives A source-order priority");latch.Take(false,true,out a,out s);check(!a&&!s,"holding another action cannot bypass the shared latch");latch.Release();latch.Take(false,true,out a,out s);check(!a&&s,"release reopens the shared action latch");
            window(5,true);p.Reset();check(!c.JumpReady&&!c.GuardReady&&!c.HitWindow,"reset clears cancel permissions and hit timers");
            w.Stats.Critical=crit;w.EnemyPassive=false;c.ClearTraining();p.ThrustLevel=0;p.WeaponAttackSpeed=w.Weapon._as;w.Reset();
            return new CancelReport{passed=true,assertions=count,checks=names.ToArray(),scope="Default basic-attack CJ/CG windows, confirmed-hit CA clock, raw-weapon-speed costs, ground recovery guard cancellation, basic thrust and fourth-strike link. Shared A/S latch only. Does not claim other weapon skills, rw6 range mutation, afterimage blur, full input event ordering or complete Flash runtime parity."};
        }
    }
}
