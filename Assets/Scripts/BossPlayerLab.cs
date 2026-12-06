using UnityEngine;
using LogRush.Original;
namespace LogRush {
    public sealed partial class OriginalLab {
        bool bossPlayerHelp,bossApproachHelp=true;int bossPlayerBow=5;
        void ReadBossPlayerControls(){
            if(Input.GetKeyUp(KeyCode.LeftArrow)||Input.GetKeyUp(KeyCode.RightArrow))motor.DirectionRelease();
            if(Input.GetKeyUp(KeyCode.A)||Input.GetKeyUp(KeyCode.S)||Input.GetKeyUp(KeyCode.W)||Input.GetKeyUp(KeyCode.Q)||Input.GetKeyUp(KeyCode.F)||Input.GetKeyUp(KeyCode.R))actionInput.Release();
            direction=Input.GetKey(KeyCode.LeftArrow)?-1:Input.GetKey(KeyCode.RightArrow)?1:0;
            jumpHeld=Input.GetKey(KeyCode.Space);guardHeld=Input.GetKey(KeyCode.UpArrow);crouchHeld=Input.GetKey(KeyCode.DownArrow);jumpReleased|=Input.GetKeyUp(KeyCode.Space);
            attackHeld=Input.GetKey(KeyCode.A);thrustHeld=Input.GetKey(KeyCode.S);upperHeld=Input.GetKey(KeyCode.W);spinHeld=Input.GetKey(KeyCode.Q);
            attackPress|=Input.GetKeyDown(KeyCode.A);thrustPress|=Input.GetKeyDown(KeyCode.S);upperPress|=Input.GetKeyDown(KeyCode.W);spinPress|=Input.GetKeyDown(KeyCode.Q);leftPress|=Input.GetKeyDown(KeyCode.LeftArrow);rightPress|=Input.GetKeyDown(KeyCode.RightArrow);
        }
        BossLoadoutProfile bossLoadoutProfile;
        BossLoadoutProfile BossLoadout {
            get {
                if(bossLoadoutProfile==null){var asset=Resources.Load<TextAsset>(BossLoadoutProfile.ResourcePath);bossLoadoutProfile=asset==null?new BossLoadoutProfile():JsonUtility.FromJson<BossLoadoutProfile>(asset.text)??new BossLoadoutProfile();}
                return bossLoadoutProfile;
            }
        }
        void ApplyBossPlayerLoadout(){weaponIndex=System.Array.FindIndex(weapons,w=>w._wpname=="jurm4");accessoryIndex=System.Array.FindIndex(accessories,a=>a.key==BossLoadout.AccessoryKey);armorLevel=BossPhaseRules.TrialArmor;ApplyEquipment();}
        void UpdateBossPlayerEquipment(){
            if(Input.GetKeyDown(KeyCode.F1)){if(bossEncounter.Stage==BossEncounterStage.Approach)bossApproachHelp=!bossApproachHelp;else if(BossDevelopmentTools)bossPlayerHelp=!bossPlayerHelp;}
            if(paused||motor.Action||motor.Airborne||battle.PlayerDead)return;
            // Yonggung is fixed; no bow cycling in the encounter.
            // The separate Vampire Tooth build selects acce12 through its resource profile.
        }
        GUIStyle bossSkillGuideStyle;
        void DrawBossPlayerSkills(){
            bool approach=bossEncounter.Stage==BossEncounterStage.Approach;
            if(!BossDevelopmentTools&&!approach)return;
            if(!approach&&bossInfoVisible){Box(new Rect(10,103,390,22),new Color(0,0,0,.65f));Text(new Rect(15,104,380,20),"성전사 세트 · 용궁 · 무한 화살 · F1 조작법",tiny);}
            if(approach?!bossApproachHelp:!bossPlayerHelp)return;
            if(bossSkillGuideStyle==null)bossSkillGuideStyle=new GUIStyle(tiny){fontSize=11,wordWrap=false,alignment=TextAnchor.UpperLeft};
            Box(new Rect(10,76,364,238),new Color(0,0,0,.86f));
            Text(new Rect(20,82,346,226),
                "기술 연습 · F1로 안내 접기/펼치기\n"+
                "←→ 이동 / 같은 방향 두 번: 질주 / Space 점프\n"+
                "↑ 가드 / ↓ 앉기 / 방향+↓ 구르기\n"+
                "A 기본·공중 공격 / 질주 중 A 돌진 공격\n"+
                "S 찌르기 / 공중 S 내려찍기\n"+
                "질주+방향+S 차지 베기 (멘탈33)\n"+
                "W 올려치기 / Q 회전베기 · 공중 각 2회\n"+
                "적중 후 S·W·Q: 기력 소모 강제 연계\n"+
                "허용 구간 ↑·Space: 가드·점프 연계\n"+
                "가드 성공 후 A 반격 / 피격 중 Space 탈출\n"+
                "F 활 준비·발사 / ↑↓ 조준 · 무한 화살\n"+
                "E 짧게 누르고 놓기: 마공1 (멘탈25)\n"+
                "E 놓을 때 ← 또는 →: 마공2 (멘탈75)\n"+
                "E 놓을 때 ↓, 좌우 없이: 마공3 (멘탈100)\n"+
                "멘탈100에서 E 길게 유지: 레이지\n"+
                "절므니 소드 · 성전사 세트 · 용궁 / Esc 일시정지",bossSkillGuideStyle);
        }
    }
}
