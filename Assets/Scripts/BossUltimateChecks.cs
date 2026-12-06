using System;
using System.Collections.Generic;
namespace LogRush.Original {
    public static class BossUltimateChecks {
        public static ArenaReport Run(BossFanMotion fan,OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var stock=new BossAbilityStock();check(stock.TryUse(5)&&!stock.TryUse(5),"large orb is available from full health but consumes its stock");stock.Tick(20);check(stock.TryUse(5),"large orb recharges and can be reused without a health gate");
            foreach(bool kog in new[]{false,true})foreach(double facing in new[]{-1.0,1.0})foreach(double targetX in new[]{200.0,780,1200}){
                var u=new BossUltimateAttack();var shots=new BossRangedAttack(fan);u.Start(kog,800,350,facing,.8,60,1250,targetX,360);int first=0,last=0,emissions=0;double oldX=u.OrbX,oldY=u.OrbY;int duration=u.Duration,arrival=u.ArrivalFrame;
                for(int i=2;i<=duration+1;i++){
                    u.Tick();check(u.Y==350&&u.X==800,"caster remains grounded at cast origin");
                    if(u.Playing){double dx=u.OrbX-oldX,dy=u.OrbY-oldY;check(dx*dx+dy*dy<=36.000001,"main orb travels at bounded speed without teleport");oldX=u.OrbX;oldY=u.OrbY;}
                    if(i<53)check(u.Waves==0&&!u.InFlight,"charge has no flight or radial damage burst");
                    if(i==53)check(u.PoseFrame==53,"source magic1 swing launches orb");
                    if(i==92)check(u.ReleasedThisTick&&!u.Casting,"caster unlocks after original magic1 pose");
                    if(i>=arrival&&u.Playing)check(u.OrbX==u.TargetX&&u.OrbY==u.TargetY,"orb stops at fixed aimed position rather than following player");
                    if(u.WaveThisTick){if(first==0)first=i;last=i;emissions++;shots.EmitRadial(kog,u.OrbX,u.OrbY,12,u.WaveAngle,5,.8);}
                    if(i==duration)check(!u.OrbVisible,"zero-scale fade frame not rendered");
                }
                check(first==arrival&&last==arrival+72&&emissions==3&&shots.Emitted==36,"arrival triggers exactly3 radial waves, never early or continuous spray");
                foreach(var shot in shots.Shots)check(shot.Linear&&shot.Gravity==0&&shot.VisualScale==1,"normal-sized straight radial orbs replace tiny falling dust");
                check(shots.Shots[0].Rotation==0&&shots.Shots[11].Rotation==330,"first wave covers full360degrees");
                check(!u.Playing&&u.CompletedThisTick,"orb ends after last wave fade");
                u.Start(kog,800,350,facing,.8,60,1250,200,360);for(int j=0;j<100;j++)u.Tick();u.Cancel();shots.Reset();check(!u.Playing&&shots.Shots.Count==0,"cancel clears independent flight and radial shots");
            }
            var edge=new BossUltimateAttack();edge.Start(false,800,350,1,.8,60,1250,-1000,900);check(edge.TargetX>=79&&edge.TargetY<=368,"destination clamps inside arena rather than below floor");
            var near=new BossUltimateAttack();near.Start(false,800,350,1,.8,60,1250,760,338.8);check(near.ArrivalFrame==65,"point-blank orb still has minimum travel warning");
            var brain=new BossBrain();brain.BeginUltimate();check(brain.Tick(800,350,400,367,false,false,.8,60,1250).Move,"caster can resume actions independently of flying orb");
            Func<BossUltimateAttack> contact=()=>{world.Reset();world.ClearEnemies();world.UpdateBounds();var u=new BossUltimateAttack();u.Start(false,500,350,1,.8,60,1250,world.Player.Motor.X+5,world.Player.Motor.Y);while(u.Frame<u.ArrivalFrame)u.Tick();return u;};
            var hit=contact();double hp=world.HP;check(!hit.ResolveHits(world,false)&&world.HP==hp,"damage toggle suppresses main-orb contact");check(hit.ResolveHits(world)&&Math.Abs(hp-world.HP-OriginalStats.IncomingDamage(BossDamageTuning.UltimateContactRaw,world.Stats.Defense))<1e-7,"main orb itself damages through LOG defense");hp=world.HP;check(!hit.ResolveHits(world)&&world.HP==hp,"persistent main orb cannot hit repeatedly on same tick");
            hit=contact();world.PlayerInvulnerable=30;hp=world.HP;check(!hit.ResolveHits(world)&&world.HP==hp,"main orb respects standard post-hit immunity");
            hit=contact();world.Player.Motor.Frame=40;world.Player.Motor.Facing=1;world.UpdateBounds();hp=world.HP;double sp=world.SP;check(hit.ResolveHits(world)&&world.HP==hp&&world.SP<sp,"main orb is front-guardable and drains stamina");
            hit=contact();world.Player.Motor.X=hit.OrbX+hit.HitRadius+100;world.UpdateBounds();hp=world.HP;check(!hit.ResolveHits(world)&&world.HP==hp,"outside circular main-orb footprint is safe");
            var oldDifficulty=world.HitDifficulty;bool oldBlink=world.HitBlinkEnabled;
            foreach(var difficulty in new[]{OriginalHitDifficulty.Easy,OriginalHitDifficulty.Normal,OriginalHitDifficulty.Hardcore}){
                world.HitDifficulty=difficulty;world.Reset();world.ClearEnemies();world.UpdateBounds();world.HitBlinkEnabled=difficulty!=OriginalHitDifficulty.Hardcore;
                int expected=difficulty==OriginalHitDifficulty.Easy?60:difficulty==OriginalHitDifficulty.Normal?30:0;
                check(world.PostHitInvulnerabilityTicks==expected,"source difficulty hit delay "+difficulty);
                foreach(bool kog in new[]{false,true}){
                    world.Reset();world.ClearEnemies();world.UpdateBounds();var group=new BossRangedAttack(fan);group.EmitRadial(kog,world.Player.Motor.X+2,(world.PlayerBody.Top+world.PlayerBody.Bottom)/2,3,0,5,.8);hp=world.HP;group.ResolveHits(world,.8);
                    double loss=OriginalStats.IncomingDamage(BossDamageTuning.RadialRaw,world.Stats.Defense)*(expected==0?3:1);
                    check(Math.Abs(hp-world.HP-loss)<1e-7,"three touching "+(kog?"KOG":"GOG")+" orbs register "+(expected==0?"all3":"one protected hit")+" on "+difficulty);
                    check(world.PlayerInvulnerable==expected,"accepted hit uses source difficulty delay rather than visual blink switch");check(group.Shots.Count==0,"each contacted projectile consumed once");
                }
            }
            world.HitDifficulty=OriginalHitDifficulty.Hardcore;world.HitBlinkEnabled=false;
            hit=contact();hit.ResolveHits(world);hp=world.HP;for(int i=0;i<BossUltimateAttack.ContactInterval-1;i++)hit.Tick();check(!hit.ResolveHits(world)&&world.HP==hp,"persistent orb has per-attack18tick cadence, not frame spam");hit.Tick();check(hit.ResolveHits(world)&&world.HP<hp&&world.PlayerInvulnerable==0,"persistent orb repeats at18ticks with no global immunity");
            world.HitDifficulty=oldDifficulty;world.HitBlinkEnabled=oldBlink;
            world.Reset();world.ClearEnemies();return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Aimed fixed-destination main orb, bounded flight and arrival,3 full-circle waves, independent caster recovery, contact damage/guard/immunity/toggle and circular footprint."};
        }
    }
}
