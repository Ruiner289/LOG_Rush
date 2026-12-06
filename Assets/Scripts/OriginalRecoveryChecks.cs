using System;
using System.Collections.Generic;
using System.Linq;

namespace LogRush.Original {
    [Serializable] public sealed class RecoveryReport {public bool passed;public int assertions;public string[] checks;public string scope;}
    public static class RecoveryChecks {
        public static RecoveryReport Run(OriginalBattle world){
            int count=0;var names=new List<string>();Action<bool,string> check=(ok,name)=>{count++;if(!ok)throw new InvalidOperationException("Recovery: "+name);names.Add(name);};
            var m=world.Player.Motor;var r=world.Player.Recovery;
            Action reset=()=>{world.Reset();world.ClearEnemies();r.EscapeTrained=false;r.Frozen=false;world.UpdateBounds();};
            Action force=()=>world.ReceivePlayerHit(20,-3,true,5,double.NaN,true);
            Action land=()=>{for(int i=0;i<160&&r.Phase!=RecoveryPhase.Down;i++)world.Step(0,false,false,false);};
            reset();double hp=world.HP;force();
            check(Math.Abs(world.HP-hp+OriginalStats.IncomingDamage(20,world.Stats.Defense))<1e-7,"incoming strong hit keeps original defense formula");
            check(r.Phase==RecoveryPhase.Launched&&m.Frame==120&&m.Knockdown&&m.Y==364.5&&m.JumpSpeed==5,"strong hit enters nug with source y offset and launch speed");
            check(r.EscapeUses==1&&world.PlayerDisplay.Root.Frame==120,"new hit blocks an already held escape input and selects native nug pose");
            world.Step(0,false,false,false);check(m.Airborne&&r.Phase==RecoveryPhase.Launched,"ground launch becomes airborne through original map probes");
            for(int i=0;i<5;i++)world.Step(0,true,true,true,false,true);
            check(r.Phase==RecoveryPhase.Launched&&!world.Player.Attack.Active&&m.Frame==120,"launch blocks normal attacks guard crouch and untrained jump input");
            land();check(r.Phase==RecoveryPhase.Down&&m.Frame==130&&!m.Airborne&&!m.Knockdown&&m.Action,"landing transitions living launch into locked down pose");
            check(world.PlayerDisplay.Root.Named("down").Frame==1,"native down animation begins on frame one");
            for(int i=0;i<8;i++)world.Step(0,false,false,false);check(r.PoseFrame==9&&!m.DownJumpAllowed,"down jump is locked before frame ten");
            world.Step(0,false,false,false);check(r.PoseFrame==10&&m.DownJumpAllowed,"living down frame ten opens the source jump permission");
            for(int i=0;i<48;i++)world.Step(0,false,false,false);check(r.PoseFrame==58&&m.Frame==130,"down has not auto-recovered before frame 59");
            world.Step(0,false,false,false);check(r.Phase==RecoveryPhase.None&&m.Frame==30&&m.CrouchFrame==35&&m.CrouchTicks==0&&m.Action,"living down frame 59 enters sit 35 after the crouch counter block");
            check(world.PlayerDisplay.Root.Named("sit").Frame==35,"get-up uses the real final crouch pose");
            for(int i=0;i<33;i++)world.Step(0,false,false,false);check(m.Action,"get-up crouch preserves its source minimum action lock");world.Step(0,false,false,false);check(!m.Action,"get-up crouch can release after tick 34");
            reset();force();land();for(int i=0;i<8;i++)world.Step(0,false,false,false);world.SP=50;world.Step(0,true,false,false);
            check(m.Frame==60&&r.Phase==RecoveryPhase.None&&world.SP==50,"down jump at frame ten is ordinary jump preparation without escape cost");
            reset();world.HP=1;force();check(world.PlayerDead&&r.Phase==RecoveryPhase.Launched&&m.Frame==120,"lethal hit launches instead of teleporting directly into ground death");land();
            for(int i=0;i<100;i++)world.Step(0,true,true,true,false,true);
            check(world.PlayerDead&&r.Phase==RecoveryPhase.Down&&r.PoseFrame==60&&m.Frame==130&&!m.DownJumpAllowed,"dead down stops at frame 60 and cannot get up or jump");
            check(world.PlayerDisplay.Root.Named("down").Frame==60&&!world.PlayerDisplay.Root.Named("down").Playing,"dead native down clip stays stopped at its terminal frame");
            reset();world.ReceivePlayerHit(20,-3,false,2,double.NaN,true);check(r.Phase==RecoveryPhase.GroundHit,"ordinary ground hit enters hit1 or hit2");
            for(int i=0;i<14;i++)world.Step(0,false,false,false);check(r.PoseFrame==15&&r.Phase==RecoveryPhase.GroundHit,"ground hit retains its action through child frame 15");world.Step(0,false,false,false);check(r.Phase==RecoveryPhase.None&&!m.Action,"ground hit child frame 16 releases into combat locomotion");
            reset();m.Y=290;m.Airborne=true;m.Frame=70;world.ReceivePlayerHit(20,3,false,2,double.NaN,true);
            check(r.Phase==RecoveryPhase.AirHit&&m.AirAction&&m.JumpSpeed==2.5&&world.PlayerDisplay.Root.Named("jumped").Frame==30,"ordinary air hit uses jumping_hit and source upward speed 2.5");
            for(int i=0;i<14;i++)world.Step(0,false,false,false);check(r.Phase==RecoveryPhase.AirHit,"air-hit lock lasts before its fifteenth tick");world.Step(0,false,false,false);check(r.Phase==RecoveryPhase.None&&!m.AirAction,"air-hit action lock clears on tick 15");
            reset();r.EscapeTrained=true;world.ReceivePlayerHit(20,-3,false,2,double.NaN,true);world.Step(0,true,false,false);check(!r.EscapedThisTick&&r.EscapeUses==1,"holding Space across a new hit cannot bypass the source use gate");
            world.Step(0,false,false,false);check(r.EscapeUses==0,"releasing Space resets the eligible hit-recovery gate");world.SP=15;world.Step(0,true,false,false);check(!r.EscapedThisTick&&world.SP==15,"escape requires strictly more than 15 at comparison time");
            world.SP=15.01;world.Step(0,true,false,false);check(r.EscapedThisTick&&Math.Abs(world.SP-.01)<1e-7&&m.JumpSpeed==4&&!m.Action&&!m.AirAction&&!m.Knockdown,"trained escape spends exactly 15 and clears source hit locks");
            var effect=world.Effects.First(e=>e.Display.Root.Definition.id==1001);check(effect.Life==29&&effect.X==r.EscapeX&&effect.Y==r.EscapeY&&world.Events.Count(e=>e.Sound=="escape")==1,"escape emits native eff_escape at the source anchor with its original sound");
            int invul=world.PlayerInvulnerable;world.Step(0,false,false,false);check(world.PlayerInvulnerable==invul-1&&!r.EscapedThisTick,"escape does not add invulnerability or repeat its effect");
            for(int i=0;i<30;i++)world.Step(0,false,false,false);check(!world.Effects.Contains(effect),"escape effect is removed at source frame 30");
            reset();m.Y=260;m.Airborne=true;m.Frame=70;r.EscapeTrained=true;world.ReceivePlayerHit(20,-3,false,2,double.NaN,true);world.Step(0,false,false,false);world.SP=50;world.Step(0,true,false,false);
            check(r.EscapedThisTick&&m.Airborne&&m.JumpSpeed==4&&world.SP==35,"air-hit escape preserves flight and source resource cost");
            reset();r.EscapeTrained=true;force();world.Step(0,false,false,false);world.SP=50;world.Step(0,true,false,false);check(r.EscapedThisTick&&!m.Knockdown&&m.Frame==70,"airborne forced launch supports the trained escape path");
            reset();world.ReceivePlayerHit(20,-3,false,2,double.NaN,true);world.Step(0,false,false,false);world.Step(0,true,false,false);check(!r.EscapedThisTick,"untrained players cannot use Hitrecover");
            reset();r.EscapeTrained=true;r.Frozen=true;world.ReceivePlayerHit(20,-3,false,2,double.NaN,true);world.Step(0,false,false,false);world.Step(0,true,false,false);check(!r.EscapedThisTick&&r.EscapeUses==1,"frozen hit path does not clear or use the escape gate");
            reset();m.Frame=40;m.Action=true;hp=world.HP;double sp=world.SP;world.ReceivePlayerHit(20,-3,true,5,m.X+50);check(world.HP==hp&&world.SP<sp&&r.Phase==RecoveryPhase.None&&m.Frame==40,"strong-hit flag does not invent guard bypass");
            reset();world.ReceivePlayerHit(20,-3,false,2,double.NaN,true);hp=world.HP;check(!world.ReceivePlayerHit(20,3,true,5)&&world.HP==hp,"normal incoming hits respect existing invulnerability");
            check(world.ReceivePlayerHit(9999,0,false,2,double.NaN,true)&&world.PlayerDead&&m.KnockSpeed==-3*m.Facing,"source 9999 threshold bypasses hit delay and lethal low knockback is adjusted");
            reset();for(int i=0;i<20;i++)world.Step(0,false,false,false,false,true);force();check(r.GetUpTicks==20,"knockdown carries the source crouch action counter");land();while(m.Frame==130)world.Step(0,false,false,false);check(m.CrouchTicks==20,"automatic get-up preserves its prior shared action count");
            var map=(FlatOriginalMap)world.Player.Map;double right=map.Right;reset();map.Right=215;world.ReceivePlayerHit(20,8,true,5,double.NaN,true);world.Step(0,false,false,false);check(m.Speed<0&&m.KnockSpeed==8,"nug wall contact reflects current speed without rewriting the source stored launch speed");map.Right=right;
            reset();check(r.Phase==RecoveryPhase.None&&r.EscapeUses==0&&!m.DownJumpAllowed&&!m.Knockdown,"reset clears recovery poses gates and movement locks");
            return new RecoveryReport{passed=true,assertions=count,checks=names.ToArray(),scope="Default unbuffed flat-map player hit, launch, landing, living/dead down, crouch get-up, source Hitrecover conditions, native pose/effect and resource tests. Full Flash event ordering, story death exceptions, boost/dash special hit paths, status rendering and camera shake remain outside this slice."};
        }
    }
}
