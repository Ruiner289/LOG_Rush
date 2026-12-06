using System;
using System.Collections.Generic;

namespace LogRush {
    [Serializable] public class WeaponDef {
        public string id, name, family, effect, rarity;
        public float damage, speed, reach;
        public string[] next;
        public int icon;
        public WeaponDef(string i,string n,string f,float d,float s,float r,int art,string fx,string grade,params string[] branches) {
            id=i;name=n;family=f;damage=d;speed=s;reach=r;icon=art;effect=fx;rarity=grade;next=branches;
        }
    }
    public static class RushData {
        public static readonly Dictionary<string, WeaponDef> Weapons = new Dictionary<string, WeaponDef> {
            {"rong1",new WeaponDef("rong1","롱 소드","검",14,.34f,110,35,"긴 리치로 거리를 유지하는 기본 검","일반","rong2","bal1")},
            {"rong2",new WeaponDef("rong2","바스타드 소드","검",20,.32f,120,40,"기본 공격 위력 +10%","고급","rong4")},
            {"rong4",new WeaponDef("rong4","바이킹 소드","검",27,.30f,126,50,"물 인챈트 피해 증가","희귀","rw0")},
            {"rw0",new WeaponDef("rw0","니드호그","검",34,.29f,135,155,"가드 성공 후 공격 시 물 구체 발사","전설")},
            {"bal1",new WeaponDef("bal1","샐러맨더","검",19,.32f,110,70,"올려치기 위력 +25%","고급","bal2")},
            {"bal2",new WeaponDef("bal2","디 인페르노","검",26,.31f,115,75,"화염 인챈트에 특화","희귀","rw2")},
            {"rw2",new WeaponDef("rw2","설퍼라스","검",33,.30f,125,165,"화염 피해 증가 · 보스 속성 저항 관통","전설")},
            {"pow1",new WeaponDef("pow1","나무꾼의 도끼","도끼",19,.46f,104,55,"느리지만 묵직한 기본 공격","일반","pow2","axe1")},
            {"pow2",new WeaponDef("pow2","배틀 액스","도끼",26,.43f,112,60,"기본 공격 위력 +10%","고급","pow3")},
            {"pow3",new WeaponDef("pow3","기간틱 액스","도끼",34,.42f,120,65,"넓은 범위의 강한 타격","희귀","rw3")},
            {"rw3",new WeaponDef("rw3","길로틴","도끼",43,.40f,130,170,"회전베기 후 공중 내려찍기 연계 강화","전설")},
            {"axe1",new WeaponDef("axe1","룬액스","도끼",25,.39f,110,105,"기술을 섞기 좋은 균형형 도끼","고급","axe2")},
            {"axe2",new WeaponDef("axe2","벌킹 헬버드","도끼",33,.37f,132,110,"찌르기·내려찍기 강화, 번개 특화","희귀","rw9")},
            {"rw9",new WeaponDef("rw9","페이탈 스팅","도끼",41,.35f,142,200,"찌르기·내려찍기 강화, 번개 피해 증가","전설")},
            {"mace1",new WeaponDef("mace1","훈련용 망치","망치",21,.50f,94,85,"강한 넉백으로 공간 확보","일반","mace2")},
            {"mace2",new WeaponDef("mace2","메이스","망치",29,.47f,102,90,"기본 공격 위력 +10%","고급","mace3")},
            {"mace3",new WeaponDef("mace3","워해머","망치",37,.44f,112,95,"대지 인챈트에 특화","희귀","rw4")},
            {"rw4",new WeaponDef("rw4","본 크러셔","망치",47,.42f,124,175,"낮은 높이에서도 넓은 내려찍기 충격파","전설")}
        };
        // Prototype tuning, not a copy of the original game's numerical balance.
        public static readonly string[] AccessoryNames={"레더 글러브","남성용 피어싱","힐리스","허공답보 가이드북","뱀파이어 투쓰","루비 목걸이"};
        public static readonly string[] AccessoryEffects={"공격속도 +12%","최대 기력 +25","이동속도 +14%","올려치기 뒤 공중 기술 1회 추가","적 처치 시 체력 4 회복","최대 체력 +25"};
        public static readonly string[] PassiveNames={"타오르는 잔불","공중의 흐름","반격의 호흡","연속 수련","수집가의 주머니","전류 증폭"};
        public static readonly string[] PassiveEffects={"화염 피해 +25%","공중 기술 피해 +20%","가드 성공 시 기력 12 회복","기술 적중 시 기력 3 회복 (공격당 1회)","라운드 보상 골드 +20%","번개 피해 +25%"};
        public static readonly string[] ArmorNames={"전투모","야전상의","전투화","광전사의 투구","광전사의 갑옷","광전사의 그리브"};
        public static readonly string[] StageNames={"조가튼 숲 · 전초전","잿빛 채석장 · 돌파전"};
        public static readonly string[] RoundNames={"정찰대","원거리 지원","혼성 정예","수문장"};
        public static readonly string[] Elements={"없음","화염","물","번개","대지"};
    }
}
