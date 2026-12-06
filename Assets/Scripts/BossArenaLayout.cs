using System;
using System.Collections.Generic;
namespace LogRush.Original {
    // Stage-one flat test envelope. KOG's defeat-time terrain change is deliberately separate.
    public static class BossArenaLayout {
        public const double Floor=400,Left=60,Right=1250,Spawn=420;
        // View offset only: retain source collision/attack coordinates at floor400.
        public const double CameraY=80;
        public const double ViewWidth=800,CameraMax=Right+Left-ViewWidth;
        public static double Camera(double x)=>ClampCamera(x-ViewWidth/2);
        public static double ClampCamera(double x)=>Math.Max(0,Math.Min(CameraMax,x));
        public static double CombatCamera(double playerX,double bossX){
            double center=(playerX+bossX)/2-ViewWidth/2;
            return ClampCamera(Math.Max(playerX-680,Math.Min(playerX-120,center)));
        }
        public static double FollowCamera(double current,double target,double dt)=>ClampCamera(current+(target-current)*(1-Math.Exp(-Math.Max(0,dt)/.12)));
        public static void Apply(FlatOriginalMap map){map.Floor=Floor;map.Left=Left;map.Right=Right;map.ClosedSides=true;}
        public static void Restore(FlatOriginalMap map){map.Floor=400;map.Left=15;map.Right=785;map.ClosedSides=false;}
    }
    [Serializable] public sealed class ArenaReport {public bool passed;public int assertions;public string scope;public string[] checks;}
    public static class BossArenaChecks {
        public static ArenaReport Run(OriginalBattle battle){var checks=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var map=(FlatOriginalMap)battle.Player.Map;BossArenaLayout.Apply(map);battle.Reset();battle.BeginArena(new double[0]);battle.Player.Motor.X=BossArenaLayout.Spawn;
            check(BossArenaLayout.Camera(60)==0,"camera clamps at left world edge");
            check(BossArenaLayout.Camera(600)==200,"camera tracks middle world position");
            check(BossArenaLayout.Camera(1250)==510,"camera clamps at right world edge");
            var arrow=new OriginalArrow{X=1100,Y=200,StageRight=1280};arrow.Tick(map);check(!arrow.Removed,"wide-stage arrow survives beyond old800 cutoff");
            check(battle.Enemies.Count==0,"arena contains no placeholder enemies");
            check(!map.Point(400,399)&&map.Point(400,400),"floor collision is at400");
            for(int i=0;i<500;i++)battle.Step(1,false,false,false);
            check(battle.Player.Motor.X<=BossArenaLayout.Right-13&&battle.Player.Motor.X>=BossArenaLayout.Right-20,"right wall contains movement");
            for(int i=0;i<500;i++)battle.Step(-1,false,false,false);
            check(battle.Player.Motor.X>=BossArenaLayout.Left+13&&battle.Player.Motor.X<=BossArenaLayout.Left+20,"left wall contains movement");
            battle.Player.Reset();battle.Player.Motor.X=400;double ground=battle.Player.Motor.Y,min=ground;
            for(int i=0;i<100;i++){battle.Step(0,i<8,false,false,i==8);min=Math.Min(min,battle.Player.Motor.Y);}
            check(ground-min>100,"source jump arc remains available");
            check(!battle.Player.Motor.Airborne&&Math.Abs(battle.Player.Motor.Y-ground)<1,"jump lands on arena floor");
            battle.Player.Reset();battle.Player.Motor.X=BossArenaLayout.Right-70;
            for(int i=0;i<80;i++)battle.Step(1,false,false,false,false,i<34);
            check(battle.Player.Motor.X<BossArenaLayout.Right,"roll cannot leave right wall");
            BossArenaLayout.Restore(map);battle.Reset();
            check(map.Left==15&&map.Right==785&&map.Floor==400,"leaving arena restores regular map bounds");
            check(battle.Enemies.Count>0,"regular enemy spawning still works");
            return new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Stage-one empty boss arena: source player movement, jump, roll, walls and regular map restoration. Boss actor and KOG defeat-time terrain are not implemented."};
        }
    }
}
