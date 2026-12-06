using System;
using System.Collections.Generic;
using System.IO;

namespace LogRush {
    public sealed class BossAnalyticsEvent {
        public string name;
        public readonly Dictionary<string,object> values=new Dictionary<string,object>();
    }
    public static class BossAnalyticsEvents {
        static double Number(double n)=>double.IsNaN(n)||double.IsInfinity(n)?0:Math.Max(0,n);
        static BossAnalyticsEvent Context(string name,BossPlayRecord r,bool checkpoint,int sequence){
            var e=new BossAnalyticsEvent{name=name};e.values["log_record_id"]=r.id;e.values["log_record_type"]=checkpoint?"checkpoint":r.type??"unknown";
            e.values["log_status"]=checkpoint?"in_progress":r.status??"unknown";e.values["log_channel"]=r.channel??"unknown";e.values["log_attempt"]=r.attemptNumber;e.values["log_sequence"]=sequence;
            e.values["log_game_session"]=string.IsNullOrEmpty(r.sessionId)?r.id:r.sessionId;return e;
        }
        public static List<BossAnalyticsEvent> Build(BossPlayRecord r,bool checkpoint=false,int sequence=0){
            var result=new List<BossAnalyticsEvent>();if(r==null||string.IsNullOrEmpty(r.id))return result;
            var e=Context("log_boss_summary",r,checkpoint,sequence);
            e.values["log_active_seconds"]=Number(r.activeSeconds);e.values["log_total_seconds"]=Number(r.cumulativeActiveSeconds);
            e.values["log_open_seconds"]=Number(r.openSeconds);e.values["log_total_open_seconds"]=Number(r.cumulativeOpenSeconds);
            e.values["log_pause_seconds"]=Number(r.pausedSeconds);e.values["log_loading_seconds"]=Number(r.loadingSeconds);e.values["log_sim_seconds"]=Number(r.combatSimulationSeconds);
            e.values["log_bow_shots"]=Math.Max(0,r.bowShots);e.values["log_boss_hp"]=Number(r.bossHP);e.values["log_player_hp"]=Number(r.playerHP);
            e.values["log_reason"]=r.reason??"";e.values["log_started_utc"]=r.startedUtc??"";e.values["log_ended_utc"]=r.endedUtc??"";result.Add(e);
            if(r.skills!=null)foreach(var skill in r.skills){if(skill==null||skill.uses<=0||string.IsNullOrEmpty(skill.skill))continue;var use=Context("log_boss_skill",r,checkpoint,sequence);use.values["log_skill"]=skill.skill;use.values["log_uses"]=skill.uses;result.Add(use);}
            return result;
        }
    }
    // This outbox contains only sessions approved at the exit prompt. A later
    // declined session must never discard an earlier approved pending upload.
    public sealed class BossAnalyticsExitOutbox {
        readonly string journal;readonly Func<string,BossPlayRecord> decode;
        public string Folder{get;private set;}
        public BossAnalyticsExitOutbox(string folder,Func<string,BossPlayRecord> decode){journal=Path.Combine(folder,"events.jsonl");Folder=Path.Combine(folder,"AnalyticsOutbox");this.decode=decode;}
        public int ApproveSession(string sessionId){
            if(string.IsNullOrEmpty(sessionId)||!File.Exists(journal))return 0;
            Directory.CreateDirectory(Folder);string target=Path.Combine(Folder,"events.jsonl");var known=new HashSet<string>();
            if(File.Exists(target))foreach(var line in File.ReadLines(target)){try{var r=decode(line);if(r!=null&&!string.IsNullOrEmpty(r.id))known.Add(r.id);}catch{}}
            int count=0;
            foreach(var line in File.ReadLines(journal)){
                BossPlayRecord r=null;try{r=decode(line);}catch{}
                if(r==null||string.IsNullOrEmpty(r.id)||!(r.sessionId==sessionId||r.type=="session"&&r.id==sessionId)||!known.Add(r.id))continue;
                using(var stream=new FileStream(target,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read)){
                    if(stream.Length>0){stream.Position=stream.Length-1;if(stream.ReadByte()!=10){stream.Position=stream.Length;stream.WriteByte(10);}}
                    stream.Position=stream.Length;byte[] bytes=System.Text.Encoding.UTF8.GetBytes(line+"\n");stream.Write(bytes,0,bytes.Length);stream.Flush(true);
                }count++;
            }return count;
        }
    }
    // Cursor means handed to the SDK, not confirmed by the remote server.
    // The SDK owns offline retry; record ID/type/sequence/skill support deduplication.
    public sealed class BossAnalyticsReplay : IDisposable {
        readonly string journal,cursorPath;readonly Func<string,BossPlayRecord> decode;long position,readerLines;
        StreamReader reader;string retryLine;readonly System.Text.StringBuilder partial=new System.Text.StringBuilder();bool disposed;
        public long Position=>position;
        public long LinesRead{get;private set;}
        public BossAnalyticsReplay(string folder,Func<string,BossPlayRecord> decode,string cursorName="analytics-cursor.txt"){this.decode=decode;journal=Path.Combine(folder,"events.jsonl");cursorPath=Path.Combine(folder,cursorName);long n;if(File.Exists(cursorPath)&&long.TryParse(File.ReadAllText(cursorPath),out n)&&n>=0)position=n;}
        bool Open(){if(disposed)return false;if(reader!=null)return true;if(!File.Exists(journal))return false;reader=new StreamReader(new FileStream(journal,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete),System.Text.Encoding.UTF8,true,16384);readerLines=0;return true;}
        // Retain only one partial/rejected record. A newline commits a journal row;
        // an unfinished append must not advance the durable cursor or be discarded.
        string ReadLine(){int c;while((c=reader.Read())>=0){if(c==10){int count=partial.Length;if(count>0&&partial[count-1]=='\r')count--;string line=partial.ToString(0,count);partial.Clear();readerLines++;LinesRead++;return line;}partial.Append((char)c);}return null;}
        public void SkipExisting(){if(disposed)return;reader?.Dispose();reader=null;retryLine=null;partial.Clear();position=0;if(Open())while(ReadLine()!=null)position++;Save();}
        public int Pump(Func<BossPlayRecord,bool> enqueue,int limit=10){
            if(limit<=0||!Open())return 0;
            while(readerLines<position)if(ReadLine()==null)return 0;
            long before=position;int sent=0;
            try{while(sent<limit){if(retryLine==null)retryLine=ReadLine();if(retryLine==null)break;
                BossPlayRecord record=null;try{record=decode(retryLine);}catch{}
                if(record!=null&&!string.IsNullOrEmpty(record.id)){if(!enqueue(record))break;sent++;}
                position++;retryLine=null;
            }}finally{if(position!=before)Save();}return sent;
        }
        public void Dispose(){if(disposed)return;disposed=true;reader?.Dispose();reader=null;retryLine=null;partial.Clear();}
        void Save(){string temp=cursorPath+".tmp";File.WriteAllText(temp,position.ToString(System.Globalization.CultureInfo.InvariantCulture));if(File.Exists(cursorPath))File.Replace(temp,cursorPath,cursorPath+".bak");else File.Move(temp,cursorPath);}
    }
}
