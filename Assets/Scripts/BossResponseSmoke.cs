using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        bool responseSmoke;int responseSmokeCompleted;
        IEnumerator RunBossResponseSmoke(){
            responseSmoke=true;Application.runInBackground=true;EnterBossArena();while(!bossAssetsReady)yield return null;
            string error=null;var routine=BossResponseSmokeActions();
            while(true){bool more;try{more=routine.MoveNext();}catch(Exception e){error=e.ToString();break;}if(!more)break;yield return routine.Current;}
            EndBossRecord("quit","response_smoke_fixture");
            File.WriteAllText(Path.Combine(Application.persistentDataPath,"boss-response-smoke.json"),JsonUtility.ToJson(new BossResponseSmokeResult{passed=error==null&&responseSmokeCompleted>=10,completed=responseSmokeCompleted,error=error},true));
            Debug.Log("BOSS_RESPONSE_SMOKE completed="+responseSmokeCompleted+" error="+error);
            // Keep the game alive briefly for SDK initialization and upload scheduling.
            for(int i=0;i<5;i++){PumpBossAnalytics();yield return new WaitForSecondsRealtime(1);}
            Application.Quit(error==null?0:1);
        }
        [Serializable] sealed class BossResponseSmokeResult {public bool passed;public int completed;public string error;}
        IEnumerator BossResponseSmokeActions(){
            for(int action=0;action<9;action++){
                ResetBossArena();while(!bossEncounter.TickIntroduction(true)){}BeginBossRecord();paused=true;bossAiEnabled=false;rangedDamage=true;
                var b=battle.BossTarget;int phase=action%3+1;b.Actor.Model.HP=b.Actor.Model.MaxHP*(phase==1?1:phase==2?.6:.3);
                motor.X=b.X-65;motor.Facing=1;hp=battle.HP=100000;sp=battle.SP=battle.EffectiveMaxSP;
                int ability=action<4?action:action==4?3:action==5?4:action==6?5:action==7?6:7;bossAbilities.RearmForPreview(ability);
                bool started;
                if(action<4)started=StartBossAttack(action,action==3?(bool?)true:null);
                else if(action==4)started=StartBossAttack(3,false);
                else if(action==5){StartBossBackstep();started=bossBackstep.Playing;}
                else if(action==6)started=StartBossUltimate();
                else if(action==7)started=StartBossSlamPreview(true);
                else started=StartBossRushSlash();
                if(!started)throw new InvalidOperationException("Response fixture start failed: "+action);
                for(int tick=0;tick<720;tick++){
                    guardHeld=tick<80;direction=tick>=80&&tick<105?-1:0;crouchHeld=tick>=80&&tick<105;jumpHeld=tick>=130&&tick<134;upperPress=tick==170;attackPress=tick==250;
                    Step();if(tick%30==0)yield return null;
                }
                FinishBossResponses("fixture_complete");EndBossRecord("quit","response_smoke_fixture");
            }
            if(responseSmokeCompleted<10)throw new InvalidOperationException("Missing cast results, including chained slams: "+responseSmokeCompleted);
        }
    }
}
