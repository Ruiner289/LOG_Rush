using System;
using System.Collections.Generic;
using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class RushReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class RushChecks {
  public static RushReport Run(OriginalBattle w){
   int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Rush: "+name);names.Add(name);};
   var p=w.Player;var m=p.Motor;
   Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();m.RushLearned=true;m.SpeedDebuff=0;m.RushFree=false;m.X=160;m.Combat=0;};
   Action<int> start=dir=>{m.DirectionPress(dir);w.Step(dir,false,false,false);m.DirectionRelease();w.Step(0,false,false,false);m.DirectionPress(dir);w.Step(dir,false,false,false);};
   reset();m.RushLearned=false;start(1);check(!m.Rush&&m.Frame!=190,"untrained double tap cannot rush");
   reset();m.DirectionPress(1);w.Step(1,false,false,false);check(!m.Rush&&m.RightTap==1,"first press arms the timer without rushing");
   m.DirectionRelease();w.Step(0,false,false,false);m.DirectionPress(1);w.Step(1,false,false,false);
   check(m.Rush&&m.Action&&m.Frame==190,"trained second press enters source rush pose and action lock");
   check(Math.Abs(m.Speed-8.8)<1e-8&&Math.Abs(w.SP-(w.Stats.MaxSP-.5))<1e-8,"rush sets nine then applies late source friction and half-point cost: speed="+m.Speed+" sp="+w.SP+" max="+w.Stats.MaxSP);
   check(p.Cancels.JumpReady,"rush grants the shared ground jump permission");
   var clip=w.PlayerDisplay.Root.Named("p_rush");check(clip!=null&&clip.Definition.id==7737&&clip.Frame==1&&clip.Definition.total==18,"rush uses native eighteen-frame clip 7737");
   check(w.Events.Count(e=>e.Sound=="rush")==1,"rush entry emits its original sound event once");
   double sp=w.SP;int sounds=0;for(int i=0;i<18;i++){w.Step(1,false,false,false);sounds+=w.Events.Count(e=>e.Sound=="rush");}
   check(sounds==1&&clip.Frame==1,"rush animation loops and sounds again at frame one");
   check(Math.Abs(w.SP-(sp-9))<1e-8,"held rush pays per simulation tick without idle regeneration");
   reset();start(-1);check(m.Rush&&m.Facing==-1&&Math.Abs(m.Speed+8.8)<1e-8,"left double tap mirrors rush speed and pose");
   reset();m.DirectionPress(1);for(int i=0;i<10;i++)w.Step(0,false,false,false);m.DirectionPress(1);check(!m.Rush&&m.RightTap==0,"expired ten-tick timer requires a fresh first tap");
   reset();m.DirectionPress(1);for(int i=0;i<9;i++)w.Step(0,false,false,false);m.DirectionPress(1);check(m.Rush,"age nine still accepts a second press before the next timer update");
   reset();m.DirectionPress(1);w.Step(0,false,false,false);m.DirectionPress(-1);check(!m.Rush&&m.LeftTap==0,"opposite direction has an independent first-tap timer");
   reset();m.Action=true;m.DirectionPress(1);check(m.RightTap==10&&!m.Rush,"locked action does not arm a new first tap");
   reset();start(1);double speed=m.Speed;m.DirectionRelease();check(!m.Rush&&!m.Action&&m.Speed==speed,"either arrow release clears rush and action without zeroing momentum");
   w.Step(0,false,false,false);check(m.Frame==20&&m.Speed<speed&&m.Speed>0,"release resumes run pose and ordinary friction");
   reset();start(1);speed=m.Speed;w.Step(1,true,false,false);check(m.Frame==60&&!m.Rush&&Math.Abs(m.OldSpeed-speed)<1e-8,"rush jump enters preparation and captures rush momentum");
   w.Step(1,false,false,false,true);check(m.Airborne&&m.Frame==70&&Math.Abs(m.Speed-speed)<1e-8&&Math.Abs(m.JumpSpeed-5.7)<1e-8,"short rush jump preserves speed and source six-minus-gravity launch");
   reset();start(1);for(int i=0;i<8;i++)w.Step(1,true,false,false);check(m.Airborne&&Math.Abs(m.Speed-8.8)<1e-8&&Math.Abs(m.JumpSpeed-7.8)<1e-8,"held rush jump preserves speed through full preparation");
   reset();start(1);w.SP=1;w.Step(1,false,false,false);check(!m.Rush&&!m.Action&&Math.Abs(w.SP-.7)<1e-8&&p.Cancels.JumpReady,"exhaustion uses post-charge half-point boundary then ordinary regen");
   reset();start(1);w.SP=1.01;w.Step(1,false,false,false);check(m.Rush&&Math.Abs(w.SP-.51)<1e-8,"just above the exhaustion boundary keeps rushing");
   reset();m.RushFree=true;start(1);sp=w.SP;w.Step(1,false,false,false);check(m.Rush&&w.SP==sp,"source free-rush modifier suppresses only the periodic cost");
   reset();m.SpeedDebuff=-2.5;start(1);check(Math.Abs(m.Speed-6.3)<1e-8,"rush speed uses the source debuff instead of normal maximum speed");
   reset();start(1);w.Step(1,false,false,true);check(m.Rush&&!p.Attack.Active&&m.Frame==190,"unlearned separate dash attack is not replaced with an invented basic strike");
   reset();start(1);w.ReceivePlayerHit(20,-3,true,5,double.NaN,true);check(!m.Rush&&p.Recovery.Active,"incoming strong hit interrupts rush through existing recovery");
   reset();m.X=780;start(1);check(m.X<785&&m.Rush,"rush uses existing source wall probes without an invented wall action");
   reset();start(1);w.Reset();check(!m.Rush&&m.RightTap==10&&m.LeftTap==10&&!p.Cancels.JumpReady,"reset clears rush state tap windows and shared permissions");
   reset();m.Airborne=true;m.Frame=70;m.Y=250;m.DirectionPress(1);w.Step(1,false,false,false);m.DirectionPress(1);w.Step(1,false,false,false);check(!m.Rush&&m.Frame==70&&m.RightTap==10&&w.SP==w.Stats.MaxSP,"airborne map path resets tap timers and does not start ground rush");
   reset();m.Combat=-1;start(1);check(m.Rush&&w.SP==w.Stats.MaxSP,"stationary rest regeneration precedes the first rush charge");
   var accessoryStats=new OriginalStats{MaxHP=w.Stats.MaxHP,MaxSP=w.Stats.MaxSP,MoveSpeed=5,FreeRush=true};var originalStats=w.Stats;w.Equip(accessoryStats,w.Weapon);check(m.RushFree,"equipment applies the source free-rush stat");w.Equip(originalStats,w.Weapon);
   m.RushLearned=false;m.SpeedDebuff=0;m.RushFree=false;w.Reset();w.ClearEnemies();
   return new RushReport{passed=true,assertions=n,checks=names.ToArray(),scope="Default trained double-tap ground rush, source key release, stamina/debuff/free-cost branches, original animation/audio event, jump momentum and existing hit/wall paths. Dash attack, ice-world play, story hobble, hunger's extra drain, rw7 gauge and bitmap afterimages remain outside this slice. No complete Flash runtime ordering equivalence claimed."};
  }
 }
}


