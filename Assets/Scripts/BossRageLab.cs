using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        RenderTexture bossRagePose,bossRageTrail,bossRageSpare,bossRageBlurA,bossRageBlurB;
        Material bossRageStep,bossRageBlur,bossRageComposite;Mesh bossRageQuad;int bossRageVisualTick=-1;double bossRageCameraX,bossRageCameraY;
        AudioClip bossRageBurstClip;
#if UNITY_EDITOR
        public void PreviewBossRage(){UnityEditor.EditorApplication.isPaused=false;StartCoroutine(PreviewBossRageRoutine());}
        System.Collections.IEnumerator PreviewBossRageRoutine(){
            if(!bossArena)EnterBossArena();while(!bossAssetsReady)yield return null;
            ResetBossArena();while(!bossEncounter.TickIntroduction(true)){}BeginBossRecord();paused=true;bossAiEnabled=false;rangedDamage=false;
            var b=battle.BossTarget;b.Actor.Model.HP=b.Actor.Model.MaxHP*.3;double before=battle.HP;
            for(int i=0;i<50;i++){Step();yield return null;}
            StartBossRushSlash();for(int i=0;i<24;i++){Step();yield return null;}
            Debug.Log("RAGE_PREVIEW active="+b.RageActive+" guard="+b.Guard+" HP before="+before+" after="+battle.HP+" rush="+bossRushSlash.Playing);
            paused=false;UnityEditor.EditorApplication.isPaused=true;
        }
#endif
        void TickBossRage(){
            var b=battle.BossTarget;if(b==null||!b.RageBurstPending)return;
            b.RageBurstPending=false;FinishBossResponses("rage_transition");CancelBossActions();
            battle.MoveBossTarget(b.X,BossGroundY);bossBrain.Reset();bossBrain.RageActive=true;
            battle.LaunchPlayerWithoutDamage(b.X);hp=battle.HP;sp=battle.SP;mental=battle.PowerGauge;
            var clip=bossRageBurstClip;
            if(clip!=null&&bossDetachedAudio!=null){DuckBossMusic(.6f);bossDetachedAudio.PlayOneShot(clip,CombatAudioBalance.PlayerGain("boost"));}
        }
        RenderTexture BossRageRT(int depth){var rt=new RenderTexture(Screen.width,Screen.height,depth,RenderTextureFormat.ARGB32){name="Boss rage surface",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};rt.Create();var old=RenderTexture.active;RenderTexture.active=rt;GL.Clear(true,true,Color.clear);RenderTexture.active=old;return rt;}
        void EnsureBossRageView(){
            if(bossRagePose!=null&&bossRagePose.width==Screen.width&&bossRagePose.height==Screen.height)return;
            DisposeBossRageView();bossRageCameraX=character.CameraX;bossRageCameraY=character.CameraY;bossRagePose=BossRageRT(24);bossRageTrail=BossRageRT(0);bossRageSpare=BossRageRT(0);bossRageBlurA=BossRageRT(0);bossRageBlurB=BossRageRT(0);
            bossRageStep=new Material(Resources.Load<Shader>("Character/BoostTrailStep"));bossRageBlur=new Material(Resources.Load<Shader>("Character/BoostGlowBlur"));bossRageComposite=new Material(Resources.Load<Shader>("Character/BoostComposite"));
            bossRageQuad=new Mesh{name="Boss rage quad",vertices=new[]{new Vector3(0,0),new Vector3(Screen.width,0),new Vector3(Screen.width,Screen.height),new Vector3(0,Screen.height)},uv=new[]{new Vector2(0,1),new Vector2(1,1),new Vector2(1,0),new Vector2(0,0)},triangles=new[]{0,1,2,0,2,3}};
        }
        void DrawBossRageBody(){
            var b=battle.BossTarget;bool active=b!=null&&b.RageActive&&!b.Dead&&!battle.PlayerDead;
            if(!active){if(bossRagePose!=null)DisposeBossRageView();DrawBossIdle();return;}
            if(Event.current.type==EventType.Repaint){
                EnsureBossRageView();
                if(bossRageVisualTick!=battle.Tick){
                    bossRageVisualTick=battle.Tick;var old=RenderTexture.active;
                    try{RenderTexture.active=bossRagePose;GL.Clear(true,true,Color.clear);DrawBossIdle();}finally{RenderTexture.active=old;}
                    // Flash BitmapData.draw + ColorTransform(1.5,1,1,.9), followed
                    // by the same transform decay; reuse the player's tested shader.
                    bossRageStep.SetTexture("_SourceTex",bossRagePose);bossRageStep.SetFloat("_Deposit",1);bossRageStep.SetFloat("_CancelDeposit",0);bossRageStep.SetVector("_Scroll",new Vector4((float)(character.CameraX-bossRageCameraX)*GUI.matrix.m00/Screen.width,-(float)(character.CameraY-bossRageCameraY)*GUI.matrix.m11/Screen.height,0,0));bossRageCameraX=character.CameraX;bossRageCameraY=character.CameraY;
                    Graphics.Blit(bossRageTrail,bossRageSpare,bossRageStep);var swap=bossRageTrail;bossRageTrail=bossRageSpare;bossRageSpare=swap;
                    RenderTexture input=bossRagePose;for(int q=0;q<2;q++){bossRageBlur.SetVector("_Direction",new Vector4(1,0,0,0));Graphics.Blit(input,bossRageBlurA,bossRageBlur);bossRageBlur.SetVector("_Direction",new Vector4(0,1,0,0));Graphics.Blit(bossRageBlurA,bossRageBlurB,bossRageBlur);input=bossRageBlurB;}
                    RenderTexture.active=old;
                }
                bossRageComposite.SetTexture("_MainTex",bossRageTrail);bossRageComposite.SetTexture("_GlowTex",bossRageBlurB);bossRageComposite.SetFloat("_GlowAlpha",.8f);
                GL.PushMatrix();try{GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);bossRageComposite.SetPass(0);Graphics.DrawMeshNow(bossRageQuad,Matrix4x4.identity);bossRageComposite.SetPass(1);Graphics.DrawMeshNow(bossRageQuad,Matrix4x4.identity);}finally{GL.PopMatrix();}
            }
            DrawBossIdle();
            if(b.RageEntryTicks>0&&bossSlamWarning!=null){
                float t=1-b.RageEntryTicks/(float)OriginalBossTarget.RageEntryDuration,size=80+420*t;var old=GUI.color;
                GUI.color=new Color(1,.25f,.25f,(1-t)*(1-t));GUI.DrawTexture(new Rect(BossPositionX-(float)character.CameraX-size/2,BossPositionY-35-size/2,size,size),bossSlamWarning,ScaleMode.StretchToFill,true);GUI.color=old;
            }
        }
        void DisposeBossRageView(){
            foreach(var rt in new[]{bossRagePose,bossRageTrail,bossRageSpare,bossRageBlurA,bossRageBlurB})if(rt!=null){rt.Release();Destroy(rt);}
            foreach(var mat in new[]{bossRageStep,bossRageBlur,bossRageComposite})if(mat!=null)Destroy(mat);if(bossRageQuad!=null)Destroy(bossRageQuad);
            bossRagePose=bossRageTrail=bossRageSpare=bossRageBlurA=bossRageBlurB=null;bossRageStep=bossRageBlur=bossRageComposite=null;bossRageQuad=null;bossRageVisualTick=-1;
        }
    }
}
