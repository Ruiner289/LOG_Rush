using System;using System.Collections.Generic;using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class DiveReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class DiveChecks {
  public static DiveReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Dive: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;double crit=w.Stats.Critical;w.Stats.Critical=0;var originalProbe=p.DiveEnemyProbe;var originalWeapon=w.Weapon;
   Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();p.DiveLevel=1;p.WeaponAttackSpeed=10;p.WeaponRw3=w.Weapon._wpname=="rw3";p.WeaponRw4=w.Weapon._wpname=="rw4";m.Airborne=true;m.Frame=70;m.Y=100;m.Combat=0;p.DiveEnemyProbe=originalProbe;};
   Action<bool> step=s=>w.Step(0,false,false,false,false,false,s);
   Action impact=()=>{for(int i=0;i<100&&p.Attack.Kind!=AttackKind.DiveImpact;i++)step(i==0);if(p.Attack.Kind!=AttackKind.DiveImpact)throw new InvalidOperationException("impact unreachable");};
   reset();p.DiveLevel=0;step(true);check(!p.Attack.Active&&w.SP==w.Stats.MaxSP,"unlearned air S does not dive or charge");
   reset();m.AirAction=true;step(true);check(!p.Attack.Active,"air action lock prevents dive entry");
   reset();w.SP=4.99;step(true);check(!p.Attack.Active,"air S rejects insufficient pre-regen stamina");
   reset();w.SP=5;step(true);check(p.Attack.Kind==AttackKind.DiveWindup&&w.SP==0&&m.JumpSpeed==1,"exact five-point entry starts source upward preparation");
   check(w.Events.Any(e=>e.Sound=="swing1")&&w.PlayerDisplay.Root.Named("jumped").Frame==100,"entry selects native nech2 and original swing sound");
   reset();p.WeaponAttackSpeed=8;w.SP=7;step(true);check(p.Attack.Active&&w.SP==0,"dive cost uses raw weapon attack speed");
   reset();for(int i=0;i<8;i++)step(i==0);check(p.Attack.Kind==AttackKind.DiveWindup&&p.Attack.Frame==8,"preparation retains all original eight child frames");double y=m.Y;step(false);check(p.Attack.Kind==AttackKind.DiveFall&&m.Y>y+50&&m.JumpSpeed==-1,"fall searches twenty three-pixel steps after preparation");
   check(w.PlayerDisplay.Root.Named("jumped").Frame==110&&w.PlayerDisplay.Root.Named("jumped").Named("nech3").Frame==1,"fall uses native nech3 frame one");
   step(false);check(p.Attack.Frame==2,"fall visual advances its five-frame loop rather than hitting every tick");
   reset();impact();check(m.Frame==180&&!m.Airborne&&m.Action&&p.Attack.DiveHeight>=100,"ground contact starts locked native impact with captured drop height");
   check(w.Events.Any(e=>e.Sound=="dive-heavy")&&w.Effects.Any(e=>e.Display.Root.Definition.id==646),"large drop emits original shockwave and heavy landing sound");
   check(w.Effects.Any(e=>e.Display.Root.Definition.id==641&&e.StretchY>0)&&w.Effects.Count(e=>e.Display.Root.Definition.id==1012)==2,"impact emits stretched native trail and paired dust");
   check(Math.Abs((w.PlayerHit.Right-w.PlayerHit.Left)-OriginalAttack.DiveImpactWidth(p.Attack.DiveHeight))<1e-5,"native impact hit object receives source height-dependent width");
   for(int i=0;i<100&&p.Attack.Active;i++)step(false);check(!p.Attack.Active&&!m.Action&&m.Frame==50,"impact frame six backsteps and releases action");
   reset();m.Y=330;impact();check(p.Attack.DiveHeight<100&&w.Events.Any(e=>e.Sound=="dive-land")&&!w.Effects.Any(e=>e.Display.Root.Definition.id==646),"short drop uses ordinary landing branch");
   check(Math.Abs((w.PlayerHit.Right-w.PlayerHit.Left)-55)<1e-5,"short impact uses authored fifty-five-pixel hit width");
   reset();p.DiveEnemyProbe=(x,py)=>py>=180;for(int i=0;i<30;i++){step(i==0);if(p.Attack.Kind==AttackKind.DiveFall&&p.Attack.DiveOriginY>=180)break;}check(p.Attack.DiveOriginY>=180,"ordinary enemy point contact resets falling origin");
   reset();p.WeaponRw4=true;p.DiveEnemyProbe=(x,py)=>py>=180;double origin=m.Y-70;for(int i=0;i<12;i++)step(i==0);check(p.Attack.DiveOriginY==origin,"rw4 keeps its seventy-pixel-offset origin across enemy contact");
   reset();p.SpinLevel=1;w.Equip(w.Stats,new OriginalRecord{_wpname="rw3",_as=10,_nug=1,_hitef="hit1"});w.Step(0,false,false,false,false,false,false,false,false,true);check(p.GuillotineArmed,"rw3 air rotation arms its follow-up");for(int i=0;i<120&&p.Attack.Active;i++)step(false);step(true);check(p.Attack.Kind==AttackKind.DiveWindup&&p.Attack.DiveBoost,"rw3 rotation links into a boosted dive after its air lock releases");
   check(Math.Abs(OriginalStats.SlamDamage(20,3,true)-(10+6*1.35))<1e-8,"guillotine multiplies only the level-dependent damage term");
   w.Equip(w.Stats,originalWeapon);reset();impact();check(!p.GuillotineArmed,"floor contact clears armed follow-up state");
   reset();for(int i=0;i<30&&m.Airborne;i++)step(i==0);w.Step(0,true,false,false);check(m.Frame==180&&!m.Airborne,"landing impact precedes fresh ground jump input");
   reset();p.Attack.StartDive(m,false,false);p.Attack.Kind=AttackKind.DiveFall;p.Attack.DiveOriginY=0;m.Airborne=false;m.Y=367.5;w.SpawnGroup(new[]{260.0});w.Enemy.HP=w.Enemy.MaxHP=1000;w.Enemy.State=20;w.Enemy.Recover=-1;w.EnemyDisplay.SetState(20);step(false);check(w.Events.Any(e=>e.Kind=="enemy-hit"&&e.Sound=="cut2")&&w.Enemy.HP<1000,"resized real impact shape damages a native goblin");
   check(w.Enemy.Speed==2&&w.Enemy.Facing==1,"impact applies source outward fixed speed and facing");
   reset();step(true);w.ReceivePlayerHit(20,-3,true,5,double.NaN,true);check(!p.Attack.Active&&p.Recovery.Active,"incoming hit interrupts dive preparation");
   reset();step(true);w.Reset();check(!p.Attack.Active&&!p.GuillotineArmed,"reset clears dive and follow-up state");
   check(OriginalAttack.DiveImpactWidth(99)==55&&OriginalAttack.DiveImpactWidth(100)>120,"shockwave width changes at original hundred-pixel boundary");
   p.DiveEnemyProbe=originalProbe;p.DiveLevel=p.SpinLevel=0;w.Equip(w.Stats,originalWeapon);w.Stats.Critical=crit;w.Reset();w.ClearEnemies();return new DiveReport{passed=true,assertions=n,checks=names.ToArray(),scope="Unbuffed air S entry, windup, incremental floor/enemy point search, rw4 origin, rw3 spin follow-up, native fall/impact shapes, dynamic hit width, damage/effects and landing priority. Full Flash scheduling, underwater bubbles, destructible objects, other weapon/status/boost exceptions, camera/gauges and pixel parity remain outside this slice."};
  }
 }
}
