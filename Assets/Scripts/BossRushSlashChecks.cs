using System;using System.Collections.Generic;
namespace LogRush.Original {
    public static class BossRushSlashChecks {
        public static ArenaReport Run(OriginalBattle world,BossRushHitData data){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            check(BossRushSlash.GaitPose(BossRushSlash.RunStride*.8*.5,.8)==25&&BossRushSlash.GaitPose(BossRushSlash.RunStride*.8,.8)==1,"running footsteps retain a full spatial stride at the faster travel speed");
            check(BossRushSlash.GaitPose(1.2*40,.8,true)==25,"slower AI approach uses a separate 40-tick walking half-cycle");
            foreach(double x in new[]{100.0,600,1200})foreach(double target in new[]{70.0,420,1240}){
                var a=new BossRushSlash(data);a.Start(x,349.2952544,target,.8,60,1250);double facing=a.Facing,prev=x;int total=a.Duration;double end=0;bool active=false;
                for(int tick=1;a.Playing&&tick<=total;tick++){
                    check(a.Playing&&a.Frame==tick,"rush timeline progresses once per tick");check(a.Facing==facing&&a.Y==349.2952544,"target direction locked and feet remain on floor");check(a.X>=75.24-1e-6&&a.X<=1234.76+1e-6,"rush body remains inside arena walls");check((a.X-prev)*facing<=1e-6&&Math.Abs(a.X-prev)<=BossRushSlash.SourceSpeed*.8+.001,"run moves toward locked position at bounded speed");
                    if(tick<BossRushSlash.WarningTicks)check(a.Warning&&a.X==x&&!a.Bounds.Valid,"red warning precedes movement and damage");
                    if(tick<a.SlashStart)check(!a.Bounds.Valid,"no damage during run or sword raise");
                    if(tick>=a.RaiseStart){if(end==0)end=a.X;check(a.X==end,"sword attack origin stays still after braking");}
                    if(a.Bounds.Valid)check(a.Bounds.Right-a.Bounds.Left<=140&&a.Bounds.Bottom-a.Bounds.Top<=150,"reduced crescent has bounded ground-level hit area");
                    active|=a.Bounds.Valid;check(a.PoseFrame>=1&&a.PoseFrame<=BossRushSlash.SlashPoseCount&&a.RunPose>=1&&a.RunPose<=BossRushSlash.RunPoseCount,"visual frame indices stay inside authored poses");prev=a.X;a.Tick();
                }check(!a.Playing&&active,"rush finishes and includes a real slash window");a.Cancel();check(!a.Bounds.Valid,"interruption immediately clears slash damage");
            }
            foreach(bool crosses in new[]{false,true}){
                var a=new BossRushSlash(data);a.Start(800,349.2952544,420,.8,60,1250);
                var cues=new List<BossAudioCue>();var movingAudio=new BossAttackAudio();movingAudio.StartRush(a.Duration,BossRushSlash.WarningTicks,a.RaiseStart,a.SlashStart);movingAudio.AdvanceTo(1,c=>cues.Add(c));
                bool reached=false;double frozenX=0,frozenFacing=0,lastTravel=0;int actualSlash=-1;
                for(int tick=0;tick<400&&a.Playing;tick++){
                    double target=crosses?(tick<30?420:1100):Math.Max(120,420-tick*2);
                    int prior=a.RaiseStart;double before=a.X;a.Tick(reached?(frozenX+frozenFacing*700):target,367.5);
                    if(!a.Playing)break;
                    check(Math.Abs(a.X-before)<=BossRushSlash.SourceSpeed*.8+.000001,"live pursuit never teleports on target reversal");check(a.Travel>=lastTravel,"gait follows accumulated travel even when turning");lastTravel=a.Travel;
                    if(prior!=a.RaiseStart){movingAudio.RetargetRush(a.Duration,BossRushSlash.WarningTicks,a.RaiseStart,a.SlashStart);actualSlash=a.SlashStart;}
                    movingAudio.AdvanceTo(a.Frame,c=>cues.Add(c));
                    if(!reached&&a.Frame>=a.RaiseStart){check(Math.Abs(target-a.X)<=BossRushSlash.StopDistance*.8,"sword windup starts near current player position");reached=true;frozenX=a.X;frozenFacing=a.Facing;}
                    else if(reached)check(a.X==frozenX&&a.Facing==frozenFacing,"target motion after windup cannot rotate or move active slash");
                }
                check(reached&&(crosses?frozenX>800&&frozenFacing==-1:frozenX<420),"rush follows crossing or retreating player beyond original target point");
                check(cues.FindAll(c=>c.Clip=="gog-pillar-windup").Count==1,"retiming never repeats red warning");var sounds=cues.FindAll(c=>c.Clip=="kog-dragon-slash");check(sounds.Count==1&&sounds[0].Frame==actualSlash,"sword sound follows actual proximity-triggered attack exactly once");check(cues.TrueForAll(c=>c.Clip!="rush-step"||c.Frame<actualSlash-BossRushSlash.RaiseTicks),"no footsteps after pursuit ends");
            }
            {
                var a=new BossRushSlash(data);a.Start(800,349.2952544,745,.8,60,1250);int ticks=0;bool damaged=false;
                while(a.Playing&&ticks++<400){a.Tick(745,100);damaged|=a.Bounds.Valid;}
                check(!a.Playing&&!damaged&&ticks<=BossRushSlash.WarningTicks+BossRushSlash.MaxChaseTicks,"unreachable high target times out instead of triggering distant or endless slash");
            }
            foreach(bool right in new[]{false,true}){
                world.Reset();world.ClearEnemies();world.HitDifficulty=OriginalHitDifficulty.Hardcore;double target=right?800:420;world.Player.Motor.X=target;world.Player.Motor.Y=367.5;world.UpdateBounds();var a=new BossRushSlash(data);a.Start(right?400:800,349.2952544,target,.8,60,1250);bool landed=false;while(a.Playing){landed|=a.ResolveHits(world);a.Tick();}check(landed,"grounded slash reaches the locked target at its intended stop distance in both directions");
                world.Reset();world.ClearEnemies();a.Start(right?400:800,349.2952544,target,.8,60,1250);while(a.Frame<a.SlashStart)a.Tick();world.Player.Motor.X=a.X+a.Facing*60;world.Player.Motor.Y=367.5;world.UpdateBounds();bool hitBehind=false;while(a.Playing){hitBehind|=a.ResolveHits(world);a.Tick();}check(!hitBehind,"visible trail does not create a rear-facing damage area");
            }
            foreach(bool guard in new[]{false,true}){
                world.Reset();world.ClearEnemies();world.HitDifficulty=OriginalHitDifficulty.Hardcore;var a=new BossRushSlash(data);a.Start(800,349.2952544,420,.8,60,1250);while(a.Frame<a.SlashStart)a.Tick();var hit=a.Bounds;world.Player.Motor.X=(hit.Left+hit.Right)*.5;world.Player.Motor.Y=367.5;
                if(guard){world.Player.Motor.Frame=40;world.Player.Motor.Facing=1;world.PlayerDisplay.SetState(40);}world.UpdateBounds();double hp=world.HP,sp=world.SP;check(a.ResolveHits(world),"rush slash connects with LOG player hit resolver");check(guard?world.HP==hp&&Math.Abs((sp-world.SP)-world.EffectiveMaxSP*2/3)<1e-7:world.HP<hp&&world.SP==sp,"rush slash guard costs two thirds max SP; unguarded hit only damages HP");
                check(guard?!world.Player.Motor.Knockdown:world.Player.Recovery.Phase==RecoveryPhase.Launched&&world.Player.Motor.Frame==120&&world.Player.Motor.Knockdown&&world.Player.Motor.JumpSpeed==5&&world.Player.Motor.KnockSpeed==-8,"unguarded slash launches backward into original knockdown pose; successful guard prevents launch");
                hp=world.HP;for(int n=0;n<10;n++){a.Tick();a.ResolveHits(world);}check(world.HP==hp,"one cast cannot damage repeatedly during visible slash");
                if(!guard){bool flew=false,down=false;double initialX=world.Player.Motor.X;for(int tick=0;tick<300;tick++){world.Step(0,false,false,false);flew|=world.Player.Motor.Airborne&&world.Player.Motor.X<initialX;down|=world.Player.Recovery.Phase==RecoveryPhase.Down&&world.Player.Motor.Frame==130;}check(flew&&down,"slash launch travels backward then enters original grounded knockdown animation");}
            }
            {
                world.Reset();world.ClearEnemies();world.HitDifficulty=OriginalHitDifficulty.Hardcore;var a=new BossRushSlash(data);a.Start(800,349.2952544,420,.8,60,1250);while(a.Frame<a.SlashStart)a.Tick();var hit=a.Bounds;world.Player.Motor.X=(hit.Left+hit.Right)*.5;world.Player.Motor.Y=367.5;world.Player.Motor.Frame=40;world.Player.Motor.Facing=1;world.PlayerDisplay.SetState(40);world.SP=world.EffectiveMaxSP*.5;world.UpdateBounds();double hp=world.HP,sp=world.SP;
                check(a.ResolveHits(world)&&world.HP<hp&&world.SP==sp,"half SP cannot block the two-thirds-SP slash and never goes negative");
            }
            for(int phase=1;phase<=3;phase++){
                var brain=new BossBrain(117+phase){TacticalEnabled=true,SlamEnabled=true,RushSlashEnabled=true};bool sawRush=false;int last=-1;
                for(int tick=0;tick<6000;tick++){var d=brain.Tick(800,349,420,367,false,false,.8,60,1250,false,phase);if(d.Action<0)continue;check(d.Action!=last,"tactical specials never repeat immediately");last=d.Action;sawRush|=d.Action==7;brain.Tick(800,349,420,367,true,false,.8,60,1250,false,phase);}check(sawRush,"AI can select new grounded rush at each health phase");
                brain.Reset();for(int tick=0;tick<1000;tick++){var d=brain.Tick(800,349,420,100,false,false,.8,60,1250,false,phase);check(d.Action!=7,"AI avoids grounded rush against high airborne target");}
            }
            var audio=new BossAttackAudio();audio.StartRush(130,18,75,87);var heard=new List<BossAudioCue>();for(int frame=1;frame<=130;frame++)audio.AdvanceTo(frame,c=>heard.Add(c));check(heard[0].Frame==1&&heard[0].Clip=="gog-pillar-windup","rush red warning has immediate sound");check(heard[heard.Count-1].Frame==87&&heard[heard.Count-1].Clip=="kog-dragon-slash","original dragon sword sound matches active slash");
            int lastStep=-1;foreach(var cue in heard)if(cue.Clip=="rush-step"){check(lastStep<0||cue.Frame-lastStep==24,"run footstep sounds follow the slower24tick cadence");lastStep=cue.Frame;}
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Rush timing, locked target/facing, walls, grounded movement, attack origin, damage/guard/one hit, AI phase selection and original slash audio"};
        }
    }
}


