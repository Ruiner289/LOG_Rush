using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LogRush {
    [Serializable] public sealed class BossSkillCount {public string skill;public int uses;}
    [Serializable] public sealed class BossPlayRecord {
        public string id,type,status,reason,sessionId,version,channel,startedUtc,endedUtc,lastCheckpointUtc,stage;
        public string response;
        public int attemptNumber,bowShots;
        public double activeSeconds,combatSimulationSeconds,pausedSeconds,openSeconds,loadingSeconds,playerHP,bossHP,bossGuard;
        public double cumulativeActiveSeconds,cumulativeOpenSeconds;
        public List<BossSkillCount> skills=new List<BossSkillCount>();
    }
    [Serializable] public sealed class BossPlayState {
        public int schema=1,totalAttempts,clears,deaths,quits,interruptions,totalBowShots;
        public double activeSeconds,openSeconds,pausedSeconds,loadingSeconds,firstClearActiveSeconds=-1;
        public int firstClearAttempt;
        public List<BossSkillCount> skills=new List<BossSkillCount>();
        public BossPlayRecord session,attempt;
        public List<BossPlayRecord> pending=new List<BossPlayRecord>();
    }
    // Local durable records. Network delivery can consume this journal later.
    public sealed class BossPlayRecords {
        readonly string statePath,backupPath,journalPath,version,channel;
        readonly Func<BossPlayState,string> encodeState;
        readonly Func<string,BossPlayState> decodeState;
        readonly Func<BossPlayRecord,string> encodeRecord;
        readonly Func<string,BossPlayRecord> decodeRecord;
        readonly Func<string> utc;
        readonly HashSet<string> written=new HashSet<string>();
        double sinceSave;bool closed,recovering=true;
        public BossPlayState State{get;private set;}
        public BossPlayRecords(string folder,string version,string channel,Func<BossPlayState,string> encodeState,Func<string,BossPlayState> decodeState,Func<BossPlayRecord,string> encodeRecord,Func<string,BossPlayRecord> decodeRecord,Func<string> utc=null){
            this.version=version;this.channel=channel;this.encodeState=encodeState;this.decodeState=decodeState;this.encodeRecord=encodeRecord;this.decodeRecord=decodeRecord;this.utc=utc??(()=>DateTime.UtcNow.ToString("O"));
            Directory.CreateDirectory(folder);statePath=Path.Combine(folder,"state.json");backupPath=statePath+".bak";journalPath=Path.Combine(folder,"events.jsonl");
            State=ReadState(statePath)??ReadState(backupPath)??new BossPlayState();
            if(File.Exists(journalPath))foreach(var line in File.ReadLines(journalPath)){try{var r=decodeRecord(line);if(r!=null&&!string.IsNullOrEmpty(r.id))written.Add(r.id);}catch{}}
            DrainPending();
            if(State.attempt!=null)EndAttempt("interrupted","unexpected_exit_unknown",true);
            if(State.session!=null)EndSession("interrupted","unexpected_exit_unknown",true);
            recovering=false;State.session=NewRecord("session");Save();
        }
        BossPlayState ReadState(string path){try{if(!File.Exists(path))return null;var s=decodeState(File.ReadAllText(path));if(s==null||s.schema!=1||s.skills==null||s.pending==null)return null;
            // Unity inline serialization may reconstruct an empty object for a null field.
            if(s.session!=null&&string.IsNullOrEmpty(s.session.id))s.session=null;
            if(s.attempt!=null&&string.IsNullOrEmpty(s.attempt.id))s.attempt=null;
            s.pending.RemoveAll(r=>r==null||string.IsNullOrEmpty(r.id));return s;
        }catch{return null;}}
        BossPlayRecord NewRecord(string type){string now=utc();return new BossPlayRecord{id=Guid.NewGuid().ToString("N"),type=type,status="in_progress",version=version,channel=channel,startedUtc=now,lastCheckpointUtc=now};}
        public void BeginAttempt(){if(closed||State.attempt!=null)return;State.attempt=NewRecord("attempt");State.attempt.sessionId=State.session.id;State.attempt.attemptNumber=++State.totalAttempts;Save();}
        public void Tick(double seconds,bool paused,bool loading,bool fighting,string stage,double playerHP,double bossHP,double guard){
            if(closed||double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)return;
            State.openSeconds+=seconds;State.session.openSeconds+=seconds;
            if(paused){State.pausedSeconds+=seconds;State.session.pausedSeconds+=seconds;}
            else if(loading){State.loadingSeconds+=seconds;State.session.loadingSeconds+=seconds;}
            else {State.activeSeconds+=seconds;State.session.activeSeconds+=seconds;}
            Snapshot(State.session,stage,playerHP,bossHP,guard);
            if(State.attempt!=null){var a=State.attempt;a.openSeconds+=seconds;if(paused)a.pausedSeconds+=seconds;else if(loading)a.loadingSeconds+=seconds;else if(fighting)a.activeSeconds+=seconds;Snapshot(a,stage,playerHP,bossHP,guard);}
            sinceSave+=seconds;if(sinceSave>=5)Save();
        }
        static void Snapshot(BossPlayRecord r,string stage,double player,double boss,double guard){r.stage=stage;r.playerHP=player;r.bossHP=boss;r.bossGuard=guard;}
        public void Snapshot(string stage,double player,double boss,double guard){if(closed)return;Snapshot(State.session,stage,player,boss,guard);if(State.attempt!=null)Snapshot(State.attempt,stage,player,boss,guard);}
        public void SimulationStep(double seconds){if(State.attempt!=null&&!closed)State.attempt.combatSimulationSeconds+=seconds;}
        public void BowShot(){if(State.attempt==null||closed)return;State.totalBowShots++;State.attempt.bowShots++;State.session.bowShots++;}
        public void Response(string id,string outcome,string detail){if(closed||State.session==null||string.IsNullOrEmpty(id)||written.Contains(id))return;var r=NewRecord("boss_response");r.id=id;r.status=outcome;r.response=detail;r.sessionId=State.session.id;r.attemptNumber=State.totalAttempts;r.endedUtc=utc();AppendLine(encodeRecord(r));written.Add(id);}
        public void Analysis(string id,string category,string outcome,string detail){if(closed||State.session==null||State.attempt==null||string.IsNullOrEmpty(id)||written.Contains(id)||State.pending.Exists(p=>p.id==id))return;var r=NewRecord("boss_analysis");r.id=id;r.reason=category;r.status=outcome;r.response=detail;r.sessionId=State.session.id;r.attemptNumber=State.totalAttempts;r.endedUtc=utc();State.pending.Add(r);}
        static void Increment(List<BossSkillCount> skills,string skill){var c=skills.Find(x=>x.skill==skill);if(c==null){c=new BossSkillCount{skill=skill};skills.Add(c);}c.uses++;}
        public void Skill(string skill){if(closed||State.attempt==null||string.IsNullOrEmpty(skill))return;Increment(State.skills,skill);Increment(State.session.skills,skill);Increment(State.attempt.skills,skill);}
        public void EndAttempt(string status,string reason="",bool recovered=false){
            if(State.attempt==null||closed)return;var a=State.attempt;Complete(a,status,reason,recovered);
            if(status=="clear"){State.clears++;if(State.firstClearActiveSeconds<0){State.firstClearActiveSeconds=State.activeSeconds;State.firstClearAttempt=State.totalAttempts;}}
            else if(status=="death")State.deaths++;else if(status=="quit")State.quits++;else if(status=="interrupted")State.interruptions++;
            State.attempt=null;State.pending.Add(a);Save();DrainPending();Save();
        }
        void Complete(BossPlayRecord r,string status,string reason,bool recovered){r.status=status;r.reason=reason;r.endedUtc=recovered?r.lastCheckpointUtc:utc();r.cumulativeActiveSeconds=State.activeSeconds;r.cumulativeOpenSeconds=State.openSeconds;}
        void EndSession(string status,string reason,bool recovered){var s=State.session;if(s==null)return;Complete(s,status,reason,recovered);State.session=null;State.pending.Add(s);Save();DrainPending();Save();}
        public void Close(string reason="normal_exit"){if(closed)return;EndAttempt("quit",reason);EndSession("closed",reason,false);closed=true;}
        void DrainPending(){if(State.pending.Count==0)return;var rows=new StringBuilder();var ids=new HashSet<string>();foreach(var r in State.pending){if(written.Contains(r.id)||!ids.Add(r.id))continue;rows.Append(encodeRecord(r)).Append('\n');}if(rows.Length>0)AppendBatch(rows.ToString());foreach(string id in ids)written.Add(id);State.pending.Clear();}
        void AppendBatch(string rows){using(var stream=new FileStream(journalPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read)){if(stream.Length>0){stream.Position=stream.Length-1;if(stream.ReadByte()!=10){stream.Position=stream.Length;stream.WriteByte(10);}}stream.Position=stream.Length;byte[] bytes=Encoding.UTF8.GetBytes(rows);stream.Write(bytes,0,bytes.Length);stream.Flush(true);}}
        void AppendLine(string json){using(var stream=new FileStream(journalPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read)){if(stream.Length>0){stream.Position=stream.Length-1;if(stream.ReadByte()!=10){stream.Position=stream.Length;stream.WriteByte(10);}}stream.Position=stream.Length;byte[] bytes=Encoding.UTF8.GetBytes(json+"\n");stream.Write(bytes,0,bytes.Length);stream.Flush(true);}}
        public void Save(){
            string now=utc();if(!recovering){if(State.session!=null)State.session.lastCheckpointUtc=now;if(State.attempt!=null)State.attempt.lastCheckpointUtc=now;}
            string temp=statePath+".tmp";
            using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){byte[] bytes=Encoding.UTF8.GetBytes(encodeState(State));stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
            if(File.Exists(statePath))File.Replace(temp,statePath,backupPath);else File.Move(temp,statePath);sinceSave=0;DrainPending();
        }
    }
}
