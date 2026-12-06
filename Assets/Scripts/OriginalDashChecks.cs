using System;
using System.Collections.Generic;
using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class DashReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class DashChecks {
  public static DashReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Dash: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;double crit=w.Stats.Critical;w.Stats.Critical=0;
   Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();p.DashLevel=1;m.RushLearned=true;m.RushFree=false;m.SpeedDebuff=0;m.X=160;m.Combat=0;};
   Action start=()=>{m.Rush=true;m.Action=true;m.Speed=8.8*m.Facing;p.Cancels.JumpReady=true;w.Step((int)m.Facing,false,false,true);};
   reset();p.DashLevel=0;start();check(m.Frame==190&&p.Attack.Kind!=AttackKind.Dash,"unlearned dash does not replace rush with a new attack");
   reset();w.SP=.99;start();check(p.Attack.Kind!=AttackKind.Dash,"dash requires at least one stamina before its entry");
   reset();w.SP=1;start();check(m.Frame==200&&p.Attack.Kind==AttackKind.Dash&&w.SP==0,"exact entry threshold pays one point without periodic rush cost");
   reset();start();check(m.Frame==200&&!m.Rush&&m.Action&&m.RightTap==10&&m.LeftTap==10,"dash enters original state200 and closes rush tap windows");
   check(Math.Abs(m.Speed-14.8)<1e-8&&Math.Abs(w.SP-(w.Stats.MaxSP-1))<1e-8,"native first frame overrides entry speed twelve with fifteen then friction");
   check(!p.Cancels.JumpReady&&!p.Cancels.GuardReady,"dash clears jump and guard cancel permission on entry");
   var clip=w.PlayerDisplay.Root.Named("player_dash");check(clip!=null&&clip.Definition.id==7742&&clip.Definition.total==49&&clip.Frame==1,"dash uses original forty-nine-frame clip7742");
   check(w.Events.Count(e=>e.Sound=="dash")==1&&w.Effects.Any(e=>e.Display.Root.Definition.id==1012&&e.StretchX==1.5),"dash emits original strong swing sound and stretched dust once");
   for(int i=0;i<9;i++)w.Step(1,false,false,false);check(p.Attack.Frame==10&&m.Speed>12,"first ten child frames retain the fast phase");w.Step(1,false,false,false);check(p.Attack.Frame==11&&Math.Abs(m.Speed-5.8)<1e-8,"frame eleven sets source speed six before friction");
   for(int i=0;i<38;i++)w.Step(1,false,false,false);check(!p.Attack.Active&&!m.Action&&clip.Frame==49,"frame49 stops and releases action");w.Step(1,false,false,false);check(m.Frame!=200,"finished dash resumes ground locomotion");
   reset();m.Facing=-1;start();check(m.Speed<0&&m.Frame==200,"left dash mirrors speed and native pose");
   reset();start();w.Step(1,true,true,false);check(m.Frame==200&&!m.Airborne,"ordinary jump and guard cannot interrupt locked dash");
   reset();start();w.Step(1,false,false,false);double hp=w.HP,sp=w.SP;bool ok=w.ReceivePlayerHit(20,-3,false,2,m.X-30);check(ok&&w.HP==hp&&w.SP<sp&&p.Attack.Active&&m.Frame==200,"dash guard blocks a rear hit by spending stamina and preserves its attack");
   check(w.Events.Any(e=>e.Kind=="guard")&&w.SlowTicks==2,"dash guard produces original guard feedback");
   reset();start();for(int i=0;i<26;i++)w.Step(1,false,false,false);check(p.Attack.Frame==27&&p.DashGuardReady,"guard permission is sampled before child frame advancement");w.Step(1,false,false,false);hp=w.HP;w.ReceivePlayerHit(20,-3);check(w.HP<hp&&!p.Attack.Active,"guard closes after source child frame26");
   reset();start();w.Step(1,false,false,false);w.SP=0;hp=w.HP;w.ReceivePlayerHit(20,-3);check(w.HP<hp&&!p.Attack.Active,"insufficient guard stamina takes an ordinary hit");
   reset();start();w.Step(1,false,false,false);hp=w.HP;w.ReceivePlayerHit(20,-3,false,2,double.NaN,true);check(w.HP<hp,"explicit guard bypass still interrupts dash");
   Action hit=()=>{w.SpawnGroup(new[]{215.0});w.Enemy.State=20;w.Enemy.Recover=-1;w.Enemy.HP=w.Enemy.MaxHP=1000;w.EnemyDisplay.SetState(20);start();for(int i=0;i<18&&!p.DashContactPending;i++)w.Step(1,false,false,false);if(!p.DashContactPending)throw new InvalidOperationException("dash fixture did not contact");};
   reset();hit();double raw=OriginalStats.DashDamage(w.Stats.Attack,w.Stats.Defense,p.DashLevel+w.Weapon._dash);check(Math.Abs(w.Enemy.HP-(1000-OriginalStats.IncomingDamage(raw,20)))<1e-8,"real native dash hit uses attack/2 plus defense with skill scaling");
   check(w.Enemy.JumpSpeed==3&&w.Events.Any(e=>e.Sound=="cut2")&&w.Effects.Any(e=>e.Display.Root.Definition.id==1050),"dash hit launches the enemy and creates native dash impact");
   check(p.Cancels.HitWindow&&w.Enemy.HitFlags[7],"dash collision confirms hit and latches per-enemy single-hit flag");
   hp=w.HP;double recoil=OriginalStats.DashRecoilDamage(raw,w.Stats.Defense,p.DashLevel+w.Weapon._dash,w.Stats.HalfDashRecoil);w.Step(1,false,false,false);
   check(Math.Abs(w.HP-(hp-recoil))<1e-8&&m.DashRecoil&&m.Knockdown&&m.Airborne&&m.Frame==70,"next ground tick applies source self-damage and special airborne recoil");
   check(m.JumpSpeed==3&&m.KnockSpeed==-3*m.Facing&&w.PlayerDisplay.Root.Named("jumped").Frame==120,"recoil uses vertical three reverse knockback and native dashhit pose");
   check(w.PlayerInvulnerable==0&&!p.DashContactPending,"self recoil does not create ordinary hit invulnerability or repeat its queue");
   hp=w.HP;for(int i=0;i<90&&p.Recovery.Active;i++)w.Step(0,false,false,false);check(!p.Recovery.Active&&!m.DashRecoil&&!m.Airborne&&w.HP==hp,"recoil lands and clears its special lock without repeating damage");
   reset();hit();w.HP=.01;w.Step(0,false,false,false);check(w.PlayerDead&&p.Recovery.Phase==RecoveryPhase.Launched&&!m.DashRecoil,"lethal recoil uses source forced fatal-hit path");
   check(Math.Abs(OriginalStats.DashRecoilDamage(20,10,1,true)*2-OriginalStats.DashRecoilDamage(20,10,1,false))<1e-8,"item8 recoil modifier halves source self damage");
   reset();start();w.Reset();check(!p.DashContactPending&&!p.DashGuardReady&&!m.DashRecoil,"reset clears dash hit and guard state");
   w.Stats.Critical=crit;p.DashLevel=0;m.RushLearned=false;w.Reset();w.ClearEnemies();return new DashReport{passed=true,assertions=n,checks=names.ToArray(),scope="Unbuffed ground dash entry, native frames, single native goblin collision, self recoil/fatal response, guard window and resource boundaries. Original Flash event scheduling, enemy guard gauges, p-gauge/camera shake, ice/hunger/story/cheat exceptions and bitmap afterimages remain outside this slice."};
  }
 }
}
