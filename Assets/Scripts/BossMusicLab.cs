using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        const float BossMusicGain=.30f,BossMusicDuckGain=.20f;
        AudioSource bossMusic;float bossMusicDuckUntil;bool bossMusicPaused;
        void InitBossMusic(){
            if(bossMusic!=null)return;
            bossMusic=gameObject.AddComponent<AudioSource>();bossMusic.playOnAwake=false;
            bossMusic.loop=true;bossMusic.spatialBlend=0;bossMusic.priority=192;bossMusic.volume=0;
            bossMusic.clip=Resources.Load<AudioClip>("BossArena/Music/FATE_BREAKER");
        }
        void DuckBossMusic(float seconds=.3f){bossMusicDuckUntil=Mathf.Max(bossMusicDuckUntil,Time.unscaledTime+seconds);}
        void StopBossMusic(){if(bossMusic==null)return;bossMusic.Stop();bossMusic.volume=0;bossMusicPaused=false;bossMusicDuckUntil=0;}
        void LateUpdate(){
            if(bossMusic==null)return;
            bool inEncounter=bossArena&&(bossEncounter.Stage==BossEncounterStage.Introduction||bossEncounter.Stage==BossEncounterStage.Fighting);
            float delta=Time.unscaledDeltaTime;
            if(!inEncounter){
                bossMusic.volume=Mathf.MoveTowards(bossMusic.volume,0,delta*.3f);
                if(bossMusic.volume<=0)StopBossMusic();return;
            }
            // Pause the track at its current sample; resuming must not restart it.
            if(paused){if(bossMusic.isPlaying){bossMusic.Pause();bossMusicPaused=true;}return;}
            if(bossMusicPaused){bossMusic.UnPause();bossMusicPaused=false;}
            if(!bossMusic.isPlaying&&bossMusic.clip!=null)bossMusic.Play();
            float target=Time.unscaledTime<bossMusicDuckUntil?BossMusicDuckGain:BossMusicGain;
            // Fast response for SFX; slower release and a gentle fade at encounter start.
            bossMusic.volume=Mathf.MoveTowards(bossMusic.volume,target,delta*(target<bossMusic.volume?.7f:.14f));
        }
    }
}
