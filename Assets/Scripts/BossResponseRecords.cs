using System;
using System.Collections.Generic;
using System.Linq;
namespace LogRush {
    [Serializable] public sealed class BossResponseAction {public int tick;public double seconds;public string action;}
    [Serializable] public sealed class BossResponseRecord {
        public string id,attemptId,sessionId,skill,initial,warningReference="cast_start",outcome,endReason;
        public int attempt,phase,chain=1,startTick,warningTick,durationTicks,reactionTicks=-1,hits,guards,immuneContacts,failedGuards,playerFacing;
        public double startSeconds,warningSeconds,durationSeconds,reactionSeconds=-1;
        public double startHP,startSP,startDistance,damageTaken,guardSP,windowBossDamage;
        public bool overlap,damageEnabled,behindBoss;
        public List<BossResponseAction> actions=new List<BossResponseAction>();
        public double ReactionMilliseconds=>reactionSeconds<0?-1:reactionSeconds*1000;
    }
    // No-contact is deliberately not labelled a successful dodge.
    public sealed class BossResponseRecords {
        sealed class Active {public BossResponseRecord record;public string state;}
        readonly Dictionary<string,Active> active=new Dictionary<string,Active>();readonly Action<BossResponseRecord> completed;
        public double Seconds{get;private set;}public int Tick{get;private set;}public int Count=>active.Count;
        public BossResponseRecords(Action<BossResponseRecord> completed){this.completed=completed;}
        public string Start(string skill,int phase,int chain,string state,double hp,double sp,double distance,bool damageEnabled,string attemptId,string sessionId,int attempt,int playerFacing=1,bool behindBoss=false){
            var r=new BossResponseRecord{id=Guid.NewGuid().ToString("N"),skill=skill,phase=phase,chain=chain,initial=state,startHP=hp,startSP=sp,startDistance=distance,damageEnabled=damageEnabled,attemptId=attemptId,sessionId=sessionId,attempt=attempt,startTick=Tick,warningTick=Tick};
            r.startSeconds=r.warningSeconds=Seconds;r.playerFacing=playerFacing;r.behindBoss=behindBoss;active[r.id]=new Active{record=r,state=state};if(active.Count>1)foreach(var a in active.Values)a.record.overlap=true;return r.id;
        }
        public void Warning(string id,string state){Active a;if(id==null||!active.TryGetValue(id,out a)||a.record.warningReference=="warning_cue")return;a.record.warningReference="warning_cue";a.record.warningTick=Tick;a.record.initial=state;a.record.reactionTicks=-1;a.record.reactionSeconds=-1;a.record.warningSeconds=Seconds;a.state=state;}
        static bool NewAction(string before,string after){var old=new HashSet<string>((before??"").Split('|'));return (after??"").Split('|').Any(s=>s!=""&&s!="idle"&&s!="hit_recovery"&&!old.Contains(s));}
        public void Step(string state,string pulse,ISet<string> live,double bossDamage,string inactiveReason="window_closed",double seconds=1.0/60){
            Seconds+=Math.Max(0,seconds);Tick++;foreach(var pair in active.ToArray()){
                var a=pair.Value;var r=a.record;r.durationTicks=Tick-r.startTick;r.durationSeconds=Seconds-r.startSeconds;r.windowBossDamage+=Math.Max(0,bossDamage);
                bool changed=a.state!=state,action=NewAction(a.state,state)||!string.IsNullOrEmpty(pulse);
                if(changed||!string.IsNullOrEmpty(pulse)){if(r.actions.Count<256)r.actions.Add(new BossResponseAction{tick=Tick-r.startTick,seconds=Seconds-r.startSeconds,action=state+(string.IsNullOrEmpty(pulse)?"":";"+pulse)});if(action&&r.reactionTicks<0){r.reactionTicks=Tick-r.warningTick;r.reactionSeconds=Seconds-r.warningSeconds;}a.state=state;}
                if(!live.Contains(pair.Key))Finish(pair.Key,inactiveReason);
            }
        }
        public void Contact(string id,double damage,double guardSP,bool accepted,bool guarded,bool failedGuard){Active a;if(id==null||!active.TryGetValue(id,out a))return;var r=a.record;if(!accepted){r.immuneContacts++;return;}if(guarded){r.guards++;r.guardSP+=Math.Max(0,guardSP);}else {r.hits++;r.damageTaken+=Math.Max(0,damage);if(failedGuard)r.failedGuards++;}}
        public void Finish(string id,string reason){Active a;if(!active.TryGetValue(id,out a))return;active.Remove(id);var r=a.record;r.endReason=reason;r.outcome=r.hits>0?(r.guards>0?"mixed":"hit"):r.guards>0?"guarded":r.immuneContacts>0?"immune_contact":"no_contact";completed(r);}
        public void FinishAll(string reason){foreach(string id in active.Keys.ToArray())Finish(id,reason);}
        public static string Sequence(BossResponseRecord r){string s=string.Join(">",r.actions.Select(a=>Math.Round(a.seconds*1000)+":"+a.action));return s.Length<=240?s:s.Substring(0,237)+"...";}
    }
    public static class BossResponseEvents {
        public static BossAnalyticsEvent Build(BossPlayRecord context,BossResponseRecord r){
            var e=new BossAnalyticsEvent{name="log_boss_response"};var v=e.values;
            v["log_record_id"]=context.id;v["log_record_type"]="boss_response";v["log_status"]=r.outcome;v["log_channel"]=context.channel??"unknown";v["log_attempt"]=r.attempt;v["log_sequence"]=0;v["log_game_session"]=r.sessionId??"unknown";
            v["log_skill"]=r.skill;v["log_phase"]=r.phase;v["log_chain"]=r.chain;v["log_initial"]=r.warningReference+":"+r.initial;v["log_response"]=BossResponseRecords.Sequence(r);v["log_reaction_ms"]=r.ReactionMilliseconds;
            v["log_hit_count"]=r.hits;v["log_guard_count"]=r.guards;v["log_damage_taken"]=r.damageTaken;v["log_guard_sp"]=r.guardSP;v["log_distance"]=r.startDistance;v["log_overlap"]=r.overlap;v["log_active_seconds"]=r.durationSeconds;v["log_player_hp"]=r.startHP;v["log_start_sp"]=r.startSP;v["log_reason"]=r.endReason+(r.damageEnabled?"":"_damage_disabled");v["log_guard_fail"]=r.failedGuards;v["log_immune_count"]=r.immuneContacts;v["log_counter_damage"]=r.windowBossDamage;return e;
        }
    }
}
