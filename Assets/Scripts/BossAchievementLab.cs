using UnityEngine;
namespace LogRush {
    public sealed partial class OriginalLab {
        readonly BossAchievementToast bossAchievement=new BossAchievementToast();
        Texture2D bossAchievementBar;AudioClip bossAchievementTone;AudioSource bossAchievementAudio;GUIStyle bossAchievementStyle;
        void InitBossAchievement(){
            bossAchievementBar=Resources.Load<Texture2D>("BossArena/Entry/LOG_AchievementBar");
            bossAchievementTone=Resources.Load<AudioClip>("BossArena/Entry/LOG_AchievementTone");
            if(bossAchievementAudio==null){bossAchievementAudio=gameObject.AddComponent<AudioSource>();bossAchievementAudio.playOnAwake=false;bossAchievementAudio.spatialBlend=0;}
        }
        void ShowBossAchievement(){
            if(!bossAchievement.NotifyVictory())return;
            if(bossAchievementTone!=null&&bossAchievementAudio!=null)bossAchievementAudio.PlayOneShot(bossAchievementTone,.55f);
        }
#if UNITY_EDITOR
        public void PreviewBossAchievement(){
            if(!bossArena)EnterBossArena();
            bossAchievement.BeginEncounter();ShowBossAchievement();bossAchievement.Tick(1,false);paused=true;
            Debug.Log("Achievement preview: "+BossAchievementToast.Name+" / original Dotum12 / alpha="+bossAchievement.Alpha);
        }
#endif
        void DrawBossAchievement(){
            if(!bossAchievement.Visible||bossAchievementBar==null)return;
            if(bossAchievementStyle==null)bossAchievementStyle=new GUIStyle(label){font=font,fontSize=12,richText=true,alignment=TextAnchor.MiddleCenter,wordWrap=false,padding=new RectOffset(0,0,0,0),margin=new RectOffset(0,0,0,0)};
            float viewHeight=BossDevelopmentTools?480:BossPresentationLayout.Height;
            float x=800-BossAchievementToast.Width,y=viewHeight-BossAchievementToast.BottomMargin-BossAchievementToast.Height;
            var prior=GUI.color;GUI.color=new Color(prior.r,prior.g,prior.b,prior.a*(float)bossAchievement.Alpha);
            GUI.DrawTexture(new Rect(x,y,BossAchievementToast.Width,BossAchievementToast.Height),bossAchievementBar,ScaleMode.StretchToFill,true);
            GUI.Label(new Rect(x+38,y+3.5f,215,16),"<color=#BBBBBB>"+BossAchievementToast.Heading+"</color>"+BossAchievementToast.Name,bossAchievementStyle);
            GUI.color=prior;
        }
    }
}
