using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace LogRush {
    [Serializable] public sealed class BossRecentContact {
        public string castId,skill,state;public double seconds,damage,hpBefore,hpAfter,spBefore,spAfter;public bool guarded,failedGuard,overlap,rage,fatal;
    }
    [Serializable] public sealed class BossTacticsRecord {
        public string id,kind,status,reason,attemptId,sessionId,skill,relatedCastId,followupSkill,initial;
        public int attempt,phase,planned=-1,actual,hits,guards,failedGuards,frames,over33,over50,over100,overlapFrames;
        public double durationSeconds,delaySeconds,startHP,endHP,startSP,endSP,startX,endX,distance,travelDistance,damageTaken,guardSP,bossDamage,naturalGuardLoss,attackGuardLoss,totalFrameMs,maxFrameMs;
        public bool rage,damageEnabled,overlap,alive,rageSeen,rageEnded,fatalKnown;
        public List<BossRecentContact> recent;
    }
    public struct BossTacticsState {
        public bool rage,groggy,pending,dead,bossDead,slamPlaying,backstepPlaying,damageEnabled;
        public int phase;public double hp,sp,bossHP,bossX,distance,naturalGuardLoss,attackGuardLoss,groggyDamage;
    }
    // Frame samples and contacts are bounded; no journal writes or serialization per tick.
    public sealed class BossTacticsRecords {
        sealed class Cast {public string id,skill;public int phase,chain;public bool rage,enabled,ended;public double start,x,hp,sp,distance;public string endReason;public int frames,o33,o50,o100,overlapFrames,hits,guards,failed;public double totalMs,maxMs,damage,guardSP;}
        sealed class Retreat {public BossTacticsRecord record;public string own,followup;public double start;public bool landed;}
        readonly Action<BossTacticsRecord> emit;readonly Dictionary<string,Cast> casts=new Dictionary<string,Cast>();readonly List<string> remove=new List<string>();readonly List<Retreat> retreats=new List<Retreat>();readonly Queue<BossRecentContact> recent=new Queue<BossRecentContact>();
        BossTacticsState current;BossTacticsRecord rageWindow,groggyWindow,chain;BossRecentContact fatal;
        string attemptId,sessionId;int attempt;bool running,frameEligible,rageSeen,rageEnded;double seconds,pendingAt=-1,rageTotal,rageNatural,rageHit;
        public BossTacticsRecords(Action<BossTacticsRecord> completed){emit=completed;}
        public int ActiveCasts=>casts.Count;
        public void SetPreviewChainPlan(int total){if(chain!=null&&chain.rage&&chain.actual==1)chain.planned=total;}
        public void Begin(string id,string session,int number){End("abandoned");attemptId=id;sessionId=session;attempt=number;running=true;seconds=0;pendingAt=-1;rageSeen=rageEnded=frameEligible=false;rageTotal=rageNatural=rageHit=0;fatal=null;current=new BossTacticsState();recent.Clear();}
        BossTacticsRecord New(string kind)=>new BossTacticsRecord{id=Guid.NewGuid().ToString("N"),kind=kind,attemptId=attemptId,sessionId=sessionId,attempt=attempt,phase=current.phase,rage=current.rage,damageEnabled=current.damageEnabled,startHP=current.hp,startSP=current.sp,distance=current.distance};
        void Emit(BossTacticsRecord r,string status,string reason){r.status=status;r.reason=reason;r.endHP=current.hp;r.endSP=current.sp;r.alive=!current.dead;emit(r);}
        public void StartCast(string id,string skill,int phase,int chainIndex,int planned,bool rage,bool enabled,double x,double hp,double sp,double distance){
            if(!running||string.IsNullOrEmpty(id))return;
            foreach(var b in retreats)if(b.followup==null&&b.own!=id){if(!b.landed){b.record.endX=x;b.record.travelDistance=Math.Abs(x-b.record.startX);b.landed=true;}b.followup=id;b.record.followupSkill=skill;}
            if(chain!=null&&(!skill.StartsWith("slam_pillars")||chainIndex==1))FinishChain(chain.planned>0&&chain.actual>=chain.planned?"completed":"replaced");
            if(casts.Count>=64){foreach(var c in casts.Values){c.ended=true;c.endReason="capacity_limit";break;}FlushEnded();}
            casts[id]=new Cast{id=id,skill=skill,phase=phase,chain=chainIndex,rage=rage,enabled=enabled,start=seconds,x=x,hp=hp,sp=sp,distance=distance};
            if(skill.StartsWith("slam_pillars")){
                if(chain==null){chain=New("slam_chain");chain.relatedCastId=id;chain.phase=phase;chain.rage=rage;chain.damageEnabled=enabled;chain.planned=planned;chain.startX=x;chain.durationSeconds=seconds;}
                chain.actual=Math.Max(chain.actual,chainIndex);
            }
            if(skill=="backstep"||skill=="backstep_rage"){var r=New("backstep");r.relatedCastId=id;r.startX=r.endX=x;r.distance=distance;r.phase=phase;r.rage=rage;r.damageEnabled=enabled;retreats.Add(new Retreat{record=r,own=id,start=seconds});}
        }
        public void Contact(string id,double damage,double guardSP,bool accepted,bool guarded,bool failed,double hpAfter,double spAfter,string state,bool overlap,bool rage){
            if(!running||!accepted)return;Cast c;casts.TryGetValue(id??"",out c);
            if(c!=null){if(guarded){c.guards++;c.guardSP+=Math.Max(0,guardSP);}else{c.hits++;c.damage+=Math.Max(0,damage);if(failed)c.failed++;}}
            var r=new BossRecentContact{castId=id,skill=c==null?"unknown":c.skill,seconds=seconds,damage=damage,hpBefore=hpAfter+Math.Max(0,damage),hpAfter=hpAfter,spBefore=spAfter+Math.Max(0,guardSP),spAfter=spAfter,state=state,guarded=guarded,failedGuard=failed,overlap=overlap,rage=rage,fatal=!guarded&&damage>0&&hpAfter<=0};
            recent.Enqueue(r);while(recent.Count>12)recent.Dequeue();if(r.fatal)fatal=r;
            if(rageWindow!=null){if(guarded){rageWindow.guards++;rageWindow.guardSP+=Math.Max(0,guardSP);}else{rageWindow.hits++;rageWindow.damageTaken+=Math.Max(0,damage);}}
        }
        public void CompleteResponse(BossResponseRecord response){
            if(!running||response==null)return;Cast c;if(casts.TryGetValue(response.id,out c)){c.ended=true;c.endReason=response.endReason;}
            for(int i=retreats.Count-1;i>=0;i--){var b=retreats[i];if(b.own==response.id&&!b.landed){b.record.endX=current.bossX;b.record.travelDistance=Math.Abs(current.bossX-b.record.startX);b.landed=true;}
                if(b.followup!=response.id)continue;b.record.hits=response.hits;b.record.guards=response.guards;b.record.damageTaken=response.damageTaken;b.record.guardSP=response.guardSP;b.record.overlap=response.overlap;b.record.durationSeconds=seconds-b.start;Emit(b.record,response.outcome,"followup_finished");retreats.RemoveAt(i);}
        }
        public void Step(BossTacticsState state,double dt){
            if(!running)return;seconds+=Math.Max(0,dt);current=state;
            if(state.rage&&rageWindow==null){rageSeen=true;rageWindow=New("rage");rageWindow.rage=true;rageWindow.durationSeconds=seconds;rageWindow.bossDamage=state.bossHP;}
            if(rageWindow!=null){rageWindow.naturalGuardLoss=state.naturalGuardLoss;rageWindow.attackGuardLoss=state.attackGuardLoss;
                if(!state.rage){FinishRage(state.groggy?"groggy":state.bossDead?"boss_clear":state.dead?"player_death":"ended");}}
            if(state.pending&&pendingAt<0)pendingAt=seconds;
            if(state.groggy&&groggyWindow==null){groggyWindow=New("groggy");groggyWindow.delaySeconds=pendingAt<0?0:seconds-pendingAt;groggyWindow.durationSeconds=seconds;groggyWindow.bossDamage=state.groggyDamage;pendingAt=-1;}
            if(groggyWindow!=null){groggyWindow.bossDamage=state.groggyDamage;if(!state.groggy){groggyWindow.durationSeconds=seconds-groggyWindow.durationSeconds;Emit(groggyWindow,state.dead||state.bossDead?"interrupted":"recovered",state.dead?"death":state.bossDead?"clear":"groggy_finished");groggyWindow=null;}}
            if(chain!=null&&(!state.slamPlaying||state.groggy||state.dead||state.bossDead))FinishChain(state.groggy?"groggy":state.dead?"death":state.bossDead?"clear":chain.planned>0&&chain.actual<chain.planned?"interrupted":"completed");
            foreach(var b in retreats)if(!b.landed&&!state.backstepPlaying){b.record.endX=state.bossX;b.record.travelDistance=Math.Abs(state.bossX-b.record.startX);b.landed=true;}
        }
        void FinishRage(string reason){var r=rageWindow;if(r==null)return;r.durationSeconds=seconds-r.durationSeconds;r.bossDamage=Math.Max(0,r.bossDamage-current.bossHP);rageTotal+=r.durationSeconds;rageNatural=r.naturalGuardLoss;rageHit=r.attackGuardLoss;rageEnded=reason=="groggy";Emit(r,reason,reason);rageWindow=null;}
        void FinishChain(string reason){var r=chain;if(r==null)return;r.durationSeconds=seconds-r.durationSeconds;Emit(r,reason,reason);chain=null;}
        public void Frame(double milliseconds,bool eligible){
            if(!running)return;bool sample=eligible&&frameEligible&&milliseconds>0&&!double.IsNaN(milliseconds)&&!double.IsInfinity(milliseconds);frameEligible=eligible;
            if(sample){int live=0;foreach(var c in casts.Values)if(!c.ended)live++;foreach(var c in casts.Values){c.frames++;c.totalMs+=milliseconds;c.maxMs=Math.Max(c.maxMs,milliseconds);if(milliseconds>33.333)c.o33++;if(milliseconds>50)c.o50++;if(milliseconds>100)c.o100++;if(live>1)c.overlapFrames++;}}
            FlushEnded();
        }
        void FlushEnded(){remove.Clear();foreach(var pair in casts){var c=pair.Value;if(!c.ended)continue;var r=New("cast_perf");r.relatedCastId=c.id;r.skill=c.skill;r.phase=c.phase;r.rage=c.rage;r.damageEnabled=c.enabled;r.actual=c.chain;r.startHP=c.hp;r.startSP=c.sp;r.distance=c.distance;r.durationSeconds=seconds-c.start;r.frames=c.frames;r.totalFrameMs=c.totalMs;r.maxFrameMs=c.maxMs;r.over33=c.o33;r.over50=c.o50;r.over100=c.o100;r.overlapFrames=c.overlapFrames;r.overlap=c.overlapFrames>0;r.hits=c.hits;r.guards=c.guards;r.failedGuards=c.failed;r.damageTaken=c.damage;r.guardSP=c.guardSP;Emit(r,c.frames==0?"no_samples":"sampled",c.endReason);remove.Add(pair.Key);}foreach(string id in remove)casts.Remove(id);}
        public void End(string status){
            if(!running)return;FinishRage(status);if(chain!=null)FinishChain(status);
            if(groggyWindow!=null){groggyWindow.durationSeconds=seconds-groggyWindow.durationSeconds;groggyWindow.bossDamage=current.groggyDamage;Emit(groggyWindow,"interrupted",status);groggyWindow=null;}
            else if(pendingAt>=0){var r=New("groggy");r.delaySeconds=seconds-pendingAt;Emit(r,"not_entered",status);pendingAt=-1;}
            foreach(var b in retreats){b.record.durationSeconds=seconds-b.start;b.record.endX=b.landed?b.record.endX:current.bossX;b.record.travelDistance=Math.Abs(b.record.endX-b.record.startX);Emit(b.record,"incomplete",status);}retreats.Clear();
            foreach(var c in casts.Values){c.ended=true;if(c.endReason==null)c.endReason=status;}FlushEnded();
            if(status=="death"){var r=New("death");r.rage=current.rage;r.recent=new List<BossRecentContact>(recent);r.fatalKnown=fatal!=null;if(fatal!=null){r.skill=fatal.skill;r.relatedCastId=fatal.castId;r.initial=fatal.state;r.startHP=fatal.hpBefore;r.startSP=fatal.spBefore;r.overlap=fatal.overlap;r.rage=fatal.rage;r.damageTaken=fatal.damage;}Emit(r,"death",fatal==null?"fatal_source_unknown":"boss_contact");}
            var summary=New("attempt_tactics");summary.durationSeconds=seconds;summary.rageSeen=rageSeen;summary.rageEnded=rageEnded;summary.naturalGuardLoss=rageNatural;summary.attackGuardLoss=rageHit;summary.delaySeconds=rageTotal;Emit(summary,status,"attempt_finished");
            running=false;casts.Clear();recent.Clear();fatal=null;
        }
    }
    public static class BossTacticsEvents {
        static string Q(string s){var b=new StringBuilder("\"");foreach(char c in (s??"")){if(c=='"'||c=='\\')b.Append('\\').Append(c);else if(c<32)b.Append(' ');else b.Append(c);}return b.Append('"').ToString();}
        static string N(double x)=>double.IsNaN(x)||double.IsInfinity(x)?"0":Math.Round(x,3).ToString("0.###",CultureInfo.InvariantCulture);
        public static string Compact(BossTacticsRecord r){
            switch(r.kind){
                case "rage":return "{\"v\":1,\"natural\":"+N(r.naturalGuardLoss)+",\"attacked\":"+N(r.attackGuardLoss)+",\"alive\":"+(r.alive?"true":"false")+",\"end_hp\":"+N(r.endHP)+"}";
                case "attempt_tactics":return "{\"v\":1,\"rage_seen\":"+(r.rageSeen?"true":"false")+",\"rage_ended\":"+(r.rageEnded?"true":"false")+",\"rage_s\":"+N(r.delaySeconds)+",\"natural\":"+N(r.naturalGuardLoss)+",\"attacked\":"+N(r.attackGuardLoss)+"}";
                case "slam_chain":return "{\"v\":1,\"planned\":"+r.planned+",\"actual\":"+r.actual+"}";
                case "backstep":return "{\"v\":1,\"travel\":"+N(r.travelDistance)+",\"followup\":"+Q(r.followupSkill)+"}";
                case "groggy":return "{\"v\":1,\"wait_s\":"+N(r.delaySeconds)+",\"boss_damage\":"+N(r.bossDamage)+"}";
                case "death":return "{\"v\":1,\"fatal_known\":"+(r.fatalKnown?"true":"false")+",\"skill\":"+Q(r.skill)+",\"cast\":"+Q(r.relatedCastId)+",\"recent_contacts\":"+(r.recent==null?0:r.recent.Count)+"}";
                default:return "{\"v\":1,\"skill\":"+Q(r.skill)+",\"frames\":"+r.frames+",\"mean_ms\":"+N(r.frames==0?0:r.totalFrameMs/r.frames)+",\"max_ms\":"+N(r.maxFrameMs)+",\"over33\":"+r.over33+",\"over50\":"+r.over50+",\"over100\":"+r.over100+",\"overlap_frames\":"+r.overlapFrames+"}";
            }
        }
        public static BossAnalyticsEvent Build(BossPlayRecord context,BossTacticsRecord r){
            var surrogate=new BossResponseRecord{skill="analysis_"+r.kind,phase=r.phase,chain=r.actual,initial=r.initial??(r.rage?"rage":"normal"),outcome=r.status,endReason=r.reason,attempt=r.attempt,sessionId=r.sessionId,startHP=r.startHP,startSP=r.startSP,startDistance=r.distance,durationSeconds=r.durationSeconds,damageTaken=r.damageTaken,guardSP=r.guardSP,hits=r.hits,guards=r.guards,failedGuards=r.failedGuards,windowBossDamage=r.bossDamage,overlap=r.overlap,damageEnabled=r.damageEnabled};
            var e=BossResponseEvents.Build(context,surrogate);e.values["log_record_type"]="boss_analysis";e.values["log_initial"]="analysis_v1:"+(r.rage?"rage":"normal")+(string.IsNullOrEmpty(r.initial)?"":":"+r.initial);e.values["log_response"]=Compact(r);return e;
        }
    }
}

