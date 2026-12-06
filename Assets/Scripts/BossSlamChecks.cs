using System;
using System.Collections.Generic;
namespace LogRush.Original {
    public static class BossSlamChecks {
        public static ArenaReport Run(OriginalBattle world){var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            foreach(int phase in new[]{1,2,3})foreach(double target in new[]{65.0,420,1100,1245}){
                var a=new BossSlamAttack();a.Start(800,349.2952544,1,.8,phase,60,1250);
                while(a.Frame<BossSlamAttack.Takeoff)a.Tick(target);
                double locked=a.TargetX;check(locked>=75.24&&locked<=1234.76,"landing respects boss body walls");
                while(a.Frame<BossSlamAttack.Impact){a.Tick(700);check(a.TargetX==locked,"moving player cannot redirect locked dive");check(a.Y<=349.2952544,"jump never crosses ground");if(a.Frame<BossSlamAttack.Impact)check(!a.PillarsVisible&&a.ColumnAge(0)<0,"no pillar visuals while descending");check(a.PoseFrame<=100,"body pose never includes native A3 pillar-effect frames");}
                check(Math.Abs(a.X-locked)<1e-7&&a.ImpactThisTick,"slam reaches snapshot exactly on impact tick");
                check(a.Count==3+phase*2,"phase adds symmetric pair: 5/7/9");
                while(a.Frame<BossSlamAttack.PillarStart){check(!a.PillarsVisible&&a.PoseFrame==100&&a.ColumnAge(0)<0&&a.Y==349.2952544,"landed sword pose is visible before any pillar starts");for(int col=0;col<a.Count;col++)check(!a.ColumnBounds(col).Valid,"no pillar damage during landing delay");a.Tick(900);}
                check(a.PillarsVisible&&a.ColumnAge(0)==0&&a.ColumnAge(1)==-BossSlamAttack.PairDelay,"center starts after landing delay, followed by symmetric pairs");
                for(int ring=1;ring<=a.Count/2;ring++){check(Math.Abs(a.ColumnX(ring*2-1)+a.ColumnX(ring*2)-2*locked)<1e-7,"pairs mirror the fixed impact center");check(a.Spacing<88.88*.8,"column hit cores overlap in a dense cluster");}
                int[] seen=new int[a.Count];while(a.Playing){for(int i=0;i<a.Count;i++)if(a.ColumnAge(i)==0)seen[i]++;a.Tick(900);}
                foreach(int n in seen)check(n==1,"each column starts once");check(!a.ColumnBounds(0).Valid,"finished attack removes hits");
            }
            var pose=new BossSlamAttack();pose.Start(800,349.2952544,1,.8,1,60,1250);
            for(int tick=1;tick<BossSlamAttack.Takeoff;tick++){check(pose.Warning&&pose.PoseFrame==1&&!pose.AirPose&&pose.Y==349.2952544,"red warning keeps the grounded idle pose");pose.Tick(420);}
            while(pose.Frame<BossSlamAttack.RaiseSword){check(pose.AirPose&&!pose.Warning,"rise uses original backstep air pose without red overlay");pose.Tick(420);}
            check(!pose.AirPose&&pose.PoseFrame==68,"sword lift starts near jump apex");
            while(pose.Frame<BossSlamAttack.Dive)pose.Tick(420);
            check(pose.PoseFrame==80&&pose.Y<349.2952544,"descent begins with sword raised overhead");
            while(pose.Frame<BossSlamAttack.Impact)pose.Tick(420);
            check(pose.PoseFrame==100&&pose.ImpactThisTick,"downward sword planting pose matches landing hit");
            check(BossSlamAttack.Dive-BossSlamAttack.Takeoff==28&&BossSlamAttack.Impact-BossSlamAttack.Dive==12,"rise timing is retained while descent is shortened to12ticks");
            check(BossSlamAttack.PillarStart-BossSlamAttack.Impact==6,"first eruption starts six ticks after sword impact");
            var slam=new BossSlamAttack();slam.Start(800,349.2952544,1,.8,3,60,1250);while(slam.Frame<BossSlamAttack.Takeoff+12)slam.Tick(420);slam.Cancel();check(!slam.Playing&&!slam.ColumnBounds(0).Valid,"air interruption cancels body and column damage");
            var previous=world.HitDifficulty;world.HitDifficulty=OriginalHitDifficulty.Hardcore;world.Reset();world.ClearEnemies();world.Player.Motor.X=420;slam.Start(800,349.2952544,1,.8,3,60,1250);while(slam.Frame<BossSlamAttack.Impact)slam.Tick(420);
            world.PlayerBody=slam.ImpactBounds;double hp=world.HP;slam.ResolveHits(world,true);check(world.HP<hp,"landing strike damages overlapping player");hp=world.HP;slam.ResolveHits(world,true);check(world.HP==hp,"overlapping columns do not multiply same-tick landing damage");
            while(slam.Frame<BossSlamAttack.Impact+12)slam.Tick(900);world.PlayerBody=slam.ColumnBounds(0);slam.ResolveHits(world,true);check(world.HP<hp,"sustained column can hit again after12 ticks");hp=world.HP;slam.Tick(900);slam.ResolveHits(world,false);check(world.HP==hp,"damage toggle disables new attack");
            var ai=new BossBrain{SlamEnabled=true};bool found=false;int action=-1,remaining=0;for(int t=0;t<10000;t++){bool busy=remaining-->0;var d=ai.Tick(800,349,70,367,busy,false,.8,60,1250);if(d.Action>=0){action=d.Action;remaining=action==6?BossSlamAttack.Duration:100;found|=action==6;}}
            check(found,"merged automatic AI selects jump slam");world.HitDifficulty=previous;world.Reset();world.ClearEnemies();
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Jump slam fixed target, sprite phase timing, symmetric dense5/7/9 columns, cancellation, damage cadence and merged AI"};
        }
    }
}
