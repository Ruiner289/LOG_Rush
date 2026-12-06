using System;
using System.Collections.Generic;
using System.Linq;
using LogRush.Character;

namespace LogRush.Original {
    [Serializable] public sealed class VisualReport {public bool passed;public int assertions;public string scope;public string[] checks;}
    public static class OriginalVisualChecks {
        public static VisualReport Run(OriginalBattle world,TimelineData data,GeometryData geometry){
            int count=0;var checks=new List<string>();Action<bool,string> check=(ok,name)=>{count++;if(!ok)throw new InvalidOperationException(name);checks.Add(name);};
            var hud=new OriginalHud(data);var collision=new FlashCollision(geometry);var root=hud.Display.Root;
            Func<string,DisplayItem> item=name=>root.Children.Values.First(x=>x.Name==name);
            check(OriginalHud.X==10&&OriginalHud.Y==56,"HUD registration matches camera + stat_jib authored positions");
            check(item("player_hp_var").Matrix[4]==23.5&&item("player_hp_var").Matrix[5]==-39,"HP retains authored local offset");
            check(item("player_mental_var").Matrix[4]==52.4&&item("player_mental_var").Matrix[5]==-32.5,"stamina retains authored local offset");
            var fullHP=collision.Bounds(root,10,56,1,"player_hp_var");var fullSP=collision.Bounds(root,10,56,1,"player_mental_var");
            var hpBack=collision.Bounds(root,10,56,1,"hp_gage_back");var spBack=collision.Bounds(root,10,56,1,"mental_gage_back");
            foreach(double ratio in new[]{0.0,.2,.5,1}){
                hud.Set(ratio,ratio,1);var hp=collision.Bounds(root,10,56,1,"player_hp_var");var sp=collision.Bounds(root,10,56,1,"player_mental_var");
                check(Math.Abs(hp.Right-hp.Left-(fullHP.Right-fullHP.Left)*ratio)<1e-5&&Math.Abs(hp.Left-(33.5+(fullHP.Left-33.5)*ratio))<1e-5,"HP scales from authored registration at "+ratio);
                check(Math.Abs(sp.Right-sp.Left-(fullSP.Right-fullSP.Left)*ratio)<1e-5&&Math.Abs(sp.Left-(62.4+(fullSP.Left-62.4)*ratio))<1e-5,"stamina scales from authored registration at "+ratio);
                check(hp.Top==fullHP.Top&&hp.Bottom==fullHP.Bottom&&sp.Top==fullSP.Top&&sp.Bottom==fullSP.Bottom,"resource values never change gauge Y at "+ratio);
            }
            hud.Set(.2,.2,1);hud.Tick();check(root.Named("hp_gage_back").Playing&&root.Named("mental_gage_back").Playing,"low-resource backgrounds use native warning timelines");
            hud.Set(1,1,1);check(root.Named("hp_gage_back").Frame==1&&!root.Named("hp_gage_back").Playing&&root.Named("mental_gage_back").Frame==1,"normal resources reset warning clips to frame one");
            var back=collision.Bounds(root,10,56,1,"hp_gage_back");check(hpBack.Left==back.Left&&hpBack.Right==back.Right,"HP background geometry stays intact without overlay erasure");
            hud.Set(-2,8,1);check(item("player_hp_var").Matrix[0]==0&&item("player_mental_var").Matrix[0]==1,"out-of-range display resources are clamped");
            var meshIds=new HashSet<int>(geometry.meshes.Select(x=>x.id));Action<Clip> coverage=null;coverage=clip=>{if(!clip.Visible)return;foreach(var child in clip.Children.Values){if(child.Child!=null)coverage(child.Child);else if(!meshIds.Contains(child.Id))throw new InvalidOperationException("HUD missing shape "+child.Id);}};coverage(root);check(true,"all visible native HUD leaves have ported meshes");
            check(!root.Children.Values.Any(x=>new[]{"money_v","fps_v","o2_gage","ship_gage"}.Contains(x.Name)),"unsupported text and inactive oxygen/ship/bow widgets are excluded");
            double oldCritical=world.Stats.Critical;world.Stats.Critical=0;world.Reset();world.EnemyPassive=true;world.Enemy.X=245;world.Enemy.State=20;world.Enemy.Recover=-1;world.EnemyDisplay.SetState(20);
            for(int i=0;i<12&&!world.Effects.Any();i++)world.Step(0,false,false,i==0);
            var hit=world.Effects.First(e=>e.Display.Root.Definition.id==668);double dx=world.Enemy.X-world.Player.Motor.X,dy=world.Enemy.Y-world.Player.Motor.Y,angle=Math.Atan2(dy,dx);
            check(Math.Abs(hit.X-world.Player.Motor.X-Math.Cos(angle)*Math.Abs(dx/1.5))<1e-7&&Math.Abs(hit.Y-world.Player.Motor.Y-Math.Sin(angle)*Math.Abs(dy/1.5))<1e-7,"hit position follows mob_goble.hitting source trigonometric formula");
            check(Math.Abs(hit.Rotation-angle*180/Math.PI)<1e-7,"hit clip rotates with attacker-to-target angle");
            check(hit.Life==18&&hit.Display.Root.Frame==1,"hit1 displays frames 1 through 18 before source frame-19 removal");
            check(world.Particles.Count==1&&!world.Particles[0].Spark&&world.Particles[0].Scale==.8,"first basic strike creates one source blood particle at scale 0.8");
            for(int i=0;i<18;i++)world.Step(0,false,false,false);check(!world.Effects.Contains(hit),"hit1 is removed on its source terminal tick");
            world.Reset();world.Enemy.X=250;world.Enemy.State=20;world.Enemy.Recover=-1;world.EnemyDisplay.SetState(20);world.Player.Motor.Y=330;world.Player.Motor.Frame=70;world.Player.Motor.Airborne=true;
            for(int i=0;i<18&&!world.Effects.Any();i++)world.Step(0,false,false,i==0);
            hit=world.Effects.First(e=>e.Display.Root.Definition.id==668);check(Math.Abs(hit.Rotation)>5,"air-hit effect uses a real diagonal orientation");
            world.Reset();world.Stats.Critical=1000;world.Enemy.X=245;world.Enemy.HP=1;world.Enemy.State=20;world.Enemy.Recover=-1;world.EnemyDisplay.SetState(20);
            for(int i=0;i<12&&!world.Enemy.Dead;i++)world.Step(0,false,false,i==0);
            var critical=world.Effects.First(e=>e.Display.Root.Definition.id==1057);var boom=world.Effects.First(e=>e.Display.Root.Definition.id==1152);
            check(critical.Life==34&&critical.Rotation>=0&&critical.Rotation<360,"critical clip uses its own random rotation and frame-35 removal");
            check(boom.Life==27&&boom.Scale==.8,"death explosion retains source 0.8 scale and frame-28 removal");
            world.Stats.Critical=0;world.Reset();world.Enemy.X=255;world.Enemy.State=60;world.EnemyDisplay.SetState(60);world.EnemyDisplay.Root.Named("A1").Go(29);world.Step(0,false,true,false);
            check(world.Particles.Count>=3&&world.Particles.Count<=5&&world.Particles.All(p=>p.Spark),"front guard emits source fire_fly sparks");
            var spark=world.Particles[0];check(spark.Scale>=.5&&spark.Scale<1.5&&spark.SpeedY>=-4&&spark.SpeedY<6&&spark.SpeedX<=0,"guard particle constructor follows source ranges");
            world.ClearEnemies();world.Particles.RemoveAll(p=>p!=spark);spark.X=300;spark.Y=399;spark.Scale=1;spark.SpeedX=1;spark.SpeedY=-3;spark.Gravity=.25;spark.Initialised=true;world.Step(0,false,false,false);
            check(Math.Abs(spark.SpeedY-2.275)<1e-7&&spark.X==300&&spark.Y==402,"guard spark reflects from source point probes with factor -0.7");
            check(spark.DrawScale==1&&Math.Abs(spark.Scale-.98)<1e-7,"guard spark shrinks by 0.02 after setting visible scale");
            world.Reset();world.Enemy.X=245;world.Enemy.State=20;world.Enemy.Recover=-1;world.EnemyDisplay.SetState(20);for(int i=0;i<12&&world.Particles.Count==0;i++)world.Step(0,false,false,i==0);
            var blood=world.Particles[0];world.ClearEnemies();blood.X=300;blood.Y=399;blood.SpeedY=-3;world.Step(0,false,false,false);
            check(blood.Settled&&blood.Display.Root.Frame>=10&&blood.Display.Root.Frame<=12&&blood.SpeedX==0&&blood.SpeedY==0,"blood contacts become one of source stain frames 10 to 12");
            for(int i=0;i<89;i++)world.Step(0,false,false,false);check(world.Particles.Contains(blood),"blood stain remains for 89 settled ticks");world.Step(0,false,false,false);check(!world.Particles.Contains(blood),"blood stain is removed after 90 settled ticks");
            world.Stats.Critical=oldCritical;world.EnemyPassive=false;world.Reset();check(world.Effects.Count==0&&world.Particles.Count==0,"reset clears every visual effect");
            return new VisualReport{passed=true,assertions=count,checks=checks.ToArray(),scope="SWF-authored HUD placements and scaleX behavior; mob_goble hit anchors/rotation; native effect removal frames; bleeding and fire_fly source physics on the flat arena. Does not claim filter, full-screen flash, camera-shake or pixel parity. Cosmetic random draws are isolated from gameplay random state."};
        }
    }
}
