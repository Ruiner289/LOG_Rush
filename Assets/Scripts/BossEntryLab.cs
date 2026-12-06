using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossEncounterFlow bossEncounter=new BossEncounterFlow();
        Texture2D bossEntryBackground,bossIntroBar,bossIntroNameImage,bossDeathBox,bossDeathText;
        GUIStyle bossIntroKoreanStyle,bossEntryStyle;
        bool BossCombatRunning=>bossEncounter.Stage==BossEncounterStage.Fighting;
#if UNITY_EDITOR
        public void VerifyBossRunPose(){if(!bossArena||!bossAssetsReady){Debug.LogWarning("Enter the tower and wait for assets before previewing the run pose.");return;}ResetBossArena();while(!bossEncounter.TickIntroduction(true)){}bossAiEnabled=false;rangedDamage=false;StartBossRushSlash();int target=BossRushSlash.WarningTicks+12;while(bossRushSlash.Playing&&bossRushSlash.Frame<target)TickBossRushSlash();paused=false;UnityEditor.EditorApplication.isPaused=true;Debug.Log("Daram run preview: pose "+bossRushSlash.RunPose+" frame "+bossRushSlash.Frame);}
        public void VerifyBossSlashPose(){if(!bossArena||!bossAssetsReady){Debug.LogWarning("Enter tower and wait for assets.");return;}VerifyBossRunPose();while(bossRushSlash.Playing&&bossRushSlash.Frame<bossRushSlash.SlashStart+4)TickBossRushSlash();Debug.Log("Ground slash preview: pose "+bossRushSlash.PoseFrame+" frame "+bossRushSlash.Frame);}
        public void VerifyBossProjectileCarryover(){
            if(!bossArena||!bossAssetsReady){Debug.LogWarning("Enter the tower and wait for assets before verifying projectiles.");return;}
            var checks=new System.Collections.Generic.List<string>();bool priorDamage=rangedDamage;
            try{ResetBossArena();bossAiEnabled=false;rangedDamage=false;
                foreach(bool fan in new[]{false,true})foreach(int phase in new[]{1,2,3})foreach(int next in new[]{0,1,2,3,4,5,6,7}){
                    CancelBossActions();var b=battle.BossTarget;b.Actor.Model.HP=b.Actor.Model.MaxHP*(phase==1?1:phase==2?.6:.3);
                    if(!StartBossAttack(3,fan))throw new System.InvalidOperationException("Initial magic1 rejected");
                    for(int frame=1;frame<53;frame++)bossRanged.Tick(motor.X,motor.Y,map.Left,map.Right);
                    var released=bossRanged.Shots.ToArray();if(released.Length==0)throw new System.InvalidOperationException("No projectile released");
                    bool accepted;if(next<=3)accepted=StartBossAttack(next,next==3?(bool?)!fan:null);else if(next==4){StartBossBackstep();accepted=bossBackstep.Playing;}else accepted=next==5?StartBossUltimate():next==6?StartBossSlam():StartBossRushSlash();
                    foreach(var shot in released){if(!accepted||!bossRanged.Shots.Contains(shot))throw new System.InvalidOperationException("Released shot removed by action"+next);}
                    int age=released[0].Age;bossRanged.Tick(motor.X,motor.Y,map.Left,map.Right);if(released[0].Age!=age+1)throw new System.InvalidOperationException("Released shot frozen by next action");
                    checks.Add((fan?"fan":"aimed")+" phase"+phase+" -> action"+next+" retains and advances released shots");
                }
                CancelBossActions();if(bossRanged.Shots.Count!=0)throw new System.InvalidOperationException("Full reset leaked projectiles");checks.Add("full encounter cleanup removes released shots");
                var report=new ArenaReport{passed=true,assertions=checks.Count,checks=checks.ToArray(),scope="Unity runtime attack entry methods: melee, laser, pillars, next magic1, backstep, ultimate, slam and rush slash; each magic1 pattern and health phase"};
                System.IO.File.WriteAllText("BossProjectileCarryoverVerification.json",JsonUtility.ToJson(report,true));Debug.Log("Boss projectile runtime checks passed: "+checks.Count);
            }finally{rangedDamage=priorDamage;CancelBossActions();ResetBossArena();}
        }
        public void VerifyBossIntroduction(){if(!bossArena)EnterBossArena();BeginBossIntroduction();}
        public void VerifyBossEntryDeath(){if(bossArena&&BossCombatRunning&&!battle.PlayerDead){battle.ReceivePlayerHit(9999,0,true,2,double.NaN,true);hp=battle.HP;sp=battle.SP;mental=battle.PowerGauge;}}
