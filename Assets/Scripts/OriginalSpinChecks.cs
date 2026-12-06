using System;using System.Collections.Generic;using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class SpinReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class SpinChecks {
  public static SpinReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Spin: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;double crit=w.Stats.Critical;w.Stats.Critical=0;
   Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();p.SpinLevel=1;p.SpinWeaponBonus=0;p.ExtraUpperUse=false;p.WeaponAttackSpeed=10;m.Combat=0;};
   Action<bool> step=q=>w.Step(0,false,false,false,false,false,false,false,false,q);
   Action loop=()=>{for(int i=0;i<100&&p.Attack.Kind!=AttackKind.SpinLoop;i++)step(i==0);if(p.Attack.Kind!=AttackKind.SpinLoop)throw new InvalidOperationException("loop unreachable");};
   reset();p.SpinLevel=0;step(true);check(!p.Attack.Active&&w.SP==w.Stats.MaxSP,"unlearned Q does not start or charge");
   reset();w.SP=7.99;step(true);check(!p.Attack.Active,"ground Q rejects insufficient pre-regen stamina");
   reset();w.SP=8;step(true);check(m.Frame==170&&p.Attack.Kind==AttackKind.SpinGround&&w.SP==0,"ground Q accepts exact eight-point threshold");
   check(w.PlayerDisplay.Root.Children.Values.Any(x=>x.Child!=null&&x.Child.Definition.id==7725&&x.Child.Frame==1),"ground preparation uses original unnamed clip7725");
   check(p.SpinUses==0,"floor contact restores ground opener quota");
   reset();p.WeaponAttackSpeed=8;w.SP=10;step(true);check(p.Attack.Active&&w.SP==0,"entry cost uses raw weapon speed");
   reset();for(int i=0;i<8;i++)step(i==0);check(p.Attack.Frame==8&&m.Airborne&&m.JumpSpeed==4&&Math.Abs(m.Speed-4.8)<1e-8,"ground frame8 launches with source speed five and vertical four");
   check(w.Events.Any(e=>e.Sound=="step"),"ground launch emits original footstep sound");
   step(false);check(p.Attack.Kind==AttackKind.SpinWait&&p.Attack.SpinDelay==17,"ground launch enters its eighteen-tick aerial preparation");
   reset();m.Airborne=true;m.Frame=70;m.Y=220;w.SP=15;step(true);check(p.Attack.Kind==AttackKind.SpinWait&&p.Attack.SpinDelay==4&&w.SP==0&&p.SpinUses==1,"air Q spends fifteen and starts its five-tick preparation");
   for(int i=0;i<4;i++)step(false);check(p.Attack.Kind==AttackKind.SpinLoop&&p.Attack.Frame==1&&m.SpinFreeze,"air preparation enters the real spin loop");
   step(false);check(m.JumpSpeed==0&&w.PlayerDisplay.Root.Named("jumped")?.Named("bingle")?.Definition.id==7574,"spin holds vertical speed and uses native clip7574");
   check(w.Events.Any(e=>e.Kind=="spin-swing"),"rotation starts its weapon-dependent sound event");
   int initialUses=p.SpinUses;for(int i=0;i<150&&p.Attack.Active;i++)step(false);check(p.Attack.SpinCycles==3&&!m.AirAction&&!m.SpinFreeze,"third revolution releases skill and suspended gravity");
   double sp=w.SP;step(true);check(!p.Attack.Active&&p.SpinUses==initialUses&&w.SP>=sp,"level-one air quota blocks a further Q before landing");
   for(int i=0;i<160&&m.Airborne;i++)step(false);check(!m.Airborne&&p.SpinUses==0,"landing restores spin air-use count");
   reset();p.SpinLevel=6;check(p.SpinLimit==1,"below total level seven allows one airborne use");p.SpinWeaponBonus=1;check(p.SpinLimit==2,"weapon bonus reaching seven grants second use");p.ExtraUpperUse=true;check(p.SpinLimit==3,"item9 grants another air use");
   reset();m.Airborne=true;m.Frame=70;m.Y=220;m.AirAction=true;step(true);check(!p.Attack.Active,"existing air-action lock blocks Q");
   reset();w.Step(0,false,false,true);step(true);check(p.Attack.Kind==AttackKind.Ground,"unconfirmed ground attack cannot be canceled into Q");
   reset();p.Cancels.AttackTrained=true;w.Step(0,false,false,true);p.Cancels.ConfirmHit();step(true);check(p.Attack.Kind==AttackKind.SpinGround&&!p.Cancels.HitWindow,"confirmed trained ground hit can link into Q");
   reset();m.Facing=-1;for(int i=0;i<8;i++)step(i==0);check(m.Speed<0&&m.Frame==170,"left preparation mirrors the launch");
   reset();loop();w.ReceivePlayerHit(20,-3,true,5,double.NaN,true);check(!m.SpinFreeze&&!p.Attack.Active&&p.Recovery.Active,"incoming hit clears spin freeze through recovery");
   reset();m.Airborne=true;m.Y=200;m.Frame=70;p.Attack.StartSpin(m);p.Attack.Kind=AttackKind.SpinLoop;p.Attack.Frame=1;m.SpinFreeze=true;w.SpawnGroup(new[]{235.0});w.Enemy.Y=200;w.Enemy.Airborne=true;w.Enemy.State=20;w.Enemy.Recover=-1;w.Enemy.HP=w.Enemy.MaxHP=1000;w.EnemyDisplay.SetState(20);int hits=0,sounds=0;for(int i=0;i<80&&p.Attack.Active;i++){step(false);hits+=w.Events.Count(e=>e.Kind=="enemy-hit");sounds+=w.Events.Count(e=>e.Kind=="spin-swing");}
   check(hits>=1&&hits<=3,"native hit volume connects no more than once in each revolution");
   check(sounds==3,"three revolutions each emit one swing sound");
   check(Math.Abs(w.Enemy.HP-(1000-hits*OriginalStats.IncomingDamage(OriginalStats.SpinDamage(w.Stats.Attack,1)*(w.Weapon._hitef=="hit2"?.75:1),20)))<1e-8,"spin applies source level damage and hit2 weapon factor");
   reset();loop();w.Reset();check(!m.SpinFreeze&&p.SpinUses==0&&!p.Attack.Active,"reset clears spin phase counter and freeze");
   var latch=new OriginalActionLatch();bool a,s,u,q;latch.Take(false,false,true,true,false,out a,out s,out u,out q);check(u&&!q,"W has source priority over Q");latch.Release();latch.Take(false,false,false,true,false,out a,out s,out u,out q);check(q&&latch.Locked,"Q uses shared action input latch");
   w.Stats.Critical=crit;p.SpinLevel=0;p.SpinWeaponBonus=w.Weapon._bing;p.ExtraUpperUse=w.Stats.ExtraAirSkill;w.Reset();w.ClearEnemies();return new SpinReport{passed=true,assertions=n,checks=names.ToArray(),scope="Ground/air Q entry, preparation and three-loop routing, freeze, quotas, source costs, native per-revolution collision/damage, sound events, recovery and reset. Full Flash scheduling, rw3 follow-up slam, elemental/status/boost exceptions, afterimages and gauge/camera effects remain outside this slice."};
  }
 }
}
