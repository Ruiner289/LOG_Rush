using System.Collections.Generic;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        BossAttackAudio bossAttackAudio=new BossAttackAudio();AudioSource bossEffectsAudio,bossDetachedAudio;int bossAudioAttack=-1;readonly Dictionary<string,AudioClip> bossSounds=new Dictionary<string,AudioClip>();
        void InitBossAudio(){InitBossMusic();if(bossEffectsAudio==null){bossEffectsAudio=gameObject.AddComponent<AudioSource>();bossEffectsAudio.playOnAwake=false;bossEffectsAudio.spatialBlend=0;}if(bossDetachedAudio==null){bossDetachedAudio=gameObject.AddComponent<AudioSource>();bossDetachedAudio.playOnAwake=false;bossDetachedAudio.spatialBlend=0;}foreach(var clip in Resources.LoadAll<AudioClip>("BossArena/Audio"))bossSounds[clip.name]=clip;bossSounds["rush-step"]=Resources.Load<AudioClip>("CombatAudio/step");bossSounds["orb-fire"]=Resources.Load<AudioClip>("CombatAudio/magic1-fire");}
        void ResetBossAudio(){bossAttackAudio.Reset();bossAudioAttack=-1;if(bossEffectsAudio!=null)bossEffectsAudio.Stop();}
        AudioSource bossSlamAudio;
        void PlaySlamSound(BossAudioCue cue,int frame){
            // Released columns outlive their caster's action. Never put their one-shots
            // on the cast channel, which ResetBossLaser stops at the next action.
            bool pillar=cue.Clip=="kog-pillar"||cue.Clip=="gog-pillar";
            if(pillar&&bossSlamAudio==null){bossSlamAudio=gameObject.AddComponent<AudioSource>();bossSlamAudio.playOnAwake=false;bossSlamAudio.spatialBlend=0;}
            PlayBossSound(pillar?bossSlamAudio:bossEffectsAudio,cue.Clip,cue.Gain,frame);
        }
        void EmitBossSound(BossAudioCue cue){if(cue.Clip.EndsWith("windup"))MarkBossResponseWarning(BossResponseAudioCast());if(bossAudioAttack==6)PlaySlamSound(cue,bossAttackAudio.Frame);else PlayBossSound(bossEffectsAudio,cue.Clip,cue.Gain,bossAttackAudio.Frame);}
        readonly CombatAudioOverlap combatSoundOverlap=new CombatAudioOverlap();
        void PlayCombatSound(string name){AudioClip clip;if(combatAudio==null||!sounds.TryGetValue(name,out clip)||clip==null)return;combatAudio.PlayOneShot(clip,combatSoundOverlap.Gain("player/"+name,CombatAudioBalance.PlayerGain(name),clip.length,Time.unscaledTime));}
        void PlayBossSound(AudioSource source,string name,float gain,int frame){AudioClip clip;if(source==null||!bossSounds.TryGetValue(name,out clip)||clip==null)return;if(name!="rush-step")DuckBossMusic(Mathf.Clamp(clip.length,.2f,.65f));gain=CombatAudioBalance.BossGain(name,gain);source.PlayOneShot(clip,combatSoundOverlap.Gain("boss/"+name,gain,clip.length,Time.unscaledTime,name.EndsWith("windup")||name=="ultimate-warning"));
#if UNITY_EDITOR
            if(diagnostics)Debug.Log("BossAudio tick="+battle.Tick+" frame="+frame+" clip="+name);
#endif
        }
        void StartBossAudio(int attack,bool kog,int phase){bossAudioAttack=attack;if(attack==6)bossAttackAudio.StartSlam(BossSlamAttack.Duration,BossSlamAttack.Dive,BossSlamAttack.Impact,BossSlamAttack.PillarStart,BossSlamAttack.PairDelay,bossSlam.Count);else if(attack==7)bossAttackAudio.StartRush(bossRushSlash.Duration,BossRushSlash.WarningTicks,bossRushSlash.RaiseStart,bossRushSlash.SlashStart);else bossAttackAudio.Start(attack,kog,phase,attack==3);bossAttackAudio.AdvanceTo(1,EmitBossSound);}
        void TickBossAudio(){int frame=bossAudioAttack==0?bossMelee.Frame:bossAudioAttack==1?bossLaser.Frame:bossAudioAttack==2?bossPillar.Frame:bossAudioAttack==3?bossRanged.Frame:bossAudioAttack==6?bossSlam.Frame:bossAudioAttack==7?bossRushSlash.Frame:0;if(frame>0)bossAttackAudio.AdvanceTo(frame,EmitBossSound);else if(bossAudioAttack>=0){bossAttackAudio.Reset();bossAudioAttack=-1;}}
    }
}
