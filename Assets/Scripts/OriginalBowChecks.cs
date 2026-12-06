using System;using System.Collections.Generic;using System.Linq;
namespace LogRush.Original {
 [Serializable] public sealed class BowReport {public bool passed;public int assertions;public string[] checks;public string scope;}
 public static class BowChecks {
 public static BowReport Run(OriginalBattle w){int n=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{n++;if(!ok)throw new InvalidOperationException("Bow: "+name);names.Add(name);};var p=w.Player;var m=p.Motor;var b=p.Bow;double crit=w.Stats.Critical;w.Stats.Critical=0;
 Action reset=()=>{w.Reset();w.ClearEnemies();w.EnemyPassive=true;p.Cancels.ClearTraining();b.Type=1;b.Level=1;b.SpeedLevel=1;b.ReloadLevel=10;m.Combat=0;};
 Action<bool,int,bool,bool,bool> step=(f,d,u,v,c)=>w.Step(d,false,u,false,false,v,false,false,false,false,f,c);
 reset();b.Type=0;step(true,0,false,false,false);check(!b.Active,"unequipped bow cannot enter");
 reset();b.Arrows=0;step(true,0,false,false,false);check(!b.Active,"empty quiver cannot enter");
 reset();m.Airborne=true;step(true,0,false,false,false);check(!b.Active,"bow is ground only");
 reset();step(true,0,false,false,false);check(b.Active&&b.Frame==1&&m.Frame==260,"F enters native bow frame260 at preparation one");check(w.PlayerDisplay.Root.Named("bowaction")!=null,"native bowaction display exists");
 for(int i=0;i<16;i++)step(false,0,false,false,false);check(b.Frame==17&&!b.DrawSoundThisTick,"draw sound waits for frame18");step(false,0,false,false,false);check(b.Frame==18&&w.Events.Any(e=>e.Sound=="bow-draw"),"original draw cue frame18");
 for(int i=0;i<12;i++)step(false,0,false,false,false);check(b.Frame==30&&b.Arrows==20,"released F stops ready without consuming ammunition");for(int i=0;i<8;i++)step(false,0,false,false,false);check(b.Frame==30,"ready pose remains stopped");
 step(true,0,false,false,false);check(b.Frame==31&&b.Arrows==19&&w.Arrows.Count==1,"ready F fires one arrow immediately");check(!w.Arrows[0].Model.Visible,"new arrow begins invisible until its own tick");check(w.Events.Any(e=>e.Sound=="bow-fire"),"native fire sound cue");step(false,0,false,false,false);check(w.Arrows[0].Model.Visible&&w.Arrows[0].Model.Speed==14,"base arrow activates at speed14");
 for(int i=0;i<4;i++)step(false,0,false,false,false);check(b.Frame==36&&b.Delay==13.5,"frame36 starts delay15 and decrements1.5 same tick");
 for(int i=0;i<10;i++)step(false,0,false,false,false);check(b.Frame==37&&b.Delay==4&&b.DrawSoundThisTick,"manual nextFrame enters37 with fresh delay4");
 for(int i=0;i<50;i++)step(false,0,false,false,false);check(b.Frame==43&&b.Arrows==19,"reload stops at43 without another shot");step(true,0,false,false,false);check(b.Arrows==18&&b.Frame==31,"held F repeats only from ready");
 step(false,0,false,false,true);check(!b.Active&&!m.Action,"raw attack cancellation exits bow");
 reset();step(true,0,false,false,false);for(int i=0;i<29;i++)step(false,0,false,false,false);step(false,1,false,false,false);check(b.LegState==10&&Math.Abs(m.Speed-(m.MaxSpeed*.4-.2))<1e-9,"front walking preserves source late friction");step(false,-1,false,false,false);check(m.Facing==1&&b.LegState==20&&Math.Abs(m.Speed-(-m.MaxSpeed*.6+.2))<1e-9,"back walking keeps facing and sixty percent speed");
 for(int i=0;i<80;i++)step(false,0,true,false,false);check(b.Angle==-45,"up aim reaches source lower bound");for(int i=0;i<100;i++)step(false,0,false,true,false);check(b.Angle==28,"down aim reaches source upper bound");
 reset();m.Facing=-1;step(true,0,false,false,false);for(int i=0;i<29;i++)step(true,0,false,false,false);check(b.ShotAngle==180&&b.ShotX<m.X,"left shot mirrors launch and angle");
 reset();b.Arrows=1;step(true,0,false,false,false);for(int i=0;i<29;i++)step(true,0,false,false,false);check(b.Arrows==0&&b.FiredThisTick,"last arrow fires");step(true,0,false,false,false);check(!b.Active,"empty quiver exits following tick");
 var a=new OriginalArrow{X=100,Y=100};a.Tick(new FlatOriginalMap());check(a.X==114&&Math.Abs(a.Y-100.15)<1e-9&&Math.Abs(a.YSpeed+.3)<1e-9,"projectile position precedes gravity update");a.Hit();a.Tick(new FlatOriginalMap());check(!a.Removed&&a.X==128,"enemy spent arrow keeps moving for first expiry tick");a.Tick(new FlatOriginalMap());check(a.Removed,"enemy spent arrow expires at88");
 a=new OriginalArrow{X=770,Y=100};a.Tick(new FlatOriginalMap{Right=785});check(a.WallThisTick&&a.Frame==2&&a.Speed==0&&a.Gravity==0,"forward map probe embeds wall arrow");for(int i=0;i<87;i++)a.Tick(new FlatOriginalMap{Right=785});check(a.Removed,"wall arrow has88 tick expiry");
 reset();w.SpawnGroup(new[]{300.0,300.0});foreach(var e in w.Enemies){e.Model.AI=-10000;e.Model.HP=e.Model.MaxHP=100;}w.PowerGauge=30;step(true,0,false,false,false);for(int i=0;i<55;i++)step(i<30,0,false,false,false);check(w.Enemies.Count(e=>e.Model.HP<100)==1,"one arrow is consumed by first overlapping actor");check(w.PowerGauge>30,"arrow hit updates shared mental feedback");
 reset();check(w.Arrows.Count==0&&b.Arrows==20&&!b.Active,"reset clears projectiles and refills quiver");// Every bow uses the authored weapon frame, not a recolored base bow.
 for(int type=1;type<=5;type++){reset();b.Type=type;step(true,0,false,false,false);for(int i=0;i<29;i++)step(true,0,false,false,false);
  check(b.Active&&b.Arrows==19&&w.Arrows.Count==1,"type"+type+" fires one arrow for one ammo");
  check(Math.Abs(b.DamageLevel-new[]{0,1,1.1,1.3,1.3,.8}[type])<1e-9,"type"+type+" source damage multiplier");
  check(w.Arrows[0].Model.Speed==(type==3?21:14),"type"+type+" source projectile speed");check(w.Arrows[0].Model.Scale==new[]{0,1,1.2,1.35,1.5,1.8}[type],"type"+type+" authored arrow scale");
  var clips=new List<LogRush.Character.Clip>();Action<LogRush.Character.Clip> visit=null;visit=c=>{if(c.Definition.id==7865)clips.Add(c);foreach(var item in c.Children.Values)if(item.Child!=null)visit(item.Child);};visit(w.PlayerDisplay.Root);
  check(clips.Count>0&&clips.All(c=>c.Frame==new[]{0,1,20,30,40,10}[type]&&!c.Playing),"type"+type+" source bow artwork frame");
  for(int i=0;i<5;i++)step(false,0,false,false,false);check(b.Delay==(type==4?13:13.5),"type"+type+" source reload decrement");
 }
 reset();b.Type=5;var pierce=new OriginalArrow{X=100,Y=100,BowType=5};pierce.Tick(new FlatOriginalMap());check(pierce.HitCount==3,"type5 initial three reactivations");double savedYSpeed=pierce.YSpeed;
 pierce.Hit();pierce.Tick(new FlatOriginalMap());check(pierce.HitCount==2&&pierce.Frame==1&&pierce.Speed==0&&pierce.Gravity==0&&pierce.HitRotation==0&&!pierce.Spent&&pierce.RemovalTicks==0,"piercing hit reactivates frame1 but pauses speed and gravity");double stoppedX=pierce.X;double pausedYSpeed=pierce.PreviousYSpeed;pierce.Tick(new FlatOriginalMap());check(pierce.X==stoppedX&&pierce.Speed==14&&pierce.YSpeed==pausedYSpeed&&pierce.Gravity==.15&&pierce.HitRotation==0,"following tick restores speed and stored vertical velocity after movement");
 for(int i=0;i<2;i++){pierce.Hit();pierce.Tick(new FlatOriginalMap());pierce.Tick(new FlatOriginalMap());}check(pierce.HitCount==0&&!pierce.Removed,"three reactivations permit fourth contact");pierce.Hit();pierce.Tick(new FlatOriginalMap());pierce.Tick(new FlatOriginalMap());check(pierce.Removed,"fourth contact expires after two ticks");
 var wallArrow=new OriginalArrow{X=770,Y=100,BowType=5};wallArrow.Tick(new FlatOriginalMap{Right=785});check(wallArrow.HitCount==0&&wallArrow.Speed==0&&wallArrow.Spent,"wall consumes piercing budget without resuming");
 // Scaling applies to both art and the transformed counterrotated hit dummy.
 var display=new LogRush.Character.CharacterPlayer(w.PlayerDisplay.Definitions.Count>0?new LogRush.Character.TimelineData{root=422,definitions=w.PlayerDisplay.Definitions.Values.ToArray()}:null,422);
 var ba=new BattleArrow{Model=new OriginalArrow{X=300,Y=350,Rotation=180},Display=display};var small=w.ArrowBounds(ba);ba.Model.Scale=1.8;var large=w.ArrowBounds(ba);check(Math.Abs((large.Right-large.Left)/(small.Right-small.Left)-1.8)<1e-9,"type5 collision width scales with arrow art");check(Math.Abs((large.Bottom-large.Top)/(small.Bottom-small.Top)-1.8)<1e-9,"type5 collision height scales with arrow art");
 reset();b.Type=5;w.SpawnGroup(new[]{280.0,340.0,400.0,460.0});foreach(var e in w.Enemies){e.Model.AI=-10000;e.Model.MaxHP=e.Model.HP=100;}step(true,0,false,false,false);int hits=0;for(int i=0;i<85;i++){step(i<29,0,false,false,false);hits+=w.Events.Count(e=>e.Kind=="enemy-hit");}check(hits==4,"live piercing arrow produces four contacts including allowed repeat targets");check(w.Enemies.Count(e=>e.Model.HP<100)>=2,"live piercing reaches additional actors after reactivation");
 reset();w.Stats.Critical=crit;b.Type=0;return new BowReport{passed=true,assertions=n,checks=names.ToArray(),scope="Bow types1..5; source preparation30/fire31/reload36..43; 60Hz map and transformed dummy bounds. Accessory modifiers, boost, full Flash event order and pixel parity remain unverified."};
 }
 }
}
