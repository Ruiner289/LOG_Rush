using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UnityConsent;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Analytics;

namespace LogRush {
    [Serializable] public sealed class BossAnalyticsConfig {
        public string projectId,testEnvironment="development",releaseEnvironment="production";
        public bool schemaReady,allowEditor,responsesSchemaReady;
    }
    public sealed partial class OriginalLab {
        BossAnalyticsConfig analyticsConfig;BossAnalyticsReplay analyticsReplay,analyticsLegacyReplay;
        bool analyticsReady,analyticsStarting,analyticsDisposed;double analyticsRetryAt,analyticsPumpAt;
        string lastAnalyticsAttempt;int lastAnalyticsSequence;
        bool AnalyticsAvailable=>analyticsConfig!=null&&analyticsConfig.schemaReady&&(!Application.isEditor||analyticsConfig.allowEditor);
        void CloseBossAnalyticsReaders(){analyticsReplay?.Dispose();analyticsLegacyReplay?.Dispose();analyticsReplay=analyticsLegacyReplay=null;}
        void InitBossAnalytics(string folder){
            CloseBossAnalyticsReaders();analyticsDisposed=false;
            if(BossAnalyticsSmoke.Requested)return;
            var asset=Resources.Load<TextAsset>("BossArena/AnalyticsConfig");if(asset==null)return;analyticsConfig=JsonUtility.FromJson<BossAnalyticsConfig>(asset.text);
            if(!AnalyticsAvailable)return;
            // The separate cursor starts at the current journal end on migration.
            // Earlier declined/local-only sessions are never backfilled. Subsequent
            // offline runs and interrupted sessions remain pending across launches.
            analyticsReplay=new BossAnalyticsReplay(folder,s=>JsonUtility.FromJson<BossPlayRecord>(s),"analytics-auto-cursor.txt");
            if(!File.Exists(Path.Combine(folder,"analytics-auto-cursor.txt")))analyticsReplay.SkipExisting();
            analyticsLegacyReplay=new BossAnalyticsReplay(Path.Combine(folder,"AnalyticsOutbox"),s=>JsonUtility.FromJson<BossPlayRecord>(s));
            _=StartBossAnalytics();
        }
        async Task StartBossAnalytics(){
            if(analyticsDisposed||!AnalyticsAvailable||analyticsStarting||analyticsReady)return;analyticsStarting=true;
            try {
                if(Application.cloudProjectId!=analyticsConfig.projectId)throw new InvalidOperationException("Analytics cloud project does not match the configured encounter project.");
                if(UnityServices.State!=ServicesInitializationState.Initialized){
                    EndUserConsent.SetConsentState(new ConsentState{AnalyticsIntent=ConsentStatus.Denied,AdsIntent=ConsentStatus.Denied});
                    await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(BossDevelopmentTools?analyticsConfig.testEnvironment:analyticsConfig.releaseEnvironment));
                }
                if(analyticsDisposed||this==null)return;
                EndUserConsent.SetConsentState(new ConsentState{AnalyticsIntent=ConsentStatus.Granted,AdsIntent=ConsentStatus.Denied});
                analyticsReady=EndUserConsent.GetConsentState().AnalyticsIntent==ConsentStatus.Granted;
                PumpBossAnalytics();
            }catch(Exception e){analyticsRetryAt=Time.realtimeSinceStartupAsDouble+30;Debug.LogWarning("Analytics upload unavailable; local records are retained for automatic retry. "+e.Message);}
            finally{analyticsStarting=false;}
        }
        bool QueueAnalyticsRecord(BossPlayRecord record,bool checkpoint=false,int sequence=0){
            if(!analyticsReady)return false;
            if(record.type=="boss_analysis"){
                if(!analyticsConfig.responsesSchemaReady)return false;var mapped=BossTacticsEvents.Build(record,JsonUtility.FromJson<BossTacticsRecord>(record.response));var analysisEvent=new CustomEvent(mapped.name);foreach(var value in mapped.values)analysisEvent[value.Key]=value.Value;AnalyticsService.Instance.RecordEvent(analysisEvent);return true;
            }
            if(record.type=="boss_response"){
                if(!analyticsConfig.responsesSchemaReady)return false;var mapped=BossResponseEvents.Build(record,JsonUtility.FromJson<BossResponseRecord>(record.response));var responseEvent=new CustomEvent(mapped.name);foreach(var value in mapped.values)responseEvent[value.Key]=value.Value;AnalyticsService.Instance.RecordEvent(responseEvent);return true;
            }
            foreach(var mapped in BossAnalyticsEvents.Build(record,checkpoint,sequence)){
                var e=new CustomEvent(mapped.name);foreach(var value in mapped.values)e[value.Key]=value.Value;AnalyticsService.Instance.RecordEvent(e);
            }return true;
        }
        void PumpBossAnalytics(){
            if(analyticsDisposed||!analyticsReady||analyticsReplay==null)return;
            TelemetrySafe(()=>{int count=0;foreach(var replay in new[]{analyticsLegacyReplay,analyticsReplay}){if(replay==null)continue;for(int i=0;i<10;i++){int n=replay.Pump(r=>QueueAnalyticsRecord(r),100);count+=n;if(n==0)break;}}if(count>0)AnalyticsService.Instance.Flush();});
        }
        void TickBossAnalytics(){
            if(!AnalyticsAvailable)return;double now=Time.realtimeSinceStartupAsDouble;
            if(!analyticsReady){if(now>=analyticsRetryAt)_=StartBossAnalytics();return;}
            if(now>=analyticsPumpAt){analyticsPumpAt=now+5;PumpBossAnalytics();}
            var a=bossRecords?.State.attempt;if(a==null)return;int sequence=(int)(a.openSeconds/30);
            if(sequence<=0||a.id==lastAnalyticsAttempt&&sequence<=lastAnalyticsSequence)return;
            TelemetrySafe(()=>{a.cumulativeActiveSeconds=bossRecords.State.activeSeconds;a.cumulativeOpenSeconds=bossRecords.State.openSeconds;if(QueueAnalyticsRecord(a,true,sequence)){lastAnalyticsAttempt=a.id;lastAnalyticsSequence=sequence;AnalyticsService.Instance.Flush();}});
        }
    }
}
