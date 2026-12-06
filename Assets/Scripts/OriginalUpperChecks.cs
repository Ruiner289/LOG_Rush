using System;using System.Collections.Generic;using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class UpperReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class UpperChecks {
  public static UpperReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Upper: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;double crit=w.Stats.Critical;w.Stats.Critical=0;
   Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();p.UpperLevel=1;p.UpperWeaponBonus=0;p.ExtraUpperUse=false;p.WeaponAttackSpeed=10;m.Combat=0;};
   Action<bool> step=press=>w.Step(0,false,false,false,false,false,false,false,press);
   Action rise=()=>{for(int i=0;i<160&&p.Attack.Kind!=AttackKind.UpperRise;i++)step(i==0);if(p.Attack.Kind!=AttackKind.UpperRise)throw new InvalidOperationException("rise unreachable");};
   reset();p.UpperLevel=0;step(true);check(!p.Attack.Active&&w.SP==w.Stats.MaxSP,"unlearned W cannot start or charge");
   reset();w.SP=14.99;step(true);check(!p.Attack.Active&&w.SP>=14.99,"ground entry rejects insufficient pre-regen stamina");
   reset();w.SP=15;step(true);check(m.Frame==160&&p.Attack.Kind==AttackKind.UpperGround&&w.SP==0,"ground W accepts exact fifteen-point threshold");
   check(p.UpperUses==0,"floor contact resets the grounded opener use count");
   check(w.PlayerDisplay.Root.Named("player_olch")?.Definition.id==7723,"ground preparation uses original clip7723");
   reset();p.WeaponAttackSpeed=8;w.SP=17;step(true);check(p.Attack.Active&&w.SP==0,"upper entry uses raw weapon speed rather than buffed animation speed");
   reset();rise();check(m.Frame==70&&m.Airborne&&m.AirAction&&p.Attack.Frame==1&&m.JumpSpeed==5.8,"ground preparation launches into original rising phase");
   check(w.PlayerDisplay.Root.Named("jumped")?.Named("olch_2")?.Definition.id==7559,"rising attack uses native clip7559");
   check(w.Effects.Any(e=>e.Display.Root.Definition.id==719),"rise creates original eff_upper");
   for(int i=0;i<150&&p.Attack.Active;i++)step(false);check(!p.Attack.Active&&!m.AirAction,"rise frame15 releases the airborne skill lock");
   int before=p.UpperUses;step(true);check(p.Attack.Kind==AttackKind.UpperAirWindup&&p.UpperUses==before+1,"released ascent can spend an airborne use on another W");
   check(w.PlayerDisplay.Root.Named("jumped")?.Named("olch_1")?.Definition.id==7565,"air preparation uses original clip7565");
   step(false);check(m.JumpSpeed==0&&m.UpperWindup,"air preparation suspends vertical speed");
   for(int i=0;i<200&&p.Attack.Active;i++)step(false);double sp=w.SP;step(true);check(!p.Attack.Active&&w.SP>=sp,"level-one airborne quota blocks a further W before landing");
   for(int i=0;i<200&&m.Airborne;i++)step(false);check(!m.Airborne&&p.UpperUses==0,"landing restores the source airborne-use quota");
   reset();m.Airborne=true;m.Y=250;m.Frame=70;w.SP=20;step(true);check(p.Attack.Kind==AttackKind.UpperAirWindup&&w.SP==0&&p.UpperUses==1,"air W has a twenty-point entry cost");
   reset();m.Airborne=true;m.Y=250;m.Frame=70;w.SP=19.99;step(true);check(!p.Attack.Active&&w.SP>=19.99,"air W checks its own higher resource boundary");
   reset();p.UpperLevel=6;check(p.UpperLimit==1,"total skill below seven grants one air use");p.UpperWeaponBonus=1;check(p.UpperLimit==2,"weapon bonus reaching seven grants a second air use");p.ExtraUpperUse=true;check(p.UpperLimit==3,"item9 adds another airborne skill use");
   reset();w.Step(0,false,false,true);step(true);check(p.Attack.Kind==AttackKind.Ground,"W cannot interrupt an unconfirmed locked attack");
   reset();p.Cancels.AttackTrained=true;w.Step(0,false,false,true);p.Cancels.ConfirmHit();step(true);check(p.Attack.Kind==AttackKind.UpperGround&&!p.Cancels.HitWindow,"trained confirmed-hit window can link ground attack into W");
   reset();m.Airborne=true;m.Y=250;m.Frame=70;m.AirAction=true;step(true);check(!p.Attack.Active,"air action lock blocks W without an invented air cancel");
   reset();m.Facing=-1;step(true);check(m.X<200&&m.Frame==160,"left preparation mirrors authored point-tested movement");
   reset();w.SpawnGroup(new[]{245.0});w.Enemy.HP=w.Enemy.MaxHP=1000;w.Enemy.State=20;w.Enemy.Recover=-1;w.EnemyDisplay.SetState(20);int hits=0,sounds=0;for(int i=0;i<180;i++){step(i==0);hits+=w.Events.Count(e=>e.Kind=="enemy-hit");sounds+=w.Events.Count(e=>e.Sound=="upper");if(!p.Attack.Active&&i>1)break;}
   check(hits>=1&&hits<=4,"native rising hit shapes connect in up to four authored strike frames");
   check(sounds==1,"preparation emits original upper swing sound once");
   check(Math.Abs(w.Enemy.HP-(1000-hits*OriginalStats.IncomingDamage(OriginalStats.UpperDamage(w.Stats.Attack,1)*(w.Weapon._hitef=="hit2"?.75:1),20)))<1e-8,"upper native contacts apply the source level damage formula");
   reset();rise();w.ReceivePlayerHit(20,-3,true,5,double.NaN,true);check(!m.UpperWindup&&p.Recovery.Active&&!p.Attack.Active,"incoming hit interrupts upper through existing recovery");
   reset();m.Airborne=true;m.Y=250;m.Frame=70;step(true);w.Reset();check(p.UpperUses==0&&!m.UpperWindup&&!p.Attack.Active,"reset clears upper phases quota and suspended gravity");
   var latch=new OriginalActionLatch();bool a,s,u;latch.Take(true,true,true,out a,out s,out u);check(a&&!s&&!u,"shared latch preserves A before directional S and W");latch.Release();latch.Take(false,false,true,out a,out s,out u);check(u&&latch.Locked,"W uses the same held-action latch");
   latch.Release();latch.Take(false,true,true,false,out a,out s,out u);check(u&&!s,"stationary W precedes stationary S in source input order");
   w.Stats.Critical=crit;p.UpperLevel=0;p.UpperWeaponBonus=w.Weapon._olch;p.ExtraUpperUse=w.Stats.ExtraAirSkill;w.Reset();w.ClearEnemies();return new UpperReport{passed=true,assertions=n,checks=names.ToArray(),scope="Default ground/air W, source preparation/rise, costs, hit-confirm linking, level/weapon/item9 quotas, native hit shapes and damage, interruption and reset. Full Flash scheduling, boost-specific early release, weapon/projectile/elemental exceptions, gauge/camera and bitmap afterimages remain outside this slice."};
  }
 }
}
