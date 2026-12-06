using System;
using System.Collections.Generic;
namespace LogRush.Original {
    // Measured decoded MP3 RMS/peak, then grouped by role. Source audio and cue timing stay intact.
    // Calibration report: work/combat-audio-balance.json. BGM has its own unchanged ducking.
    public static class CombatAudioBalance {
        public static float PlayerGain(string clip){switch(clip){
            case "arrow-wall":return 0.46900f;
            case "boost":return 0.24380f;
            case "bow-draw":return 0.85000f;
            case "bow-fire":return 0.39307f;
            case "charge-stab":return 0.27870f;
            case "charge":return 0.35774f;
            case "coin":return 0.41220f;
            case "cut1":return 0.56673f;
            case "cut2":return 0.57958f;
            case "cut3":return 0.41217f;
            case "cut4":return 0.62219f;
            case "dash":return 0.28861f;
            case "dive-heavy":return 0.24080f;
            case "dive-land":return 0.64566f;
            case "enemy-swing":return 0.25292f;
            case "escape":return 0.40552f;
            case "guard":return 0.35246f;
            case "magic1-fire":return 0.39228f;
            case "magic2-fire":return 0.24374f;
            case "magic3-electric":return 0.34544f;
            case "magic3-erupt":return 0.35063f;
            case "magic3-rise":return 0.22829f;
            case "magic3-slam":return 0.32094f;
            case "pickup":return 0.21966f;
            case "roll":return 0.60752f;
            case "rush":return 0.42001f;
            case "spin-beam":return 0.41236f;
            case "step":return 0.33472f;
            case "swing1":return 0.38462f;
            case "swing2":return 0.36389f;
            case "swing3":return 0.72529f;
            case "swing4":return 0.27348f;
            case "upper":return 0.36190f;
            default:return .45f;
        }}
        public static float BossGain(string clip,float authoredGain){float trim;switch(clip){
            case "gog-charge":trim=0.73009f;break;
            case "gog-laser":trim=0.50254f;break;
            case "gog-melee":trim=0.73194f;break;
            case "gog-orb-windup":trim=1.18271f;break;
            case "gog-pillar-windup":trim=1.14818f;break;
            case "gog-pillar":trim=0.41476f;break;
            case "gog-swing":trim=0.75608f;break;
            case "kog-charge":trim=0.98820f;break;
            case "kog-dragon-slash":trim=0.65102f;break;
            case "kog-laser":trim=0.50346f;break;
            case "kog-melee":trim=0.73194f;break;
            case "kog-orb":trim=0.80345f;break;
            case "kog-pillar":trim=0.35274f;break;
            case "ultimate-warning":trim=0.70963f;break;
            case "orb-fire":trim=1.12081f;break;
            case "rush-step":trim=1.11574f;break;
            default:trim=1;break;
        }return Math.Min(.85f,Math.Max(0,authoredGain)*trim);}
    }
    // Only attenuate newly added copies of the same sound; never stop released tails or skip cues.
    // Separate keys for player/boss prevent player hits from masking a boss warning.
    public sealed class CombatAudioOverlap {
        struct Voice {public string Key;public double End;}
        readonly List<Voice> active=new List<Voice>();double lastTime=double.MinValue;
        public float Gain(string key,float gain,double seconds,double now,bool warning=false){
            if(now<lastTime)active.Clear();lastTime=now;
            int copies=0;
            for(int i=active.Count-1;i>=0;i--){if(active[i].End<=now)active.RemoveAt(i);else if(active[i].Key==key)copies++;}
            // Three or more tails get the same floor, so later shots remain audible.
            float scale=warning?1f:1f/(float)Math.Sqrt(1+Math.Min(3,copies));
            if(active.Count>=128)active.RemoveAt(0);
            active.Add(new Voice{Key=key,End=now+Math.Max(.01,seconds)});
            return gain*scale;
        }
    }
}
