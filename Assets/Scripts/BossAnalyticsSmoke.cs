using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UnityConsent;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Analytics;

namespace LogRush {
    // Explicit developer-only opt-in; never changes a player's consent or journal.
    public static class BossAnalyticsSmoke {
        public static bool Requested {
            get {
                return !Application.isEditor&&Debug.isDebugBuild&&Array.IndexOf(Environment.GetCommandLineArgs(),"--analytics-smoke-consent")>=0;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch(){if(Requested)_=Run();}
        static async Task Run(){
            try {
                Application.runInBackground=true;
                var config=JsonUtility.FromJson<BossAnalyticsConfig>(Resources.Load<TextAsset>("BossArena/AnalyticsConfig").text);
                if(!config.schemaReady||Application.cloudProjectId!=config.projectId)throw new InvalidOperationException("Smoke test project/schema mismatch.");
                EndUserConsent.SetConsentState(new ConsentState{AnalyticsIntent=ConsentStatus.Denied,AdsIntent=ConsentStatus.Denied});
                await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(config.testEnvironment));
                EndUserConsent.SetConsentState(new ConsentState{AnalyticsIntent=ConsentStatus.Granted,AdsIntent=ConsentStatus.Denied});
                string now=DateTime.UtcNow.ToString("O");
                var r=new BossPlayRecord{id="smoke_"+Guid.NewGuid().ToString("N"),type="attempt",status="clear",reason="synthetic_sdk_smoke",channel="test",attemptNumber=3,activeSeconds=12.5,cumulativeActiveSeconds=42.5,openSeconds=15,cumulativeOpenSeconds=50,pausedSeconds=1,loadingSeconds=1.5,combatSimulationSeconds=12,bowShots=7,bossHP=0,playerHP=100,startedUtc=now,endedUtc=now};
                r.skills.Add(new BossSkillCount{skill="smoke_upper",uses=2});
                r.skills.Add(new BossSkillCount{skill="smoke_spin",uses=4});
                foreach(var mapped in BossAnalyticsEvents.Build(r)){var e=new CustomEvent(mapped.name);foreach(var value in mapped.values)e[value.Key]=value.Value;AnalyticsService.Instance.RecordEvent(e);}
                AnalyticsService.Instance.Flush();
                string report=JsonUtility.ToJson(r,true);
                File.WriteAllText(Path.Combine(Application.persistentDataPath,"analytics-smoke-result.json"),report);
                Debug.Log("ANALYTICS_SMOKE_QUEUED "+r.id+" environment="+config.testEnvironment+" (dashboard receipt still required)");
                // Consent activation uploads startup events first; retry Flush after
                // that request completes instead of waiting for the normal timer.
                for(int i=0;i<6;i++){await Task.Delay(5000);AnalyticsService.Instance.Flush();}
                Application.Quit();
            }catch(Exception e){Debug.LogError("ANALYTICS_SMOKE_FAILED "+e);}
        }
    }
}
