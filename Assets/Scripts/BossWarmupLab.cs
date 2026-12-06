using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace LogRush {
    public sealed partial class OriginalLab {
        bool bossAssetsReady,bossWarmupRunning;int bossWarmupVersion,bossAssetImportRevision;
        void BeginBossWarmup(){bossAssetImportRevision=BossAttackPreview.ImportRevision;bossAssetsReady=false;bossWarmupVersion++;if(!bossWarmupRunning)StartCoroutine(WarmBossAssets());}
        bool RefreshImportedBossAssets(){if(bossAssetImportRevision==BossAttackPreview.ImportRevision)return false;CancelBossActions();InitBossRushSlash();bossBrain.Reset();BeginBossWarmup();Debug.Log("Boss attack atlas reimport: reloading frame catalog and textures together.");return true;}
        void ReleaseBossAssets(){DisposeBossRageView();bossAssetsReady=false;bossWarmupVersion++;bossPreview?.Dispose();bossPreview=null;bossSlamView?.Dispose();bossSlamView=null;bossRunView?.Dispose();bossRunView=null;bossRushView?.Dispose();bossRushView=null;}
        IEnumerator WarmBossAssets(){bossWarmupRunning=true;try{
            // Serialize switches so a cancelled load cannot unload a newer owner's texture.
            while(bossArena){int version=bossWarmupVersion;bossPreview?.Dispose();var view=new BossAttackPreview();bossPreview=view;
                yield return view.PreloadMerged(()=>bossArena&&version==bossWarmupVersion);
                bossSlamView?.Dispose();bossSlamView=new BossAttackPreview("BossArena/Slam/Catalog",false);
                yield return bossSlamView.PreloadSingle(()=>bossArena&&version==bossWarmupVersion);
                if(bossArena&&version==bossWarmupVersion)bossSlamView.Select(0,0);
                if(!bossArena||version!=bossWarmupVersion){view.Dispose();continue;}
                bossRunView?.Dispose();bossRunView=new BossAttackPreview("BossArena/RushSlash/Run/Catalog",false);
                yield return bossRunView.PreloadSingle(()=>bossArena&&version==bossWarmupVersion);
                bossRushView?.Dispose();bossRushView=new BossAttackPreview("BossArena/RushSlash/Slash/Catalog",false);
                yield return bossRushView.PreloadSingle(()=>bossArena&&version==bossWarmupVersion);
                if(bossArena&&version==bossWarmupVersion){bossRunView.Select(0,0);bossRushView.Select(0,0);}
                if(!bossArena||version!=bossWarmupVersion){view.Dispose();continue;}
                foreach(var clip in new List<AudioClip>(bossSounds.Values)){if(clip==null)continue;if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();while(clip.loadState==AudioDataLoadState.Loading&&bossArena&&version==bossWarmupVersion)yield return null;if(clip.loadState==AudioDataLoadState.Failed)throw new InvalidOperationException("Boss audio failed "+clip.name);}
                if(!bossArena||version!=bossWarmupVersion){view.Dispose();continue;}
                bossAssetsReady=true;break;
            }}finally{bossWarmupRunning=false;}
        }
    }
}
