using System;
using System.Collections.Generic;
using System.Linq;

namespace LogRush.Original {
    [Serializable] public sealed class RunReport {public bool passed;public int assertions,combatTicks,combatKills;public double combatHP;public string scope;public string[] checks;}
    public static class RunSmoke {
        public static RunReport Run(OriginalRun run){
            var world=run.Battle;var checks=new List<string>();int assertions=0;
            Action<bool,string> check=(ok,name)=>{assertions++;if(!ok)throw new InvalidOperationException("Run check: "+name);checks.Add(name);};
            Action clear=()=>{foreach(var actor in world.Enemies){actor.Model.HP=0;actor.Model.Dead=true;}run.Step(0,false,false,false);};
            Action collect=()=>{for(int i=0;i<180;i++)run.Step(0,false,false,false);foreach(var drop in run.Drops.ToArray()){world.Player.Motor.X=drop.X;world.UpdateBounds();run.Step(0,false,false,false);}};
            run.Reset(211);double max=world.Stats.MaxHP;for(int i=0;i<120;i++)run.Step(1,false,false,true);
            check(run.Phase==RunPhase.Ready&&world.Enemies.Count==0&&run.Round==0,"ready screen never auto-starts");
            check(run.Gold==30&&run.StartNext()&&world.LivingEnemyCount==1,"manual first round and initial funds");
            check(!run.StartNext()&&!run.BuyFood(0),"cannot skip a fight or purchase during combat");
            world.HP=max/2;clear();check(run.Phase==RunPhase.Maintenance&&run.Round==1,"clear enters maintenance");
            for(int i=0;i<600;i++)run.Step(0,false,false,false);
            check(run.Round==1&&run.Phase==RunPhase.Maintenance&&world.HP==max/2,"maintenance waits indefinitely without free healing");
            world.Player.Motor.X=run.MerchantX;world.UpdateBounds();
            check(!run.BuyFood(-1)&&!run.BuyFood(3),"invalid product indexes rejected");
            int gold=run.Gold,stock=run.Stock[2];check(!run.BuyFood(2)&&run.Gold==gold&&run.Stock[2]==stock,"insufficient funds preserves money and stock");
            check(run.BuyFood(0)&&run.Gold==20&&run.Stock[0]==1&&run.Drops.Count==1&&world.HP==max/2,"successful purchase creates a drop without immediate healing");
            var apple=run.Drops[0];world.Player.Motor.X=apple.X;world.UpdateBounds();run.Step(0,false,false,false);
            check(run.Drops.Count==1,"moving food cannot be collected before it settles");
            collect();check(run.Drops.Count==0&&Math.Abs(world.HP-max*.7)<1e-7,"settled native food dummy picks up and restores 20 percent");
            run.Mental=40;world.Player.Motor.X=run.MerchantX;world.UpdateBounds();check(run.BuyFood(1),"grape purchase available during maintenance");collect();
            check(Math.Abs(world.HP-max*.9)<1e-7&&run.Mental==65,"grape applies source 20 percent HP and 25 mental");
            world.Player.Motor.X=run.MerchantX;world.UpdateBounds();gold=run.Gold;check(!run.BuyFood(1)&&run.Gold==gold,"out-of-stock purchase is atomic");
            double carried=world.HP;check(run.StartNext()&&world.LivingEnemyCount==2&&world.HP==carried&&run.Gold==gold,"round two carries HP and currency");
            world.Enemies[0].Model.Dead=true;world.Enemies[0].Model.HP=0;run.Step(0,false,false,false);check(run.Phase==RunPhase.Fighting&&world.LivingEnemyCount==1,"partial clear cannot finish multi-enemy round");
            clear();check(run.Stock[0]==2&&run.Stock[1]==1,"new maintenance replenishes per-visit stock");
            check(run.StartNext()&&world.LivingEnemyCount==3,"manual round three spawns three actors");clear();
            check(run.Phase==RunPhase.Complete&&!run.StartNext(),"third clear completes trial without inventing a boss or round four");
            run.Reset(271);run.StartNext();var first=world.Enemies.Select(e=>new[]{e.Model.X,e.Model.HP,e.Model.MoveSpeed}).ToArray();run.Reset(271);run.StartNext();
            check(first.Zip(world.Enemies,(a,b)=>a[0]==b.Model.X&&a[1]==b.Model.HP&&a[2]==b.Model.MoveSpeed).All(x=>x),"same seed reproduces spawn stats");
            world.HP=0;run.Step(0,false,false,false);check(run.Phase==RunPhase.Defeated&&!run.StartNext()&&!run.BuyFood(0),"death prevents advance and purchases");
            run.Reset(211);check(world.HP==max&&run.Drops.Count==0&&run.Gold==30&&world.Defeats==0,"restart clears drops, money, kills and restores HP");
            // Put two passive source actors in a single sword swing. No damage/stat boost is used.
            world.SpawnGroup(new[]{245.0,258.0});world.EnemyPassive=true;
            foreach(var actor in world.Enemies){actor.Model.State=20;actor.Model.Recover=-1;actor.Display.SetState(20);}
            int hits=0;for(int i=0;i<20;i++){world.Step(0,false,false,i==0);hits+=world.Events.Count(e=>e.Kind=="enemy-hit");}
            check(hits==2&&world.Enemies.All(e=>e.Model.HP<e.Model.MaxHP),"one active swing hits both actors exactly once");
            world.Reset();world.SpawnGroup(new[]{245.0,258.0});world.PlayerInvulnerable=30;double hp=world.HP;
            foreach(var actor in world.Enemies){actor.Model.State=60;actor.Display.SetState(60);actor.Display.Root.Named("A1").Go(29);}
            world.Step(0,false,false,false);check(world.HP==hp,"player invulnerability protects against both overlapping actors");
            world.Reset();world.SpawnGroup(new[]{245.0,258.0});hp=world.HP;
            foreach(var actor in world.Enemies){actor.Model.State=60;actor.Display.SetState(60);actor.Display.Root.Named("A1").Go(29);}
            world.Step(0,false,false,false);check(world.Events.Count(e=>e.Kind=="player-hit")==1&&Math.Abs(world.HP-(hp-OriginalStats.IncomingDamage(20,world.Stats.Defense)))<1e-7,"simultaneous enemy strikes deal one hit before global invulnerability");
            world.EnemyPassive=false;run.Reset(211);int ticks=0;
            // Full three-wave playthrough using the unchanged base weapon, HP and physical combat.
            for(int round=1;round<=3;round++){
                check(run.StartNext(),"playthrough manually starts round "+round);
                for(int i=0;i<6000&&run.Phase==RunPhase.Fighting;i++){
                    world.SelectNearest();double distance=world.Enemy.X-world.Player.Motor.X;
                    run.Step(Math.Abs(distance)>48?Math.Sign(distance):0,false,false,world.Player.Attack.ComboWindow||!world.Player.Attack.Active&&i%35==0);ticks++;
                }
                check(!world.PlayerDead&&run.Phase==(round==3?RunPhase.Complete:RunPhase.Maintenance),"base equipment survives and clears round "+round);
                if(round<3){collect();world.Player.Motor.X=run.MerchantX;world.UpdateBounds();double before=world.HP;if(world.HP<max&&run.Gold>=10){check(run.BuyFood(0),"playthrough purchases food after round "+round);collect();check(world.HP>before,"playthrough physically picks up food after round "+round);}}
            }
            check(world.Defeats==6,"full playthrough kills exactly six enemies");
            int drops=run.Drops.Count;run.Step(0,false,false,false);check(run.Drops.Count<=drops,"death rewards cannot duplicate on later ticks");
            int kills=world.Defeats;double finalHP=world.HP;
            run.Reset(211);run.StartNext();world.EnemyPassive=true;world.Enemy.HP=1;world.Enemy.X=245;world.Enemy.State=20;world.Enemy.Recover=-1;world.EnemyDisplay.SetState(20);
            for(int i=0;i<30&&run.Phase==RunPhase.Fighting;i++)run.Step(0,false,false,i==0);
            check(run.Drops.Count==1&&run.Drops[0].Gold==30&&run.Gold==30,"source goblin drops 30 physical gold instead of crediting instantly");collect();
            check(run.Gold==60&&run.Drops.Count==0,"coin pickup credits exactly once");for(int i=0;i<60;i++)run.Step(0,false,false,false);check(run.Gold==60,"collected coin does not respawn");
            world.EnemyPassive=false;run.Reset(211);
            return new RunReport{passed=true,assertions=assertions,combatTicks=ticks,combatKills=kills,combatHP=finalHP,checks=checks.ToArray(),scope="New three-round mode transitions, purchases, native drops and multi-actor combat. Transition fixtures mark actors dead; a separate unchanged-base-equipment playthrough defeats all six via actual sword collision. Prices and stock are provisional mode rules, not original shop balance."};
        }
    }
}