#endif
        void InitBossEntry(){InitBossAchievement();bossEncounter=new BossEncounterFlow();bossEntryBackground=Resources.Load<Texture2D>("BossArena/Entry/KOG_1815");bossIntroBar=Resources.Load<Texture2D>("BossArena/Entry/LOG_BossNameBar");bossIntroNameImage=Resources.Load<Texture2D>("BossArena/Entry/JEOLMEUNI");ReturnToBossApproach(BossEncounterFlow.InitialSpawn);}
        void ClearBossEntryInput(){direction=0;attackHeld=thrustHeld=upperHeld=spinHeld=jumpHeld=guardHeld=crouchHeld=bowRequest=false;attackPress=thrustPress=upperPress=spinPress=leftPress=rightPress=jumpReleased=false;actionInput.Release();motor.DirectionRelease();accumulator=0;skipPreviewDelta=true;}
        void ReturnToBossApproach(double spawn){bossCameraReady=false;CancelBossActions();bossAiEnabled=false;bossBrain.Reset();bossAbilities.Reset();bossMoves.Reset();battle.Reset();battle.BeginArena(new double[0]);BossArenaLayout.Apply(map);map.Left=BossApproachLayout.Left;map.Right=BossApproachLayout.Right;motor.X=spawn;motor.Y=BossArenaLayout.Floor-32.5;motor.Combat=0;motor.LocomotionScale=.8;BossPlayerSkills.Apply(controller,bossPlayerBow);hp=battle.HP;sp=battle.SP;mental=battle.PowerGauge;paused=false;popups.Clear();ClearBossEntryInput();}
        void BeginBossIntroduction(){Debug.Log("BossEncounter enter from x="+bossEncounter.ReturnX);ResetBossArena();bossEncounter.Restart();rangedDamage=true;bossAiEnabled=false;ClearBossEntryInput();}
        // True means this frame was fully handled before the normal combat controls.
        bool UpdateBossEntry(){
            if(bossEncounter.Stage==BossEncounterStage.Approach){
                if(Input.GetKeyDown(KeyCode.Escape))paused=!paused;
                UpdateBossPlayerEquipment();
                if(paused)return true;
                if(Input.GetKeyDown(KeyCode.D)&&bossEncounter.Enter(motor.X,!motor.Airborne)){BeginBossIntroduction();return true;}
                ReadBossPlayerControls();
                StepBossEntryTime();return true;
            }
            if(bossEncounter.Stage==BossEncounterStage.Introduction){
                if(Input.GetKeyDown(KeyCode.Escape))paused=!paused;
                if(!paused){accumulator+=Time.deltaTime;while(accumulator>=1.0/60){accumulator-=1.0/60;if(!bossAssetsReady&&bossEncounter.Frame>=BossEncounterFlow.IntroTicks-1)break;if(bossEncounter.TickIntroduction(true)){ClearBossEntryInput();bossAiEnabled=true;bossBrain.Reset();BeginBossRecord();Debug.Log("BossEncounter introduction complete; AI enabled");break;}}}return true;
            }
            if(battle.PlayerDead&&bossEncounter.Stage!=BossEncounterStage.Dead){bossEncounter.DefeatPlayer();EndBossRecord("death");Debug.Log("BossEncounter player defeated; D revival pending");bossAiEnabled=false;CancelBossActions();ClearBossEntryInput();}
            else if(bossEncounter.Stage==BossEncounterStage.Fighting&&battle.BossTarget!=null&&battle.BossTarget.Dead){bossEncounter.DefeatBoss();ShowBossAchievement();EndBossRecord("clear");bossAiEnabled=false;CancelBossActions();ClearBossEntryInput();}
            if(bossEncounter.Stage==BossEncounterStage.Dead||bossEncounter.Stage==BossEncounterStage.Cleared){
                if(Input.GetKeyDown(KeyCode.D)&&bossEncounter.Return()){ReturnToBossApproach(bossEncounter.ReturnX);Debug.Log("BossEncounter returned to approach x="+motor.X+" HP="+hp+" SP="+sp);return true;}
                if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Backspace)){BeginBossIntroduction();return true;}
                if(Input.GetKeyDown(KeyCode.Escape))paused=!paused;
                if(!paused)StepBossEntryTime();return true;
            }
            return false;
        }
        void StepBossEntryTime(){accumulator+=Time.deltaTime;int budget=8;while(accumulator>=battle.StepSeconds&&budget-->0){double dt=battle.StepSeconds;Step();if(bossEncounter.Stage==BossEncounterStage.Approach){sp=battle.SP=System.Math.Min(battle.EffectiveMaxSP,sp+battle.EffectiveMaxSP*dt/3);if(!controller.Boost.Active&&!controller.Magic.Active&&!controller.Magic2.Active&&!controller.Magic3.Active)mental=battle.PowerGauge=System.Math.Min(100,mental+100*dt/3);}bossEncounter.TickDeath();accumulator-=dt;}}
        void BossEntryStyles(){if(bossIntroKoreanStyle!=null)return;bossIntroKoreanStyle=new GUIStyle(label){fontSize=12,alignment=TextAnchor.MiddleCenter};bossEntryStyle=new GUIStyle(label){fontSize=16,alignment=TextAnchor.MiddleCenter};}
        void DrawBossApproach(){
            BossEntryStyles();
            if(bossEntryBackground!=null)GUI.DrawTexture(new Rect((float)(BossApproachLayout.BackgroundX-character.CameraX),(float)(BossApproachLayout.BackgroundY-character.CameraY),(float)BossApproachLayout.BackgroundWidth,(float)BossApproachLayout.BackgroundHeight),bossEntryBackground,ScaleMode.StretchToFill,true);
            character.Hud.Set(hp/stats.MaxHP,sp/battle.EffectiveMaxSP,mental/100);character.DrawBattle(new Rect(0,0,800,480),battle);
            DrawBossPlayerSkills();
            bool near=bossEncounter.CanEnter(motor.X,!motor.Airborne);
            Box(new Rect(472,80,316,44),new Color(0,0,0,.7f));Text(new Rect(480,84,300,36),"오른쪽 문에서 D · 입장 / F1 · 기술 안내\n입장 전 기력·멘탈 자동 회복",bossIntroKoreanStyle);
            if(near)Text(new Rect((float)(BossEncounterFlow.DoorX-character.CameraX)-100,235,200,30),"D · 입장",bossEntryStyle);
            if(paused){Box(new Rect(245,170,310,110),new Color(0,0,0,.94f));Text(new Rect(260,200,280,40),"일시정지 · Esc로 복귀",bossEntryStyle);}
        }
        void DrawBossEncounterOverlay(){
            BossEntryStyles();
            if(bossEncounter.Stage==BossEncounterStage.Introduction){float a=(float)BossEncounterFlow.IntroductionOpacity(bossEncounter.Frame);var prior=GUI.color;GUI.color=new Color(1,1,1,a);GUI.DrawTexture(new Rect(-2,130,804,145),bossIntroBar,ScaleMode.StretchToFill,true);GUI.DrawTexture(new Rect((800-bossIntroNameImage.width)*.5f,177,bossIntroNameImage.width,bossIntroNameImage.height),bossIntroNameImage,ScaleMode.StretchToFill,true);GUI.Label(new Rect(0,212,800,24),BossEncounterFlow.KoreanName,bossIntroKoreanStyle);GUI.color=prior;}
            if(bossEncounter.CanRevive){
                // GOG camera.evt: center399.975, y62.8; tbg follows text field
                // width+16, height+3. Use the original Dotum13 glyphs and gray box.
                if(bossDeathBox==null)bossDeathBox=Resources.Load<Texture2D>("BossArena/Entry/GOG_DeathBox");
                if(bossDeathText==null)bossDeathText=Resources.Load<Texture2D>("BossArena/Entry/GOG_DeathText");
                if(bossDeathBox!=null&&bossDeathText!=null){float w=bossDeathText.width,h=bossDeathText.height;
                    GUI.DrawTexture(new Rect(399.975f-(w+16)*.5f,61.3f,w+16,h+3),bossDeathBox,ScaleMode.StretchToFill,true);
                    GUI.DrawTexture(new Rect(399.975f-w*.5f,62.8f,w,h),bossDeathText,ScaleMode.StretchToFill,true);
                }
            }
            if(bossEncounter.Stage==BossEncounterStage.Cleared){Box(new Rect(0,165,800,100),new Color(0,0,0,.82f));Text(new Rect(40,181,720,64),"절므니를 쓰러뜨렸다.\nD · 입장 전 맵으로 돌아가기",bossEntryStyle);}
        }
    }
}
