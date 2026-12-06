using System;
using System.Collections.Generic;
using System.Linq;
using LogRush.Character;

namespace LogRush.Original {
    public enum RunPhase { Ready,Fighting,Maintenance,Complete,Defeated }
    public sealed class RunDrop {
        public string Item;public CharacterPlayer Display;public double X,Y,Speed,JumpSpeed;public int Gold;
    }
    // New mode rules live here; source combat and food formulas remain in their original subsystems.
    public sealed class OriginalRun {
        readonly TimelineData timelines;readonly IOriginalMap map;Random random;
        public readonly OriginalBattle Battle;public readonly CharacterPlayer Merchant;
        public readonly List<RunDrop> Drops=new List<RunDrop>();
        public RunPhase Phase {get;private set;}public int Round {get;private set;}
        public int Gold {get;private set;}public int Seed {get;private set;}public double Mental {get=>Battle.PowerGauge;set=>Battle.PowerGauge=value;}
        public const int RoundCount=3;public readonly int[] Stock=new int[3];
        public static readonly int[] Prices={10,15,35};
        public static readonly string[] FoodIds={"muk2","muk3","muk4"};
        public double MerchantX=180,MerchantY;public string Message="";
        public bool MerchantVisible=>Phase==RunPhase.Maintenance;
        public bool NearMerchant=>MerchantVisible&&Math.Abs(Battle.Player.Motor.X-MerchantX)<90&&!Battle.Player.Motor.Airborne;
        public OriginalRun(OriginalBattle battle,TimelineData timelines,IOriginalMap map){
            Battle=battle;this.timelines=timelines;this.map=map;Merchant=new CharacterPlayer(timelines,4854);
            var bounds=Battle.Collision.Bounds(Merchant.Root,0,0,1,"dummy");MerchantY=400-bounds.Bottom-.25;
        }
        public void Reset(int seed){Battle.Player.Magic.BaseLevel=0;Battle.Player.Bow.Type=0;Battle.Player.Recovery.EscapeTrained=false;Battle.Player.Cancels.ClearTraining();Battle.Player.ThrustLevel=0;Battle.Player.DashLevel=0;Battle.Player.UpperLevel=0;Battle.Player.SpinLevel=0;Battle.Player.DiveLevel=0;Battle.Player.ChargeLevel=0;Battle.Player.Motor.RushLearned=false;Seed=seed;random=new Random(seed);Battle.Reseed(seed);Battle.Reset();Battle.ClearEnemies();Battle.UpdateBounds();Round=0;Gold=30;Mental=100;Drops.Clear();Array.Clear(Stock,0,3);Phase=RunPhase.Ready;Message="정비 후 직접 출발하는 일반 라운드 시연";}
        public bool StartNext(){
            if((Phase!=RunPhase.Ready&&Phase!=RunPhase.Maintenance)||Battle.PlayerDead)return false;
            Round++;var positions=new double[Round];for(int i=0;i<Round;i++)positions[i]=Round==1?500:390+i*145+random.Next(-20,21);
            Battle.BeginArena(positions);Phase=RunPhase.Fighting;Message="라운드 "+Round+" · 고블린 "+Round+"마리";return true;
        }
        public bool BuyFood(int index){
            if(!NearMerchant||index<0||index>=3||Stock[index]<=0||Gold<Prices[index]||Battle.PlayerDead)return false;
            Gold-=Prices[index];Stock[index]--;AddDrop(FoodIds[index],MerchantX,MerchantY,MerchantX>Battle.Player.Motor.X?5:-5,4);
            Message="음식을 던졌습니다. 상점을 닫고 다가가 주워 드세요.";return true;
        }
        void AddDrop(string item,double x,double y,double speed,double jump,int gold=0){
            var display=new CharacterPlayer(timelines,1021);display.Root.Go(display.Root.Label(item=="money"?"don1":item));display.Root.Visible=true;display.Root.Playing=false;
            Drops.Add(new RunDrop{Item=item,Display=display,X=x,Y=y,Speed=speed,JumpSpeed=jump,Gold=gold});
        }
        public void Step(int direction,bool jump,bool guard,bool attack,bool released=false,bool crouchHeld=false,bool thrust=false,bool attackHeld=false,bool upper=false,bool spin=false,bool bowHeld=false,bool bowCancel=false,bool boostHeld=false){
            if(Phase==RunPhase.Ready){Battle.Events.Clear();return;}
            bool movable=Phase==RunPhase.Fighting||Phase==RunPhase.Maintenance;
            Battle.Step(movable?direction:0,movable&&jump,movable&&guard,movable&&attack,released,movable&&crouchHeld,movable&&thrust,movable&&attackHeld,movable&&upper,movable&&spin,movable&&bowHeld,bowCancel,movable&&boostHeld);
            foreach(var evt in Battle.Events.ToArray())if(evt.Kind=="enemy-die")AddDrop("money",evt.X,evt.Y,evt.SpeedX,evt.SpeedY,30);
            if(Battle.PlayerDead){Phase=RunPhase.Defeated;Message="쓰러졌습니다. 새 도전으로 다시 시작하세요.";}
            else if(Phase==RunPhase.Fighting&&Battle.AllEnemiesDefeated){
                Phase=Round==RoundCount?RunPhase.Complete:RunPhase.Maintenance;
                Stock[0]=2;Stock[1]=Stock[2]=1;Message=Phase==RunPhase.Complete?"일반 라운드 시연 완료 · 보스전은 다음 구현 대상":"정비 시간 · 왼쪽 상인에게 D / 다음 라운드는 직접 시작";
            }
            if(MerchantVisible)Merchant.Root.Tick();
            TickDrops();
        }
        void TickDrops(){
            foreach(var drop in Drops.ToArray()){
                drop.Display.Root.Tick();drop.X+=drop.Speed;drop.Y-=drop.JumpSpeed;drop.X=Math.Max(20,Math.Min(780,drop.X));
                if(map.Point(drop.X,drop.Y+20))drop.Speed=0;else drop.JumpSpeed-=.3;
                var local=Battle.Collision.Bounds(drop.Display.Root,0,0,1,"dummy");double cx=(local.Left+local.Right)/2,half=(local.Right-local.Left)/2;
                for(int i=0;i<20;i++){if(map.Point(drop.X+cx+half,drop.Y)){drop.X-=.25;if(drop.Speed>0)drop.Speed*= -.5;}else if(map.Point(drop.X+cx-half,drop.Y)){drop.X+=.25;if(drop.Speed<0)drop.Speed*= -.5;}else break;}
                for(int i=0;i<20;i++){if(map.Point(drop.X,drop.Y+18)){drop.Y-=.25;drop.JumpSpeed=0;}else if(map.Point(drop.X,drop.Y-18)){drop.Y+=.25;drop.JumpSpeed=0;}else break;}
                var bounds=Battle.Collision.Bounds(drop.Display.Root,drop.X,drop.Y,1,"dummy");
                if(!Battle.PlayerDead&&drop.Speed==0&&bounds.Intersects(Battle.PlayerBody)){
                    if(drop.Item=="money")Gold+=drop.Gold;else {double gauge=Mental;OriginalStats.Food(drop.Item,Battle.Stats.MaxHP,ref Battle.HP,ref gauge);Mental=gauge;}
                    Battle.Events.Add(new BattleEvent{Kind="pickup",Sound=drop.Item=="money"?"coin":"pickup",X=drop.X,Y=drop.Y-20,Damage=drop.Item=="money"?drop.Gold:0});Drops.Remove(drop);
                }
            }
        }
    }
}
