using System;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    [Serializable] public sealed class BossGroggyPoses {public BossPreviewFrame[] frames;}
    public sealed partial class OriginalLab {
        Texture2D groggyGog;BossGroggyPoses groggyPoses;
        void InitBossTarget(){groggyGog=Resources.Load<Texture2D>("BossArena/GOG_Groggy");groggyPoses=JsonUtility.FromJson<BossGroggyPoses>(Resources.Load<TextAsset>("BossArena/GroggyPoses").text);}
#if UNITY_EDITOR
        public void PreviewDeferredGroggy(){UnityEditor.EditorApplication.isPaused=false;StartCoroutine(PreviewDeferredGroggyRoutine());}
        System.Collections.IEnumerator PreviewDeferredGroggyRoutine(){
            if(!bossArena)EnterBossArena();while(!bossAssetsReady)yield return null;
            ResetBossArena();while(!bossEncounter.TickIntroduction(true)){}BeginBossRecord();paused=true;bossAiEnabled=false;rangedDamage=false;showHitboxes=true;
            StartBossSlam();for(int i=0;i<40;i++){Step();yield return null;}
            battle.RequestBossGroggy();var b=battle.BossTarget;bool deferred=b.GroggyPending&&!b.Groggy;
            int ticks=0;while(!b.Groggy&&ticks++<250){Step();yield return null;}
            Debug.Log("GROGGY_PREVIEW deferred="+deferred+" entered="+b.Groggy+" duration="+b.GroggyTicks+" floor="+b.Body.Bottom+" expected="+BossArenaLayout.Floor+" x="+b.X+" y="+b.Y);
            paused=false;UnityEditor.EditorApplication.isPaused=true;
        }
#endif
        bool DrawBossTargetPose(){var target=battle.BossTarget;if(target==null)return false;if(target.Dead)return true;if(!target.Groggy)return false;
            var p=groggyPoses.frames[0];var prior=GUI.matrix;float facing=(float)target.Facing;
            GUI.matrix=prior*Matrix4x4.TRS(new Vector3(BossPositionX-(float)character.CameraX,(float)(target.Y+BossGroggyPoseSpace.FootOffsetY*BossScale),0),Quaternion.identity,new Vector3(facing*BossScale,BossScale,1));GUI.DrawTexture(new Rect(p.left,p.top,p.width,p.height),groggyGog,ScaleMode.StretchToFill,true);GUI.matrix=prior;
            if(showHitboxes){var b=target.Body;float x=(float)(b.Left-character.CameraX),y=(float)b.Top,w=(float)(b.Right-b.Left),h=(float)(b.Bottom-b.Top);Box(new Rect(x,y,w,1),Color.cyan);Box(new Rect(x,y,1,h),Color.cyan);Box(new Rect(x+w,y,1,h),Color.cyan);Box(new Rect(x,y+h,w,1),Color.cyan);}return true;
        }
        void DrawBossTargetLabel(){var b=battle.BossTarget;if(b==null)return;string state=b.Dead?"처치 완료 · Backspace 재도전":b.GroggyPending?"행동 종료 후 그로기":b.Groggy?"그로기 "+(b.GroggyTicks/60.0).ToString("0.0")+"초":"가드 게이지를 소진하면 그로기";
            if(bossInfoVisible){Box(new Rect(205,386,390,22),new Color(0,0,0,.7f));Text(new Rect(215,387,370,20),"절므니 · "+BossPhaseRules.FromHealth(b.Actor.Model.HP,b.Actor.Model.MaxHP)+"단계 · "+state+(diagnostics?" · HP "+b.Actor.Model.HP.ToString("0.0")+" / "+b.Actor.Model.MaxHP+" · 가드 "+b.Guard.ToString("0.0"):""),tiny);}
        }
    }
}

