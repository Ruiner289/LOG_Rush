using System;
namespace LogRush.Original {
    [Serializable] public sealed class BossAbilityRule {public int action,maximum;public double cooldownSeconds,rechargeSeconds;public string label;}
    [Serializable] public sealed class BossAbilityConfig {public BossAbilityRule[] abilities;}
    // Each ability has an independent, sequential recharge clock. Spending another
    // charge never resets a recharge already in progress. All clocks use game time.
    public sealed class BossAbilityStock {
        readonly BossAbilityRule[] rules=new BossAbilityRule[8];readonly int[] charges=new int[8];readonly double[] cooldown=new double[8],recharge=new double[8];
        public int Phase{get;private set;}=1;
        double Tempo=>1-(Phase-1)*.1;
        static bool ChargedMagic(int action)=>action==1||action==2||action==3||action==5||action==6;
        public BossAbilityStock(BossAbilityConfig config=null){
            var defaults=new[]{Rule(0,"근접",1,.8,.8),Rule(1,"마공2",2,4,12),Rule(2,"마공3",2,3.5,10),Rule(3,"마공1",3,2.2,6),Rule(4,"백스텝",1,3.5,3.5),Rule(5,"대형 구체",1,20,20),Rule(6,"내려찍기",3,5,12),Rule(7,"돌진 슬래시",1,7,7)};
            foreach(var r in defaults)rules[r.action]=r;
            if(config?.abilities!=null)foreach(var r in config.abilities)if(r!=null&&r.action>=0&&r.action<8&&r.maximum>0&&r.cooldownSeconds>=0&&r.rechargeSeconds>0)rules[r.action]=r;
            Reset();
        }
        static BossAbilityRule Rule(int action,string label,int maximum,double cd,double refill)=>new BossAbilityRule{action=action,label=label,maximum=maximum,cooldownSeconds=cd,rechargeSeconds=refill};
        public int Count(int action)=>charges[action];public int Maximum(int action)=>rules[action].maximum+(ChargedMagic(action)?Phase-1:0);
        public double CooldownSeconds(int action)=>rules[action].cooldownSeconds*Tempo;
        public double RechargeSeconds(int action)=>rules[action].rechargeSeconds*Tempo;
        public void SetPhase(int phase){phase=BossPhaseRules.Clamp(phase);if(phase==Phase)return;double before=Tempo;int[] oldMaximum=new int[8];for(int i=0;i<8;i++)oldMaximum[i]=Maximum(i);Phase=phase;
            for(int i=0;i<8;i++){cooldown[i]*=Tempo/before;charges[i]=Math.Min(charges[i],Maximum(i));if(charges[i]>=Maximum(i))recharge[i]=0;else recharge[i]=charges[i]>=oldMaximum[i]?RechargeSeconds(i):recharge[i]*Tempo/before;}
        }
        public double Cooldown(int action)=>cooldown[action];public double RechargeRemaining(int action)=>charges[action]>=Maximum(action)?0:recharge[action];
        public bool Ready(int action)=>action>=0&&action<8&&charges[action]>0&&cooldown[action]<=1e-8;
        public bool TryUse(int action)=>Use(action,false);
        public bool CanChainSlam=>charges[6]>0;
        public bool TryUseSlamFollowup()=>Use(6,true);
        public void RearmForPreview(int action){charges[action]=Maximum(action);cooldown[action]=recharge[action]=0;}
        bool Use(int action,bool slamFollowup){if(action<0||action>=8||charges[action]<=0||!slamFollowup&&cooldown[action]>1e-8)return false;bool full=charges[action]==Maximum(action);charges[action]--;cooldown[action]=CooldownSeconds(action);if(full)recharge[action]=RechargeSeconds(action);return true;}
        public void Reset(){Phase=1;for(int i=0;i<8;i++){charges[i]=Maximum(i);cooldown[i]=recharge[i]=0;}}
        public void Tick(double seconds){if(seconds<=0||double.IsNaN(seconds)||double.IsInfinity(seconds))return;for(int i=0;i<8;i++){
            cooldown[i]=Math.Max(0,cooldown[i]-seconds);if(charges[i]>=Maximum(i))continue;recharge[i]-=seconds;
            while(charges[i]<Maximum(i)&&recharge[i]<=1e-8){charges[i]++;recharge[i]+=RechargeSeconds(i);}
            if(charges[i]>=Maximum(i))recharge[i]=0;
        }}
    }
    public struct BossDecision {public bool Move,ChainSlam;public double X;public int Action;public static BossDecision Wait=>new BossDecision{Action=-1};}
    // GOG idle gauge(120, random1..3) and source walk speed form the baseline.
    // Recovery, anti-repeat and backstep policy are LOG encounter tuning.
    public sealed class BossBrain {
        readonly Random random;bool wasBusy,retreatFollowup;int meleeChain,lastSpecial=-1,specialRepeats,currentPhase=1;
        int slamChainLength,rageSlamRemaining;bool slamFollowupChecked;
        public int RageSlamRemaining=>rageSlamRemaining;
        public bool TacticalEnabled{get;set;}
        public bool SlamEnabled{get;set;}public bool RushSlashEnabled{get;set;}
        public BossAbilityStock Abilities{get;set;}public bool UltimateAvailable{get;set;}=true;
        public bool UltimateHazardActive{get;set;}
        public bool RageActive{get;set;}
        // The released orb keeps acting after the caster is free. Avoid combining
        // its radial waves with attacks that remove the player's escape routes.
        public static bool AllowedWithLargeOrb(int action,bool active)=>!active||(action!=1&&action!=6);
        bool Allowed(int action)=>AllowedWithLargeOrb(action,UltimateHazardActive);
        public bool RetreatFollowup=>retreatFollowup;
        public static int RecoveryTicks(int action){switch(action){case 1:return 42;case 2:return 48;case 3:return 36;case 4:return 30;case 5:return 0;case 6:return 48;case 7:return 42;default:return 26;}}
        public static int TacticalRecoveryTicks(int action,int phase){int ticks=RecoveryTicks(action);return ticks==0?0:Math.Max(18,(int)Math.Round(ticks*(1-(BossPhaseRules.Clamp(phase)-1)*.1)));}
        public void BeginUltimate(){LastAction=5;wasBusy=true;retreatFollowup=false;meleeChain=Gauge=0;}
        public int Rest{get;private set;}public int Gauge{get;private set;}public int GaugeStep{get;private set;}public int BackstepCooldown{get;private set;}public int LastAction{get;private set;}=-1;
        public BossBrain(int seed=1701){random=new Random(seed);Reset();}
        public void Reset(){Rest=60;Gauge=BackstepCooldown=meleeChain=specialRepeats=slamChainLength=0;slamFollowupChecked=false;rageSlamRemaining=0;lastSpecial=LastAction=-1;wasBusy=retreatFollowup=false;GaugeStep=random.Next(1,4);}
        int Special(){int slots=SlamEnabled?4:3;int slot=random.Next(1,slots+1);int next=slot==4?6:slot;if(next==lastSpecial&&specialRepeats>=2){slot=1+slot%slots;next=slot==4?6:slot;}specialRepeats=next==lastSpecial?specialRepeats+1:1;lastSpecial=next;meleeChain=0;Gauge=0;GaugeStep=random.Next(1,4);return next;}
        BossDecision Act(int action,bool chainSlam=false){if(action==6&&RageActive)rageSlamRemaining=chainSlam?Math.Max(0,rageSlamRemaining-1):random.Next(1,4)-1;else rageSlamRemaining=0;slamChainLength=action==6?(chainSlam?slamChainLength+1:1):0;slamFollowupChecked=false;LastAction=action;wasBusy=true;retreatFollowup=action==4;if(action==0)meleeChain++;else meleeChain=0;if(action==4){BackstepCooldown=TacticalEnabled?240-currentPhase*30:240;Gauge=0;}return new BossDecision{Action=action,ChainSlam=chainSlam};}
        public static int AggressiveRecoveryTicks(int action,int phase)=>action==4?2:Math.Max(8,(action==0?12:18)-(BossPhaseRules.Clamp(phase)-1)*2);
        public static int SlamFollowupChance(int completedSlams,int phase){int bonus=(BossPhaseRules.Clamp(phase)-1)*5;return completedSlams==1?35+bonus:completedSlams==2?15+bonus:0;}
        public void BeginSlamPreview(bool rage=false){Reset();RageActive=rage;Act(6);}
        public BossDecision TrySlamFollowup(int phase,bool blocked=false,bool forcePreview=false){
            if(blocked||!Allowed(6)||Abilities==null||LastAction!=6||slamFollowupChecked)return BossDecision.Wait;
            if(RageActive){slamFollowupChecked=true;return SlamEnabled&&slamChainLength<3&&(forcePreview||rageSlamRemaining>0)?Act(6,true):BossDecision.Wait;}
            slamFollowupChecked=true;int chance=SlamFollowupChance(slamChainLength,phase);
            return chance>0&&SlamEnabled&&Abilities.CanChainSlam&&(forcePreview||random.Next(100)<chance)?Act(6,true):BossDecision.Wait;
        }
        BossDecision TickCharged(double bossX,double bossY,double targetX,double targetY,double scale,double left,double right){
            double delta=targetX-bossX,distance=Math.Abs(delta);bool airborne=Math.Abs(targetY-bossY)>80*scale;
            double retreatDirection=delta<=0?1:-1,retreatEnd=Math.Max(left+19.05*scale,Math.Min(right-19.05*scale,bossX+retreatDirection*BossBackstep.SourceDistance*scale));
            bool retreatRoom=Math.Abs(retreatEnd-bossX)>=BossBackstep.SourceDistance*scale*.55;
            if(RageActive){
                if(LastAction==6&&!slamFollowupChecked){var follow=TrySlamFollowup(currentPhase);if(follow.Action>=0)return follow;}
                if(retreatFollowup)return Act(Allowed(6)&&random.Next(2)==0?6:7);
                if(!airborne&&distance<=220*scale&&retreatRoom&&Abilities.Ready(4)&&random.Next(100)<22)return Act(4);
                int pick=random.Next(100),action=distance<150*scale&&!airborne?(pick<60?0:pick<80?7:6):(pick<50?7:6);
                if(action==6&&!Allowed(6))action=7;
                if(action==LastAction&&action!=0)action=action==7?6:7;
                return Act(action);
            }
            // Followups each consume one charge; the third is less likely than the
            // second. Health increases the probability, never the three-cast limit.
            if(LastAction==6&&!slamFollowupChecked){var follow=TrySlamFollowup(currentPhase);if(follow.Action>=0)return follow;}
            // Retreat creates a ranged opening: use it before walking straight back in.
            // Check readiness at the moment of the followup, not when retreat began.
            if(retreatFollowup){
                int[] followups=airborne?new[]{3,2,6,5}:distance>180*scale?new[]{3,1,5,6}:new[]{2,0,3,6};
                int first=random.Next(followups.Length);
                for(int j=0;j<followups.Length;j++){int a=followups[(first+j)%followups.Length];if(!Allowed(a)||!Abilities.Ready(a)||a==5&&!UltimateAvailable||a==6&&!SlamEnabled)continue;return Act(a);}
                retreatFollowup=false;
            }
            int[] weights=new int[8];bool close=distance<=150*scale;
            weights[0]=close&&!airborne?meleeChain>=2?2:12:0;
            weights[1]=!close&&!airborne?distance>=420*scale?8:5:0;
            weights[2]=close||airborne?8:3;weights[3]=distance>=220*scale?10:5;
            weights[5]=UltimateAvailable?(close?2:5):0;
            weights[6]=SlamEnabled?(distance>=200*scale?8:5):0;
            weights[7]=RushSlashEnabled&&!airborne&&distance>=150*scale?9:0;
            // Close in behind a released orb instead of only alternating ranged casts.
            if((LastAction==3||LastAction==5)&&!airborne&&distance>=150*scale){weights[6]+=SlamEnabled?5:0;weights[7]+=RushSlashEnabled?7:0;}
            weights[4]=!airborne&&retreatRoom&&distance<=300*scale?(close?10:5):0;
            for(int i=0;i<8;i++)if(!Allowed(i))weights[i]=0;
            int total=0;for(int i=0;i<8;i++)if(Abilities.Ready(i)&&i!=LastAction)total+=weights[i];
            bool repeat=total==0;if(repeat)for(int i=0;i<8;i++)if(Abilities.Ready(i))total+=weights[i];
            if(total>0){int pick=random.Next(total);for(int i=0;i<8;i++){if(!Abilities.Ready(i)||!repeat&&i==LastAction)continue;pick-=weights[i];if(pick<0)return Act(i);}}
            // No ready useful skill: close the gap rather than choosing an empty slot.
            double x=Math.Max(left+19.05*scale,Math.Min(right-19.05*scale,bossX+Math.Sign(delta)*Math.Min(2.4*scale,Math.Max(0,distance-105*scale))));
            return new BossDecision{Action=-1,Move=Math.Abs(x-bossX)>.0001,X=x};
        }
        int TacticalSpecial(double distance,bool airborne,double scale){
            int[] choices=airborne?new[]{3,3,2,6}:distance<=180*scale?new[]{2,6,3}:distance>=420*scale?new[]{3,1,6}:new[]{1,3,2,6};
            if(currentPhase>=2&&SlamEnabled){var expanded=new int[choices.Length+1];Array.Copy(choices,expanded,choices.Length);expanded[choices.Length]=6;choices=expanded;}
            if(RushSlashEnabled&&!airborne&&distance>=150*scale){var expanded=new int[choices.Length+1];Array.Copy(choices,expanded,choices.Length);expanded[choices.Length]=7;choices=expanded;}
            int start=random.Next(choices.Length),selected=3;
            for(int i=0;i<choices.Length;i++){int candidate=choices[(start+i)%choices.Length];if(candidate==6&&!SlamEnabled||candidate==lastSpecial)continue;selected=candidate;break;}
            lastSpecial=selected;specialRepeats=1;meleeChain=Gauge=0;GaugeStep=random.Next(1,4);return selected;
        }
        BossDecision TickTactical(double bossX,double bossY,double targetX,double targetY,double scale,double left,double right){
            double delta=targetX-bossX,distance=Math.Abs(delta),facing=delta<=0?1:-1;
            bool airborne=Math.Abs(targetY-bossY)>80*scale;
            double retreatEnd=Math.Max(left+19.05*scale,Math.Min(right-19.05*scale,bossX+facing*BossBackstep.SourceDistance*scale));
            bool room=Math.Abs(retreatEnd-bossX)>=BossBackstep.SourceDistance*scale*.5;
            if(retreatFollowup)return Act(TacticalSpecial(distance,airborne,scale));
            Gauge+=GaugeStep;
            bool close=distance<=180*scale;
            if(meleeChain>=2||close&&!room&&meleeChain>=1){if(close&&BackstepCooldown==0&&room&&(lastSpecial<0||random.Next(100)>=25+currentPhase*10))return Act(4);return Act(TacticalSpecial(distance,airborne,scale));}
            if(distance>=420*scale||Gauge>=70-currentPhase*10)return Act(TacticalSpecial(distance,airborne,scale));
            if(distance<=150*scale&&Math.Abs(targetY-bossY)<=70*scale)return Act(0);
            double x=Math.Max(left+19.05*scale,Math.Min(right-19.05*scale,bossX+Math.Sign(delta)*Math.Min(1.5*scale,Math.Max(0,distance-100*scale))));
            return new BossDecision{Action=-1,Move=Math.Abs(x-bossX)>.0001,X=x};
        }
        public BossDecision Tick(double bossX,double bossY,double targetX,double targetY,bool busy,bool blocked,double scale,double left,double right,bool kog=false,int phase=1){
            currentPhase=BossPhaseRules.Clamp(phase);
            if(BackstepCooldown>0)BackstepCooldown--;
            if(blocked){Gauge=0;Rest=45;meleeChain=slamChainLength=0;slamFollowupChecked=true;wasBusy=retreatFollowup=false;return BossDecision.Wait;}
            if(busy){wasBusy=true;return BossDecision.Wait;}
            if(wasBusy){Rest=Abilities!=null?AggressiveRecoveryTicks(LastAction,currentPhase):TacticalEnabled?TacticalRecoveryTicks(LastAction,currentPhase):RecoveryTicks(LastAction);wasBusy=false;}
            if(Abilities!=null&&LastAction==4&&retreatFollowup&&Rest>2)Rest=2;
            if(Rest>0){Rest--;return BossDecision.Wait;}
            if(Abilities!=null)return TickCharged(bossX,bossY,targetX,targetY,scale,left,right);
            if(TacticalEnabled)return TickTactical(bossX,bossY,targetX,targetY,scale,left,right);
            double delta=targetX-bossX,distance=Math.Abs(delta),facing=delta<=0?1:-1;
            // Use the space just created by a retreat instead of immediately walking back into melee.
            if(retreatFollowup)return Act(Special());
            Gauge+=kog?1:GaugeStep;
            if(meleeChain>=2){double destination=bossX+facing*BossBackstep.SourceDistance*scale;bool room=destination>=left+19.05*scale&&destination<=right-19.05*scale;if(distance<=180*scale&&BackstepCooldown==0&&room)return Act(4);return Act(Special());}
            if(Gauge>=(kog?100:120))return Act(Special());
            if(distance<=150*scale&&Math.Abs(targetY-bossY)<=70*scale)return Act(0);
            // Approach while waiting for a special; never move an active attack's origin.
            double x=Math.Max(left+19.05*scale,Math.Min(right-19.05*scale,bossX+Math.Sign(delta)*Math.Min((kog?1:1.5)*scale,Math.Max(0,distance-100*scale))));
            return new BossDecision{Action=-1,Move=Math.Abs(x-bossX)>.0001,X=x};
        }
    }
}

