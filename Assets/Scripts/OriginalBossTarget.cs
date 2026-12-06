using System;
using System.Linq;
namespace LogRush.Original {
    public static class BossPlayerBalance {
        public const double DashDamageScale=6,ChargeDamageScale=5.4;
        // Final sword noncritical baseline: dash400 guard, charge300 guard.
        // Guard damage is independent from HP damage and may be smaller than it.
        public const double DashGuardMultiplier=400.0/487.5,ChargeGuardMultiplier=300.0/720,DashRecoilScale=.5;
        public const double MentalPerDamage=.08,MentalPerHitCap=8,MentalPerSecondCap=20;
    }
    public static class BossPoseSpace {public const double KogY=-55.5;public static double OffsetY(bool kog)=>kog?KogY:0;}
    // Original GOG A2 frame140 body shapes4973+4974 through A2 parent(-2.05,-43.6).
    // Excludes the separate sword shape4882; keep the original horizontal origin.
    public static class BossGroggyPoseSpace {
        public const double Left=-71.85,Right=30.2,Top=-2.8,Bottom=64.8;
        public const double FootOffsetY=63.38093170365319-Bottom;
        public static FlashBounds Bounds(double x,double y,double facing,double scale){double a=x+Left*facing*scale,b=x+Right*facing*scale;return new FlashBounds{Left=Math.Min(a,b),Right=Math.Max(a,b),Top=y+(Top+FootOffsetY)*scale,Bottom=y+(Bottom+FootOffsetY)*scale,Valid=true};}
    }
    public sealed class OriginalBossTarget {
        public readonly GoblinActor Actor;public double X{get;internal set;}public double Y{get;internal set;}public readonly double Scale,MaxGuard;public double Guard,ShownHP=1,ShownGuard=1;public int GroggyTicks,GroggyEntries;public const int GroggyDuration=240;
        public bool RageUsed,RageActive,RageBurstPending;public int RageTicks,RageEntryTicks;
        public const int RageEntryDuration=36,RageDrainTicks=3600;
        public bool GroggyPending,ActionInProgress;
        public double RageNaturalGuardLoss,RageHitGuardLoss,GroggyDamageTaken;
        public double Facing=1,ActionFacing;internal double BeforeHP;internal int InitialDefeats;public bool Groggy=>GroggyTicks>0;public bool Dead=>Actor.Model.Dead;
        public FlashBounds Body {get{if(Groggy&&!Dead)return BossGroggyPoseSpace.Bounds(X,Y,Facing,Scale);return new FlashBounds{Left=X-19.043433*Scale,Right=X+18.956095*Scale,Top=Y-64.480932*Scale,Bottom=Y+63.380932*Scale,Valid=!Dead};}}
        public OriginalBossTarget(GoblinActor actor,double x,double floor,double scale,double hp,double guard,int defeats){Actor=actor;X=x;Y=floor-63.380932*scale;Scale=scale;MaxGuard=Guard=guard;InitialDefeats=defeats;actor.Model.X=X;actor.Model.Y=Y;actor.Model.HP=actor.Model.MaxHP=hp;}
    }
    public sealed partial class OriginalBattle {
        double bossGuardBonus,bossMentalDamage,bossMentalEarned;int bossMentalWindow;
        public OriginalBossTarget BossTarget{get;private set;}
        public void BeginBossTarget(double x,double scale=.8,double hp=240,double guard=40){SpawnGroup(new[]{x});bossGuardBonus=bossMentalDamage=bossMentalEarned=0;bossMentalWindow=Tick;BossTarget=new OriginalBossTarget(enemies[0],x,((FlatOriginalMap)Player.Map).Floor,scale,hp,guard,Defeats);UpdateBounds();}
        public void MoveBossTarget(double x,double y){var b=BossTarget;if(b==null||b.Dead)return;var map=(FlatOriginalMap)Player.Map;b.X=Math.Max(map.Left+19.05*b.Scale,Math.Min(map.Right-19.05*b.Scale,x));b.Y=Math.Min(map.Floor-63.380932*b.Scale,y);PinBoss();UpdateBounds();}
        bool IsBoss(GoblinActor actor)=>BossTarget!=null&&ReferenceEquals(actor,BossTarget.Actor);
        public FlashBounds ActorBody(GoblinActor actor)=>IsBoss(actor)?BossTarget.Body:Collision.Bounds(actor.Display.Root,actor.Model.X,actor.Model.Y,actor.Model.Facing,"dummy");
        public bool ActorContains(GoblinActor actor,double x,double y){if(!IsBoss(actor))return Collision.Contains(actor.Display.Root,actor.Model.X,actor.Model.Y,actor.Model.Facing,x,y,"dummy");var b=BossTarget.Body;return b.Valid&&x>=b.Left&&x<=b.Right&&y>=b.Top&&y<=b.Bottom;}
        public void SetBossActionInProgress(bool active,bool finishQueued=true){var b=BossTarget;if(b==null)return;b.ActionInProgress=active;if(finishQueued&&b.GroggyPending&&!active)EnterBossGroggy();}
        public void RequestBossGroggy(){var b=BossTarget;if(b==null||b.Dead||b.Groggy)return;b.Guard=0;b.GroggyPending=true;if(!b.ActionInProgress)EnterBossGroggy();}
        void EnterBossGroggy(){var b=BossTarget;if(b==null||b.Dead||b.Groggy)return;b.GroggyPending=false;b.Guard=0;b.GroggyTicks=OriginalBossTarget.GroggyDuration;b.GroggyEntries++;b.GroggyDamageTaken=0;b.Y=((FlatOriginalMap)Player.Map).Floor-63.380932*b.Scale;
            if(b.RageActive)Events.Add(new BattleEvent{Kind="boss-rage-end",X=b.X,Y=b.Y});b.RageActive=b.RageBurstPending=false;b.RageEntryTicks=0;
            Events.Add(new BattleEvent{Kind="boss-groggy",X=b.X,Y=b.Y});PinBoss();UpdateBounds();}
        void BossBeforeCombat(){bossGuardBonus=bossMentalDamage=0;var b=BossTarget;b.BeforeHP=Enemy.HP;if(b.RageActive&&b.RageEntryTicks>0)b.RageEntryTicks--;if(b.GroggyTicks>0&&--b.GroggyTicks==0){b.Guard=b.MaxGuard;Events.Add(new BattleEvent{Kind="boss-recover",X=b.X,Y=b.Y});}PinBoss();}
        void PinBoss(){var b=BossTarget;Enemy.X=b.X;Enemy.Y=b.Y;Enemy.Speed=Enemy.JumpSpeed=0;Enemy.Airborne=false;Enemy.Recover=-1;if(!Enemy.Dead)Enemy.State=1;if(!b.Groggy)b.Facing=b.ActionFacing!=0?Math.Sign(b.ActionFacing):Player.Motor.X<=b.X?1:-1;Enemy.Facing=b.Facing;}
        void BossAfterCombat(){var b=BossTarget;double loss=Math.Max(0,b.BeforeHP-Enemy.HP);if(b.Groggy)b.GroggyDamageTaken+=loss;if(!Enemy.Dead&&!b.Groggy&&loss>0){double oldGuard=b.Guard;b.Guard=Math.Max(0,b.Guard-loss-bossGuardBonus);if(b.RageActive)b.RageHitGuardLoss+=oldGuard-b.Guard;if(b.Guard==0)RequestBossGroggy();}
            if(b.Dead){b.GroggyPending=b.ActionInProgress=false;b.RageActive=b.RageBurstPending=false;b.RageEntryTicks=0;}
            else if(b.Groggy){if(b.RageActive)Events.Add(new BattleEvent{Kind="boss-rage-end",X=b.X,Y=b.Y});b.RageActive=false;b.RageEntryTicks=0;}
            else if(b.GroggyPending){} // Keep the current action and rage speed until it finishes.
            else if(!PlayerDead&&!b.RageUsed&&Enemy.HP*3<=Enemy.MaxHP){
                b.RageUsed=b.RageActive=b.RageBurstPending=true;b.RageTicks=0;b.RageEntryTicks=OriginalBossTarget.RageEntryDuration;b.Guard=b.MaxGuard;b.RageNaturalGuardLoss=b.RageHitGuardLoss=0;
                Events.Add(new BattleEvent{Kind="boss-rage-start",X=b.X,Y=b.Y});
            }else if(b.RageActive){
                b.RageTicks++;
                double oldGuard=b.Guard;b.Guard=Math.Max(0,b.Guard-b.MaxGuard/OriginalBossTarget.RageDrainTicks);b.RageNaturalGuardLoss+=oldGuard-b.Guard;
                if(b.Guard<=.000001)RequestBossGroggy();
            }
            if(Tick-bossMentalWindow>=60){bossMentalWindow=Tick;bossMentalEarned=0;}
            if(bossMentalDamage>0&&!PlayerDead&&!Player.Boost.Active&&(Player.Motor.Frame<220||Player.Motor.Frame>=250)){
                double gain=Math.Min(Math.Min(BossPlayerBalance.MentalPerHitCap,Math.Max(1,bossMentalDamage*BossPlayerBalance.MentalPerDamage)),Math.Max(0,BossPlayerBalance.MentalPerSecondCap-bossMentalEarned));
                double before=PowerGauge;PowerGauge=Math.Min(100,PowerGauge+gain);bossMentalEarned+=gain;
                if(PowerGauge>before)Events.Add(new BattleEvent{Kind="boss-mental-gain",Damage=PowerGauge-before,X=Player.Motor.X,Y=Player.Motor.Y});
            }
            if(Enemy.Dead){Defeats=b.InitialDefeats+1;bool found=false;Events.RemoveAll(e=>{if(e.Kind!="enemy-die")return false;if(found)return true;found=true;return false;});}
            PinBoss();b.ShownHP+=(Math.Max(0,Enemy.HP/Enemy.MaxHP)-b.ShownHP)/4;b.ShownGuard+=(b.Guard/b.MaxGuard-b.ShownGuard)/4;
        }
        // Scripted phase-transition impulse: no damage, SP cost, guard test,
        // invulnerability changes, hit popup or damage/guard telemetry.
        public bool LaunchPlayerWithoutDamage(double sourceX){
            if(PlayerDead)return false;var m=Player.Motor;
            Player.Attack.Cancel();Player.Magic.Cancel();Player.Magic2.Cancel();Player.Magic3.Cancel();Player.Bow.Active=false;Player.DashGuardReady=false;Player.Cancels.JumpReady=false;
            Player.Recovery.Hit(true,true,m.X<sourceX?-10:10,5,false);
            PlayerDisplay.SetState(m.Frame);PlayerDisplay.ApplyRecoveryPose(Player.Recovery.PoseFrame,false);
            Events.Add(new BattleEvent{Kind="boss-rage-launch",X=m.X,Y=m.Y});return true;
        }
    }
}


