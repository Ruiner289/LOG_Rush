using System;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        OriginalHitDifficulty bossPreviousHitDifficulty;
        bool bossInfoVisible=false,bossCameraReady;
        void UpdateBossCamera(){
            bool approach=bossEncounter.Stage==BossEncounterStage.Approach;
            double target=approach?BossApproachLayout.Camera(motor.X):battle.BossTarget==null?BossArenaLayout.Camera(motor.X):BossArenaLayout.CombatCamera(motor.X,BossPositionX);
            double next=bossCameraReady?BossArenaLayout.FollowCamera(character.CameraX,target,paused?0:Time.unscaledDeltaTime):target;
            // Preserve a visible player even during sudden knockback or reset.
            character.CameraX=System.Math.Max(0,System.Math.Min(approach?BossApproachLayout.CameraMax:BossArenaLayout.CameraMax,Math.Max(motor.X-720,Math.Min(motor.X-80,next))));
            character.CameraY=BossArenaLayout.CameraY;bossCameraReady=true;
        }
        bool bossArena;Texture2D bossBackground,bossIdle,bossMoon;
        const float BossX=800,BossScale=.8f; BossAttackPreview bossPreview; bool bossMirror,skipPreviewDelta;
        void EnterBossArena(){
            character.BossHudOffsetY=BossDevelopmentTools?0:BossPresentationLayout.HudOffsetY;bossPreviousHitDifficulty=battle.HitDifficulty;SwitchMode(false);battle.HitDifficulty=OriginalHitDifficulty.Hardcore;battle.PlayerInvulnerable=0;ApplyBossPlayerLoadout();battle.HitBlinkEnabled=false;BossArenaLayout.Apply(map);bossArena=true;bossBackground=Resources.Load<Texture2D>("BossArena/KOG_1865");bossMoon=Resources.Load<Texture2D>("BossArena/KOG_PreMoon");bossIdle=Resources.Load<Texture2D>("BossArena/GOG_Idle");InitBossRanged();InitBossTarget();InitBossLaser();InitBossPillar();InitBossBackstep();InitBossAudio();InitBossCombat();bossAiEnabled=false;ResetBossArena();InitBossEntry();BeginBossWarmup();InitBossRecords();
        }
        void ResetBossArena(){bossAchievement.BeginEncounter();bossCameraReady=false;EndBossRecord("abandoned","debug_or_encounter_reset");StopBossMusic();bossEncounter.Restart();CancelBossActions();bossBrain.Reset();bossAbilities.Reset();bossMoves.Reset();bossMirror=false;ApplyBossPlayerLoadout();
            BossArenaLayout.Apply(map);battle.Reset();battle.BeginArena(new double[0]);battle.BeginBossTarget(BossX,BossScale,BossPhaseRules.TrialBossHP,BossPhaseRules.TrialBossGuard);motor.X=BossArenaLayout.Spawn;motor.Y=BossArenaLayout.Floor-32.5;motor.Combat=0;
            BossPlayerSkills.Apply(controller,bossPlayerBow);motor.LocomotionScale=.8;cancelTrainingMask=7;
            paused=animationLab=inspector=shopOpen=autoFight=autoCounter=autoRest=false;actionInput.Release();accumulator=0;popups.Clear();
            attackPress=spinPress=upperPress=thrustPress=leftPress=rightPress=jumpReleased=false;hp=battle.HP;sp=battle.SP;mental=battle.PowerGauge;
        }
        void LeaveBossArena(){bossAchievement.BeginEncounter();CloseBossRecords("left_test_arena");character.BossHudOffsetY=0;StopBossMusic();battle.HitDifficulty=bossPreviousHitDifficulty;battle.HitBlinkEnabled=true;CancelBossActions();bossAiEnabled=false;bossBrain.Reset();bossArena=false;ReleaseBossAssets();character.CameraX=character.CameraY=0;BossArenaLayout.Restore(map);paused=false;SwitchMode(true);}
        void UpdateBossArena(){
            if(RefreshImportedBossAssets())return;
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Alpha0)){LeaveBossArena();return;}
            if(UpdateBossEntry())return;
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Backspace)){ResetBossArena();return;}
            if(Input.GetKeyDown(KeyCode.Escape))paused=!paused;
            UpdateBossPlayerEquipment();
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F4)&&!battle.BossTarget.Dead){var b=battle.BossTarget;int next=BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP)%3+1;b.Actor.Model.HP=b.Actor.Model.MaxHP*(next==1?1:next==2?.6:.3);b.BeforeHP=b.Actor.Model.HP;}
            if(Input.GetKeyUp(KeyCode.LeftArrow)||Input.GetKeyUp(KeyCode.RightArrow))motor.DirectionRelease();
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F11))bossInfoVisible=!bossInfoVisible;
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F3))diagnostics=!diagnostics;if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F9))showHitboxes=!showHitboxes;
            if(Input.GetKeyUp(KeyCode.A)||Input.GetKeyUp(KeyCode.S)||Input.GetKeyUp(KeyCode.W)||Input.GetKeyUp(KeyCode.Q)||Input.GetKeyUp(KeyCode.F)||Input.GetKeyUp(KeyCode.R))actionInput.Release();
            if(BossDevelopmentTools&&(Input.GetKeyDown(KeyCode.Home)||Input.GetKeyDown(KeyCode.End))){bool right=Input.GetKeyDown(KeyCode.End);ResetBossArena();motor.X=right?BossArenaLayout.Right-30:BossArenaLayout.Left+30;return;}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Insert)){ResetBossArena();motor.X=BossX-55;return;}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Tab))bossMirror=!bossMirror;
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F7))rangedDamage=!rangedDamage;
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F8)&&!battle.BossTarget.Dead){battle.SetBossActionInProgress(BossActionInProgress);battle.RequestBossGroggy();}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F10))laboratorySpeed=laboratorySpeed==1?.25f:1;
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Alpha7)){bossAiEnabled=!bossAiEnabled;CancelBossActions(true);bossBrain.Reset();}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F5)&&!paused&&StartBossRushSlash()){bossAiEnabled=false;bossBrain.Reset();accumulator=0;skipPreviewDelta=true;return;}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.F6)&&!paused&&StartBossSlamPreview(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))){accumulator=0;skipPreviewDelta=true;return;}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Alpha8)&&!paused&&StartBossUltimate()){bossAiEnabled=false;accumulator=0;skipPreviewDelta=true;return;}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Alpha6)&&!paused){bossAiEnabled=false;bossBrain.Reset();StartBossBackstep();accumulator=0;skipPreviewDelta=true;}
            if(paused){if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Period)){bossPreview?.Advance();TickBossBackstep();TickBossSlam();TickBossRushSlash();TickBossUltimate();TickBossRanged();}return;}
            int preview=!BossDevelopmentTools?-1:Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:Input.GetKeyDown(KeyCode.Alpha3)?2:(Input.GetKeyDown(KeyCode.Alpha4)||Input.GetKeyDown(KeyCode.Alpha9))?3:-1;
            if(preview>=0&&!bossBackstep.Playing&&StartBossAttack(preview,Input.GetKeyDown(KeyCode.Alpha9)?(bool?)false:null)){bossAiEnabled=false;bossBrain.Reset();accumulator=0;skipPreviewDelta=true;return;}
            if(BossDevelopmentTools&&Input.GetKeyDown(KeyCode.Alpha5)){bossAiEnabled=false;CancelBossActions();bossBrain.Reset();}
            ReadBossPlayerControls();
            accumulator+=skipPreviewDelta?0:Time.deltaTime*laboratorySpeed;skipPreviewDelta=false;int budget=240;while(budget-->0){double duration=battle.StepSeconds;if(accumulator<duration)break;Step();accumulator-=duration;}
        }
        string BossChargeText(int action,string name){return name+" "+bossAbilities.Count(action)+"/"+bossAbilities.Maximum(action)+" [쿨 "+bossAbilities.Cooldown(action).ToString("0.0")+" · 충전 "+bossAbilities.RechargeRemaining(action).ToString("0.0")+"]";}
        void DrawBossIdle(){
            if(bossIdle==null||DrawBossTargetPose()||DrawBossRushSlash()||DrawBossSlamPose()||DrawBossBackstep()||DrawBossUltimate())return;
            if(battle.BossTarget!=null&&battle.BossTarget.RageEntryTicks>0){DrawBossStandingFrame(0,(float)battle.BossTarget.Facing);return;}
            if(bossAudioAttack==0&&bossMelee!=null&&bossMelee.Playing){bossPreview?.DrawAtFrame(bossMelee.Frame,BossPositionX-(float)character.CameraX,BossPositionY,bossAttackFacing,BossScale);return;}
            if(bossWalking&&bossRunView!=null){bossRunView.DrawAtFrame(BossRushSlash.GaitPose(bossTravel,BossScale,true),BossPositionX-(float)character.CameraX,BossPositionY,(float)battle.BossTarget.Facing,BossScale*.5f);return;}
            int frame=0;float facing=bossPreview!=null&&bossPreview.Playing(battle.Tick)?bossAttackFacing:(motor.X<=BossPositionX?1:-1)*(bossMirror?-1:1);
            if(bossAudioAttack==1&&bossLaser!=null&&bossLaser.Playing){bossPreview?.DrawAtFrame(bossLaser.Frame,BossPositionX-(float)character.CameraX,BossPositionY,facing,BossScale);return;}
            if(bossPreview!=null&&bossPreview.Draw(battle.Tick,BossPositionX-(float)character.CameraX,BossPositionY,facing,BossScale))return;
            DrawBossStandingFrame(frame,facing);
            if(showHitboxes){float x=BossPositionX-(float)character.CameraX-19.043433f*BossScale,y=BossPositionY-64.480932f*BossScale,w=38*BossScale,h=127.861863f*BossScale;Color c=new Color(1,.4f,1);Box(new Rect(x,y,w,1),c);Box(new Rect(x,y,1,h),c);Box(new Rect(x+w,y,1,h),c);Box(new Rect(x,y+h,w,1),c);}
        }
        void DrawBossStandingFrame(int frame,float facing){
            int col=frame%7,row=frame/7;
            Matrix4x4 previous=GUI.matrix;
            // The exported canvas retains the original stand-clip origin and parent placement.
            GUI.matrix=previous*Matrix4x4.TRS(new Vector3(BossPositionX-(float)character.CameraX,BossPositionY,0),Quaternion.identity,new Vector3(facing*BossScale,BossScale,1));
            GUI.DrawTextureWithTexCoords(new Rect(-82.95f,-56.5f,109,121),bossIdle,new Rect((col*111+1)/777f,1-(row*123+122)/738f,109/777f,121/738f),true);
            GUI.matrix=previous;
        }
        void DrawBossArena(){
            if(bossEncounter.Stage==BossEncounterStage.Approach){DrawBossApproach();return;}
            float camera=(float)character.CameraX;
            var screenMatrix=GUI.matrix;
            GUI.matrix=screenMatrix*Matrix4x4.Translate(new Vector3(0,-(float)character.CameraY,0));
            // KOG last/frame296. Shift every world layer together; HUD stays in screen space.
            if(bossBackground!=null)GUI.DrawTexture(new Rect(-40.15f-camera,-194.2f,1407,818),bossBackground,ScaleMode.StretchToFill,true);
            if(bossMoon!=null)GUI.DrawTexture(new Rect(525.7f-camera,137.95f,133,133),bossMoon,ScaleMode.StretchToFill,true);
            DrawBossRageBody();DrawBossSlamColumns();DrawBossUltimateOrb();DrawBossShots();DrawBossLaser();DrawBossPillar();DrawBossMelee();
            GUI.matrix=screenMatrix;
            character.Hud.Set(hp/stats.MaxHP,sp/battle.EffectiveMaxSP,mental/100);character.DrawBattle(new Rect(0,0,800,480),battle);DrawBossTargetLabel();
            if(bossInfoVisible){Box(new Rect(10,74,340,26),new Color(0,0,0,.65f));Text(new Rect(15,76,330,25),"절므니 · 충전형 공격 AI "+(bossAiEnabled?"ON":"OFF")+" · 피격 "+(rangedDamage?"ON":"OFF"));}
            GUI.matrix=screenMatrix*Matrix4x4.Translate(new Vector3(0,-(float)character.CameraY,0));
            if(showHitboxes){Box(new Rect(60-camera,70,1,330),Color.cyan);Box(new Rect(1250-camera,70,1,330),Color.cyan);Box(new Rect(60-camera,400,1190,1),Color.cyan);var b=battle.PlayerBody;if(b.Valid){float l=(float)b.Left-camera,t=(float)b.Top,w=(float)(b.Right-b.Left),h=(float)(b.Bottom-b.Top);Box(new Rect(l,t,w,1),Color.yellow);Box(new Rect(l,t,1,h),Color.yellow);Box(new Rect(l,t+h,w,1),Color.yellow);Box(new Rect(l+w,t,1,h),Color.yellow);}}
            GUI.matrix=screenMatrix;
            if(diagnostics){Box(new Rect(420,10,370,114),new Color(0,0,0,.8f));Text(new Rect(430,15,350,105),"추적 카메라 800×480 / 60Hz\n바닥 화면320 / 월드400 · 벽60 / 1250 · x="+motor.X.ToString("0.0")+" y="+motor.Y.ToString("0.0")+"\n피격무적 "+battle.PostHitInvulnerabilityTicks+"f · 카메라 "+camera.ToString("0.0")+" · 누락 도형 "+character.MissingShapes+" · 배경 "+(bossBackground!=null?"정상":"누락")+"\n절므니 "+(bossRushSlash.Playing?"돌진 슬래시 "+bossRushSlash.Frame+" / "+bossRushSlash.Duration:bossSlam.Playing?"점프 내려찍기 "+bossSlam.Frame+" / "+BossSlamAttack.Duration+" · 기둥 "+bossSlam.Count:bossUltimate.Playing?"필살기 "+bossUltimate.Frame+" / "+bossUltimate.Duration+" · 원형 방사 "+bossUltimate.Waves+"/3":bossPreview!=null&&bossPreview.Playing(battle.Tick)?bossPreview.Status(battle.Tick):(bossWalking?"이동 "+(bossWalkTick%39+1):"대기 1")+" / "+39)+" · 80% · "+"통합"+" · 탄 "+bossRanged.Shots.Count+" / 피격 "+(rangedDamage?"ON":"OFF")+" · 이미지 "+(bossIdle!=null?"정상":"누락")+"\nAI 후딜 "+bossBrain.Rest+" · 게이지 "+bossBrain.Gauge+" · 백스텝쿨 "+bossBrain.BackstepCooldown+(bossBrain.RetreatFollowup?" · 후퇴→마공":""),tiny);}
            DrawBossPlayerSkills();
            if(BossDevelopmentTools){Box(new Rect(0,432,800,48),new Color(.02f,.025f,.035f,.93f));
            Text(new Rect(15,434,770,44),"1 근접 / 2 레이저 / 3 기둥 / 4 마공1 교대 / 9 조준연사 / 5 대기 / 6 백스텝 / 7 AI / 8 필살기 / F5 돌진 슬래시 / F6 확률 내려찍기 / Shift+F6 확정3회 / F7 피해 / F8 그로기 / Insert 근접\nA·S·W·Q 기술 / F 활 / E 마공·레이지 / 용궁 고정 / 절므니 소드 고정 / 장신구 없음 / F1 조작법 / F4 체력 단계 시험 / F11 안내 표시\n←→ 이동·두 번 질주 / Space 점프·탈출 / ↑ 가드 / ↓ 구르기 / D 사망·승리 후 입구 복귀 / 0 복귀 / Backspace 초기화 / Esc 정지",tiny);
            }
            if(bossInfoVisible){
                Box(new Rect(10,128,600,46),new Color(0,0,0,.65f));
                Text(new Rect(15,130,590,42),"충전 · "+BossChargeText(3,"마공1")+" / "+BossChargeText(1,"마공2")+" / "+BossChargeText(2,"마공3")+"\n"+BossChargeText(6,"내려찍기")+" / "+BossChargeText(5,"대형 구체")+" · 초 단위",tiny);
            }
            DrawBossEncounterOverlay();
            if(paused){Box(new Rect(245,170,310,110),new Color(0,0,0,.94f));Text(new Rect(265,185,270,40),"일시정지 · Esc로 복귀");if(Button(new Rect(265,235,270,30),"돌아가기"))paused=false;}
        }
    }
}










