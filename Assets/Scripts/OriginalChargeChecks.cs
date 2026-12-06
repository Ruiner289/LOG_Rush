using System;using System.Collections.Generic;using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class ChargeReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class ChargeChecks {
  public static ChargeReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Charge: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;double crit=w.Stats.Critical;w.Stats.Critical=0;
   Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();p.ChargeLevel=1;p.ThrustLevel=1;m.RushLearned=true;m.X=160;m.Combat=0;};
   Action start=()=>{m.Rush=true;m.Action=true;m.Speed=8.8*m.Facing;w.Step((int)m.Facing,false,false,false,false,false,true);};
   reset();p.ChargeLevel=0;start();check(p.Attack.Kind!=AttackKind.Charge,"unlearned rush S cannot charge");
   reset();w.PowerGauge=32.99;start();check(p.Attack.Kind!=AttackKind.Charge&&p.Attack.Kind!=AttackKind.Thrust&&w.PowerGauge==32.99,"insufficient power blocks charge without falling back to thrust");
   reset();w.PowerGauge=33;w.SP=0;start();check(m.Frame==210&&p.Attack.Kind==AttackKind.Charge&&w.PowerGauge==0&&w.SP==0,"exact thirty-three power threshold works without stamina");
   check(!m.Rush&&m.Action,"charge closes rush and locks its original action");
   check(w.PlayerDisplay.Root.Named("player_dolbe")?.Definition.id==7749&&p.Attack.Frame==1,"charge uses original sixty-frame clip7749");
   reset();w.Step(1,false,false,false,false,false,true);check(p.Attack.Kind==AttackKind.Thrust,"ordinary ground S retains learned thrust");
   reset();m.Rush=true;m.Action=true;w.Step(0,false,false,false,false,false,true);check(p.Attack.Kind!=AttackKind.Charge,"charge requires held horizontal input");
   reset();start();for(int i=0;i<7;i++)w.Step(1,false,false,false);check(p.Attack.Frame==8&&m.Speed>7,"first eight frames retain rush momentum with ordinary friction");
   w.Step(1,false,false,false);check(p.Attack.Frame==9&&m.X==p.Attack.BurstX+60&&m.Speed==0,"frame nine performs ten six-pixel advances and stops horizontal speed");
   check(w.Events.Any(e=>e.Sound=="charge")&&w.Effects.Any(e=>e.Display.Root.Definition.id==1039),"frame nine emits native morph burst and original sound");
   double x=m.X;w.Step(1,false,false,false);check(p.Attack.Frame==10&&m.X==x+60,"frame ten repeats the bounded sixty-pixel advance");
   w.Step(1,false,false,false);check(p.Attack.Frame==11&&Math.Abs(m.Speed-4.8)<1e-8&&w.Events.Any(e=>e.Sound=="charge-stab"),"frame eleven restores speed five and original thrust sound");
   for(int i=0;i<49;i++)w.Step(1,false,false,false);check(!p.Attack.Active&&!m.Action&&p.Attack.Frame==60,"frame sixty backsteps and releases action");
   reset();m.Facing=-1;start();for(int i=0;i<9;i++)w.Step(-1,false,false,false);check(m.X<160&&p.Attack.Frame==10,"left charge mirrors source advances");
   reset();m.X=750;start();for(int i=0;i<9;i++)w.Step(1,false,false,false);check(m.X<785&&p.Attack.Frame==10,"charge advances stop at original wall point probes");
   reset();p.Cancels.JumpReady=true;start();w.Step(1,true,false,false);check(m.Frame==60&&!p.Attack.Active,"source carried rush jump permission can cancel charge preparation");
   reset();start();w.Step(1,false,false,false);double hp=w.HP,sp=w.SP;w.PowerGauge=0;w.ReceivePlayerHit(20,-3,false,2,m.X-30);double dmg=OriginalStats.IncomingDamage(20,w.Stats.Defense);check(w.HP==hp&&w.SP<sp&&p.Attack.Active,"early charge guard blocks rear damage while preserving attack");
   check(Math.Abs(w.PowerGauge-Math.Min(33,dmg/2))<1e-8,"charge guard restores original half-damage power amount");
   reset();start();for(int i=0;i<13;i++)w.Step(1,false,false,false);hp=w.HP;w.ReceivePlayerHit(20,-3);check(w.HP<hp&&!p.Attack.Active,"charge guard closes after source child frame twelve");
   reset();w.PowerGauge=0;w.ReceivePlayerHit(20,-3);check(Math.Abs(w.PowerGauge-Math.Min(33,dmg/4))<1e-8,"ordinary incoming hit restores original quarter-damage power");
   reset();w.PowerGauge=0;w.Step(0,false,true,false);w.ReceivePlayerHit(20,-3,false,2,m.X+30);check(Math.Abs(w.PowerGauge-Math.Min(33,dmg/3))<1e-8,"ordinary front guard restores original third-damage power");
   reset();w.PowerGauge=99;w.ReceivePlayerHit(999,-3);check(w.PowerGauge<=100,"incoming power gain uses source hundred-point cap");
   reset();w.PowerGauge=50;w.ReceivePlayerHit(9999,-3,true,3,double.NaN,true);check(w.PlayerDead&&w.PowerGauge==0,"fatal damage clears the power gauge");
   reset();w.PowerGauge=17;w.BeginArena(new double[0]);check(w.PowerGauge==17,"arena transition retains accumulated power");
   reset();w.SpawnGroup(new[]{365.0});w.Enemy.HP=w.Enemy.MaxHP=1000;w.Enemy.State=20;w.Enemy.Recover=-1;w.EnemyDisplay.SetState(20);int hits=0;start();for(int i=0;i<25;i++){w.Step(1,false,false,false);hits+=w.Events.Count(e=>e.Kind=="enemy-hit");}check(hits==1,"native frame-eleven charge volume hits its target exactly once");
   double raw=w.Stats.Attack*(3+p.ChargeLevel+w.Weapon._dolbe)*(w.Weapon._hitef=="hit2"?.75:1);check(Math.Abs(w.Enemy.HP-(1000-OriginalStats.IncomingDamage(raw,20)))<1e-8,"charge uses source attack and total skill-level damage");
   check(!p.DashContactPending&&!m.DashRecoil,"charge does not inherit dash attack self recoil");
   reset();start();w.Reset();check(!p.Attack.Active&&w.PowerGauge==100,"reset clears charge and restores prototype starting power");
   w.Stats.Critical=crit;p.ChargeLevel=0;m.RushLearned=false;w.Reset();w.ClearEnemies();return new ChargeReport{passed=true,assertions=n,checks=names.ToArray(),scope="Default learned directional rush S, power cost/gains, original motion and native strike, early charge guard, source carried jump permission, wall probes, equipment damage factor, arena carry and reset. Boost/cheat/status/underwater/object interactions, full Flash scheduling and pixel parity remain outside this slice."};
  }
 }
}
