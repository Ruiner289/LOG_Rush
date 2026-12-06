using System;
using System.Collections.Generic;
namespace LogRush.Original {
    public static class BossBackstepChecks {
        public static ArenaReport Run(OriginalBattle world){
            var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var hop=new BossBackstep();hop.Start(800,349,420,.8,60,1250);check(hop.Playing&&hop.Frame==1&&!hop.AirPose&&hop.Facing==1,"start crouches while facing player on left");
            bool monotonic=true;double last=800,highest=349;for(int n=0;n<BossBackstep.Duration;n++){hop.Tick();monotonic&=hop.X>=last&&hop.Y<=349;last=hop.X;highest=Math.Min(highest,hop.Y);}check(monotonic,"backward hop moves away without going below floor");check(!hop.Playing&&Math.Abs(hop.X-1136)<1e-7&&hop.Y==349,"54-tick hop lands336px behind start");check(Math.Abs(highest-(349-28.8))<1e-7,"trial low-hop peak is28.8px at80percent scale");
            hop.Start(800,349,1100,.8,60,1250);for(int n=0;n<BossBackstep.Duration;n++)hop.Tick();check(hop.Facing==-1&&Math.Abs(hop.X-464)<1e-7&&hop.Y==349,"opposite facing retreats left and lands");
            hop.Start(1230,349,420,.8,60,1250);for(int n=0;n<BossBackstep.Duration;n++)hop.Tick();check(Math.Abs(hop.X-(1250-19.05*.8))<1e-7,"right wall clamps whole body");
            hop.Start(80,349,420,.8,60,1250);for(int n=0;n<BossBackstep.Duration;n++)hop.Tick();check(Math.Abs(hop.X-(60+19.05*.8))<1e-7,"left wall clamps whole body");
            hop.Start(800,349,420,.8,60,1250);for(int n=0;n<15;n++)hop.Tick();check(hop.AirPose&&hop.Y<349,"air pose uses authored KOG airborne art during hop");double stopped=hop.X;hop.Cancel();check(!hop.Playing&&hop.Y==349&&hop.X==stopped,"interruption settles at current horizontal position");
            hop.Start(800,349,420,.8,60,1250);for(int n=0;n<BossBackstep.Duration;n++)hop.Tick();check(!hop.Playing&&hop.Y==349,"landing returns directly to idle without repeating crouch");hop.Reset();check(!hop.Playing&&hop.Frame==0,"reset removes voluntary action");
            world.Reset();BossArenaLayout.Apply((FlatOriginalMap)world.Player.Map);world.BeginBossTarget(800,.8,1000,1000);double ground=world.BossTarget.Y;world.MoveBossTarget(900,ground-20);
            check(world.BossTarget.X==900&&world.Enemy.X==900&&world.Enemy.Y==ground-20,"combat target follows voluntary body position");check(Math.Abs(world.EnemyBody.Left-(900-19.043433*.8))<1e-7&&Math.Abs(world.EnemyBody.Top-(ground-20-64.480932*.8))<1e-7,"actual collision follows shifted airborne target");
            world.Step(0,false,false,false);check(world.BossTarget.X==900&&world.Enemy.X==900&&world.Enemy.Y==ground-20,"normal combat pin preserves voluntary movement");
            world.MoveBossTarget(9999,9999);check(Math.Abs(world.BossTarget.X-(1250-19.05*.8))<1e-7&&world.BossTarget.Y==ground,"target pose clamps wall and floor");
            world.MoveBossTarget(920,ground);world.Player.Motor.X=870;world.Player.Motor.Combat=0;world.Stats.Critical=0;world.UpdateBounds();for(int n=0;n<100;n++)world.Step(0,false,false,n==0);check(world.Enemy.HP<1000,"player can damage boss after retreat");check(world.Enemy.X==920&&world.Enemy.Speed==0&&world.Enemy.JumpSpeed==0,"incoming hits still cannot knock back voluntarily moved boss");
            world.Reset();BossArenaLayout.Restore((FlatOriginalMap)world.Player.Map);
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="KOG cutscene pose adaptation;54tick/336px/28.8px trial movement, walls, facing, cancellation and relocated stationary-armor combat body. No AI or added invulnerability; pose-specific body dimensions remain pending."};
        }
    }
}
