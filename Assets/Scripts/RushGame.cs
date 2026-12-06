using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LogRush {
    public sealed class RushGame : MonoBehaviour {
        public enum Phase { Title, Camp, Battle, Reward, Dead, Victory }
        [Serializable] public sealed class Foe {
            public Vector2 p; public float hp,max,attack,cool,wind,hit,vy,burn,burnTick; public int kind,pattern; public bool boss;
            public Foe(float x,int type,int stage,bool elite=false) { p=new Vector2(x,Ground);kind=type;boss=elite;max=hp=elite?420+stage*160:42+stage*14+type*12;attack=elite?18+stage*4:8+type*3+stage*2;cool=.7f+Mathf.Abs(x%3)*.2f; }
        }
        public sealed class Shot { public Vector2 p,v;public float life,damage;public bool enemy;public int element; }
        public sealed class Drop { public Vector2 p,v;public float heal;public int type; }
        public sealed class Prop { public float x,hp;public bool barrel; }
        public sealed class Pop { public Vector2 p;public string text;public Color color;public float life=1; }
        public sealed class Offer { public int category,id,price;public bool sold; }
        public sealed class FX { public Vector2 p;public float radius,life,max;public Color color; }
        public const float Ground=548;
        public Phase phase=Phase.Title;
        public int stage,round,gold=80,materials=0,upgrade,evoCount,element,seed,totalKills;
        public string weaponId="rong1",nickname="";
        public float hp=120,sp=100,px=240,py=Ground,vy,facing=1;
        public readonly List<Foe> foes=new List<Foe>();
        public readonly List<Shot> shots=new List<Shot>();
        public readonly List<Drop> drops=new List<Drop>();
        public readonly List<Prop> props=new List<Prop>();
        public readonly List<Pop> pops=new List<Pop>();
        public readonly List<FX> effects=new List<FX>();
        public readonly List<Offer> offers=new List<Offer>();
        public readonly Dictionary<int,int> accessoryOwned=new Dictionary<int,int>();
        public readonly Dictionary<int,int> passives=new Dictionary<int,int>();
        public int[] equipped={-1,-1},armor={-1,-1,-1},armorPlus={0,0,0};
        System.Random rng;
        Font font; GUIStyle text,small,bold,title,button;
        Texture2D white,circle; readonly Dictionary<string,Texture2D[]> art=new Dictionary<string,Texture2D[]>();
        float attackCd,poseTimer,poseDuration=.3f,invul,dash,guardBuff,spinLink,spawnClock,clearDelay=.8f,timeAlive;
        int spawnIndex,spawnGoal,skillAir;string pose="hero",notice="",tab="商店";float noticeTime;
        bool guarding,moving,paused,help,confirmedRestart;Vector2 attackCenter;float attackRadius;
        Color accent=new Color(.91f,.68f,.34f),ink=new Color(.055f,.075f,.085f);
        readonly Color pale=new Color(.89f,.90f,.82f);
        AudioSource audioSource;AudioClip hitClip;bool mute;
        bool smokeMode;string smokePath;int smokeStep;float smokeWait;
        public WeaponDef Weapon=>RushData.Weapons[weaponId];
        public float MaxHP=>120+(HasAcc(5)?25+AccLevel(5)*6:0)+armor.Count(a=>a>=0)*8+armorPlus.Sum()*3+(FullSet(0)?30:0);
        public float MaxSP=>100+(HasAcc(1)?25+AccLevel(1)*5:0);
        public float Defense=>armor.Count(a=>a>=0)*4+armorPlus.Sum()*2+(FullSet(0)?8:0);
        public bool FullSet(int s)=>armor.All(a=>a>=0&&a/3==s);
        public bool HasAcc(int id)=>equipped.Contains(id);
        public int AccLevel(int id)=>accessoryOwned.TryGetValue(id,out int n)?n:0;
        public int Passive(int id)=>passives.TryGetValue(id,out int n)?n:0;

        void Awake() {
            Application.targetFrameRate=60;Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            font=Resources.Load<Font>("Fonts/Korean");white=Texture2D.whiteTexture;
            circle=new Texture2D(64,64,TextureFormat.RGBA32,false);for(int y=0;y<64;y++)for(int x=0;x<64;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));circle.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(32-d)));}circle.Apply();
            foreach(string key in new[]{"hero","run","guard","jump","attack","thrust","upper","spin","wolf","goblin","boss","merchant","weapon","food"})art[key]=Resources.LoadAll<Texture2D>("Art").Where(t=>t.name.StartsWith(key+"_")).OrderBy(t=>t.name).ToArray();
            audioSource=gameObject.AddComponent<AudioSource>();float[] samples=new float[2205];for(int i=0;i<samples.Length;i++)samples[i]=Mathf.Sin(i*.13f)*(1-i/(float)samples.Length)*.12f;hitClip=AudioClip.Create("impact",samples.Length,1,22050,false);hitClip.SetData(samples,0);
            string[] args=Environment.GetCommandLineArgs();smokeMode=args.Contains("--smoke");int index=Array.IndexOf(args,"--report");smokePath=index>=0&&index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"smoke.json");
        }
        void Styles() {
            if(text!=null)return;
            text=new GUIStyle(GUI.skin.label){font=font,fontSize=18,wordWrap=true,richText=false};text.normal.textColor=pale;
            small=new GUIStyle(text){fontSize=14};bold=new GUIStyle(text){fontSize=22,fontStyle=FontStyle.Bold};title=new GUIStyle(text){fontSize=46,fontStyle=FontStyle.Bold};
            button=new GUIStyle(GUI.skin.button){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter,wordWrap=true};
        }
        public void NewRun(string id,int fixedSeed=0) {
            weaponId=id;seed=fixedSeed!=0?fixedSeed:Environment.TickCount;rng=new System.Random(seed);stage=round=upgrade=evoCount=element=totalKills=0;gold=80;materials=0;
            equipped=new[]{-1,-1};armor=new[]{-1,-1,-1};armorPlus=new[]{0,0,0};accessoryOwned.Clear();passives.Clear();ClearWorld();
            hp=MaxHP;sp=MaxSP;px=240;py=Ground;vy=0;paused=false;confirmedRestart=false;phase=Phase.Camp;RollShop();Toast("무기를 선택했습니다. 정비를 마치고 출발하세요.");
        }
        public void ClearWorld(){foes.Clear();shots.Clear();drops.Clear();props.Clear();effects.Clear();pops.Clear();spawnIndex=spawnGoal=0;spawnClock=0;clearDelay=.8f;attackCd=poseTimer=invul=dash=guardBuff=spinLink=0;guarding=false;}
        public void StartRound() {
            ClearWorld();px=220;py=Ground;vy=0;sp=MaxSP;skillAir=0;phase=Phase.Battle;
            props.Add(new Prop{x=650,hp=25,barrel=true});props.Add(new Prop{x=850,hp=45,barrel=false});
            if(round==3){foes.Add(new Foe(1030,stage==0?3:4,stage,true));spawnGoal=spawnIndex=1;}
            else {spawnGoal=3+round*2+stage;SpawnNext();spawnClock=1.0f;}
            Toast(round==3?"보스의 붉은 공격 예고를 보고 가드하거나 피하세요.":"적과 오브젝트를 활용하세요. 전멸시키면 정비로 돌아갑니다.");
        }
        void SpawnNext(){if(spawnIndex>=spawnGoal)return;int kind=round==0?spawnIndex%2:(spawnIndex+stage)%3;float x=spawnIndex%2==0?1120:150;foes.Add(new Foe(x,kind,stage));spawnIndex++;Pulse(new Vector2(x,Ground-25),40,new Color(.5f,.8f,.55f));}
        public void RollShop(){offers.Clear();int[] a=Enumerable.Range(0,6).OrderBy(_=>rng.Next()).ToArray(),p=Enumerable.Range(0,6).OrderBy(_=>rng.Next()).ToArray();for(int i=0;i<3;i++)offers.Add(new Offer{category=0,id=a[i],price=45+stage*12});for(int i=0;i<3;i++)offers.Add(new Offer{category=1,id=p[i],price=55+stage*10});for(int i=0;i<3;i++)offers.Add(new Offer{category=2,id=(i+round+stage)%6,price=35+(i+round+stage)%6/3*20});}
        public bool Spend(int amount,int material=0){if(gold<amount||materials<material){Toast("골드 또는 재료가 부족합니다.");return false;}gold-=amount;materials-=material;return true;}
        public bool UpgradeWeapon(){int cost=30+upgrade*20;if(upgrade>=5){Toast("시연 강화 한도는 +5입니다.");return false;}if(!Spend(cost))return false;upgrade++;Toast(Weapon.name+" +"+upgrade+" 강화 완료");return true;}
        public bool Evolve(string id){if(!Weapon.next.Contains(id)||!Spend(60+evoCount*35,3+evoCount))return false;weaponId=id;evoCount++;Toast(Weapon.name+"로 제련했습니다. +강화는 유지됩니다.");return true;}
        public bool Buy(Offer o){if(o.sold)return false;if(o.category==0&&accessoryOwned.ContainsKey(o.id)){Toast("이미 소유한 장신구입니다. 장비 탭에서 강화할 수 있습니다.");return false;}if(o.category==1&&Passive(o.id)>=2){Toast("같은 패시브는 최대 2개까지 적용됩니다.");return false;}if(o.category==2&&armor[o.id%3]==o.id){Toast("이미 장착한 방어구입니다.");return false;}if(!Spend(o.price))return false;o.sold=true;
            if(o.category==0){accessoryOwned[o.id]=0;int slot=Array.IndexOf(equipped,-1);if(slot>=0)equipped[slot]=o.id;}
            if(o.category==1)passives[o.id]=Passive(o.id)+1;
            if(o.category==2){armor[o.id%3]=o.id;Toast("방어구 교체 · 해당 부위의 강화 수치는 유지됩니다.");}
            hp=Mathf.Min(hp,MaxHP);sp=Mathf.Min(sp,MaxSP);return true;}
        public bool BuyFood(int type){int[] prices={12,20,32};float[] heal={18,30,48};if(!Spend(prices[type]))return false;drops.Add(new Drop{p=new Vector2(560,Ground-65),v=new Vector2(-80,-120),heal=heal[type],type=type});Toast("음식을 바닥에 던졌습니다. 가까이 가서 주워 먹으세요.");return true;}
        public void TakeFood(Drop d){hp=Mathf.Min(MaxHP,hp+d.heal);PopAt(d.p,"+"+d.heal+" HP",new Color(.6f,1,.5f));}
        void Toast(string s){notice=s;noticeTime=4;}
        void PopAt(Vector2 p,string s,Color c){pops.Add(new Pop{p=p,text=s,color=c});}
        void Pulse(Vector2 p,float r,Color c){effects.Add(new FX{p=p,radius=r,life=.35f,max=.35f,color=c});}
        public void Attack(string move) {
            if(phase!=Phase.Battle||attackCd>0||dash>0)return;
            bool air=py<Ground-10;float cost=move=="attack"?0:move=="thrust"?15:move=="upper"?22:move=="spin"?24:move=="bow"?8:30;
            if(sp<cost){Toast("기력이 부족합니다.");return;}
            if(air&&(move=="upper"||move=="spin")&&skillAir>=2+(HasAcc(3)?1:0))return;
            if(air&&(move=="upper"||move=="spin"))skillAir++;
            sp-=cost;float haste=(HasAcc(0)?1.12f+AccLevel(0)*.03f:1)*(FullSet(1)?1.1f:1);attackCd=(move=="attack"?Weapon.speed:move=="bow"?.42f:.55f)/haste;pose=move=="bow"||move=="magic"?"thrust":move;poseTimer=poseDuration=attackCd;
            if(move=="bow"||move=="magic"){shots.Add(new Shot{p=new Vector2(px+facing*30,py-50),v=new Vector2(facing*(move=="bow"?650:450),0),damage=Damage()*(move=="bow"?.8f:1.8f),life=2,element=move=="magic"?Mathf.Max(1,element):0});return;}
            if(move=="thrust"&&air){pose="upper";vy=600;float r=weaponId=="rw4"?210:125;HitArea(new Vector2(px,Ground-15),r,Damage()*1.4f*(weaponId=="rw3"&&spinLink>0?1.5f:1),"slam");Pulse(new Vector2(px,Ground),r,ElementColor());return;}
            float reach=Weapon.reach*(move=="thrust"?1.45f:move=="spin"?1.3f:1);float multiplier=move=="thrust"?1.45f:move=="upper"?1.2f:move=="spin"?.9f:1;
            if((weaponId=="axe2"||weaponId=="rw9")&&move=="thrust")multiplier*=1.25f;
            if(weaponId=="bal1"&&move=="upper")multiplier*=1.25f;
            if(weaponId=="rong2"&&move=="attack"||weaponId=="pow2"&&move=="attack"||weaponId=="mace2"&&move=="attack")multiplier*=1.1f;
            attackCenter=new Vector2(px+(move=="spin"?0:facing*reach*.55f),py-45);attackRadius=reach;HitArea(attackCenter,reach,Damage()*multiplier*(air?1+.2f*Passive(1):1),move);
            if(move=="upper"){vy=-390;foreach(var f in foes)if(!f.boss&&Mathf.Abs(f.p.x-px)<reach)f.vy=-310;}
            if(move=="spin")spinLink=1.5f;
            if(weaponId=="rw0"&&guardBuff>0){guardBuff=0;shots.Add(new Shot{p=new Vector2(px,py-50),v=new Vector2(facing*430,0),life=2,damage=Damage()*1.4f,element=2});}
        }
        float Damage(){return (Weapon.damage+upgrade*4)*(FullSet(1)?1.18f:1)*(guardBuff>0?1.25f:1);}
        void HitArea(Vector2 center,float range,float damage,string move){bool hitAny=false;foreach(var f in foes.ToArray()){float dx=Mathf.Abs(f.p.x-center.x),dy=Mathf.Abs(f.p.y-40-center.y);if(dx<range&&(dy<90||f.boss&&dy<160)){HurtFoe(f,damage,element);hitAny=true;if(move!="attack"&&!f.boss)f.p.x+=facing*(Weapon.family=="망치"?36:16);}}
            foreach(var p in props.ToArray())if(Mathf.Abs(p.x-center.x)<range){p.hp-=damage;if(p.hp<=0){props.Remove(p);if(p.barrel)Explode(p.x);else if(rng.NextDouble()<.5)drops.Add(new Drop{p=new Vector2(p.x,Ground-40),heal=18,type=0});}}
            if(hitAny&&move!="attack")sp=Mathf.Min(MaxSP,sp+Passive(3)*3);if(hitAny&&!mute)audioSource.PlayOneShot(hitClip);}
        void HurtFoe(Foe f,float raw,int elem){if(f.hp<=0)return;float bonus=0;if(elem>0){bonus=raw*.18f;if(elem==1)bonus*=1+.25f*Passive(0);if(elem==3)bonus*=1+.25f*Passive(5);if(elem==1&&(weaponId=="bal2"||weaponId=="rw2"))bonus*=2.0f;if(elem==2&&(weaponId=="rong4"||weaponId=="rw0"))bonus*=1.7f;if(elem==3&&(weaponId=="axe2"||weaponId=="rw9"))bonus*=1.8f;if(elem==4&&(weaponId=="mace3"||weaponId=="rw4"))bonus*=1.7f;if(f.boss&&weaponId!="rw2")bonus*=.7f;}
            float amount=raw+bonus;f.hp-=amount;f.hit=.15f;PopAt(f.p+new Vector2(-14,-85),Mathf.RoundToInt(amount).ToString(),elem==0?pale:ElementColor(elem));if(elem==1)f.burn=2;
            if(f.hp<=0){totalKills++;if(HasAcc(4))hp=Mathf.Min(MaxHP,hp+4+AccLevel(4));if(!f.boss&&rng.NextDouble()<.18)drops.Add(new Drop{p=f.p+new Vector2(0,-45),v=new Vector2(0,-130),heal=18,type=0});Pulse(f.p+new Vector2(0,-30),f.boss?100:28,new Color(.9f,.72f,.4f));}}
        void Explode(float x){Pulse(new Vector2(x,Ground-25),145,new Color(1,.42f,.15f));foreach(var f in foes.ToArray())if(Mathf.Abs(f.p.x-x)<145)HurtFoe(f,65,1);if(phase==Phase.Battle&&Mathf.Abs(px-x)<125)HurtPlayer(18,x);}
        void HurtPlayer(float damage,float source){if(phase!=Phase.Battle||hp<=0||invul>0||dash>0)return;if(guarding&&Mathf.Sign(source-px)==facing&&sp>=damage*.65f){sp-=damage*.65f;guardBuff=1.8f;invul=.15f;sp=Mathf.Min(MaxSP,sp+12*Passive(2));PopAt(new Vector2(px-25,py-90),"GUARD",new Color(.5f,.85f,1));return;}
            float dealt=damage*100/(100+Defense);hp-=dealt;invul=.7f;px=Mathf.Clamp(px+Mathf.Sign(px-source)*22,70,1210);PopAt(new Vector2(px,py-90),"-"+Mathf.CeilToInt(dealt),new Color(1,.45f,.4f));if(hp<=0){hp=0;phase=Phase.Dead;shots.Clear();guarding=false;}}
        void OnApplicationFocus(bool focus){if(!focus&&!smokeMode&&phase==Phase.Battle)paused=true;}
        void Update(){float dt=Mathf.Min(Time.deltaTime,.04f);noticeTime-=dt;if(smokeMode){SmokeTick(dt);return;}
            if(Input.GetKeyDown(KeyCode.F1))help=!help;if(Input.GetKeyDown(KeyCode.M)){mute=!mute;audioSource.mute=mute;}
            if(Input.GetKeyDown(KeyCode.Escape)){if(help)help=false;else paused=!paused;}
            if(paused||help||phase==Phase.Title||phase==Phase.Dead||phase==Phase.Victory)return;
            Tick(dt,true);
        }
        public void Tick(float dt,bool input){timeAlive+=dt;attackCd=Mathf.Max(0,attackCd-dt);poseTimer-=dt;invul-=dt;dash-=dt;guardBuff-=dt;spinLink-=dt;
            for(int i=pops.Count-1;i>=0;i--){pops[i].life-=dt;pops[i].p.y-=30*dt;if(pops[i].life<=0)pops.RemoveAt(i);}for(int i=effects.Count-1;i>=0;i--){effects[i].life-=dt;if(effects[i].life<=0)effects.RemoveAt(i);}
            if(input&&(phase==Phase.Battle||phase==Phase.Camp)){float dir=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);moving=dir!=0;guarding=phase==Phase.Battle&&Input.GetKey(KeyCode.UpArrow)&&py>=Ground-1;float speed=235*(HasAcc(2)?1.14f+AccLevel(2)*.03f:1);if(guarding)speed*=.25f;
                if(dir!=0&&dash<=0){facing=dir;px+=dir*speed*dt;}if(Input.GetKeyDown(KeyCode.Space)&&py>=Ground-1){vy=-480;skillAir=0;}
                if(phase==Phase.Battle){if(Input.GetKeyDown(KeyCode.LeftShift)&&sp>=12&&dash<=0){sp-=12;dash=.17f;}if(Input.GetKey(KeyCode.A))Attack("attack");if(Input.GetKeyDown(KeyCode.S))Attack("thrust");if(Input.GetKeyDown(KeyCode.W))Attack("upper");if(Input.GetKeyDown(KeyCode.Q))Attack("spin");if(Input.GetKeyDown(KeyCode.F))Attack("bow");if(Input.GetKeyDown(KeyCode.E))Attack("magic");}
                if(phase==Phase.Camp&&Input.GetKeyDown(KeyCode.Return))StartRound();}
            if(dash>0)px+=facing*720*dt;px=Mathf.Clamp(px,65,1215);float old=py;vy+=1180*dt;py+=vy*dt;if(py>=Ground){py=Ground;vy=0;skillAir=0;}
            if(phase==Phase.Battle){foreach(var p in props)if(!p.barrel&&Mathf.Abs(px-p.x)<44&&py>Ground-40)p.x=Mathf.Clamp(p.x+(px>=p.x?-1:1)*90*dt,100,1180);}
            hp=Mathf.Min(hp,MaxHP);sp=Mathf.Min(MaxSP,sp+dt*(guarding?7:24));
            foreach(var d in drops.ToArray()){d.v.y+=550*dt;d.p+=d.v*dt;if(d.p.y>Ground-12){d.p.y=Ground-12;d.v=Vector2.zero;}if(Mathf.Abs(d.p.x-px)<30&&Mathf.Abs(d.p.y-(py-15))<60){TakeFood(d);drops.Remove(d);}}
            if(phase!=Phase.Battle)return;
            if(spawnIndex<spawnGoal){spawnClock-=dt;if(spawnClock<=0){SpawnNext();spawnClock=1.7f;}}
            foreach(var f in foes.ToArray()){if(f.hp<=0){foes.Remove(f);continue;}f.hit-=dt;f.cool-=dt;
                if(f.burn>0){f.burn-=dt;f.burnTick-=dt;if(f.burnTick<=0){f.hp-=3;f.burnTick=.4f;if(f.hp<=0){f.hp=1;HurtFoe(f,1,0);continue;}}}
                f.vy+=1100*dt;f.p.y=Mathf.Min(Ground,f.p.y+f.vy*dt);if(f.p.y>=Ground)f.vy=0;
                float delta=px-f.p.x;
                if(f.wind>0){f.wind-=dt;if(f.wind<=0)FoeStrike(f);continue;}
                if(f.boss){if(f.cool<=0){f.wind=.7f;f.pattern=(f.pattern+1)%3;f.cool=1.6f;}}
                else if(f.kind==2){if(Mathf.Abs(delta)<240)f.p.x-=Mathf.Sign(delta)*28*dt;if(f.cool<=0){f.wind=.6f;f.cool=2.2f;}}
                else {if(Mathf.Abs(delta)>55)f.p.x+=Mathf.Sign(delta)*(f.kind==0?75:105)*dt;if(f.cool<=0&&Mathf.Abs(delta)<85){f.wind=.4f;f.cool=1.1f;}}
                f.p.x=Mathf.Clamp(f.p.x,65,1215);
            }
            for(int i=shots.Count-1;i>=0;i--){var s=shots[i];s.life-=dt;s.p+=s.v*dt;if(s.enemy){if(Vector2.Distance(s.p,new Vector2(px,py-40))<30){HurtPlayer(s.damage,s.p.x-s.v.x*.02f);s.life=0;}}else{foreach(var f in foes)if(f.hp>0&&Vector2.Distance(s.p,f.p-new Vector2(0,f.boss?90:38))<(f.boss?85:34)){HurtFoe(f,s.damage,s.element);s.life=0;break;}}if(s.life<=0||s.p.x<0||s.p.x>1280)shots.RemoveAt(i);}
            if(phase==Phase.Battle&&spawnIndex>=spawnGoal&&foes.All(f=>f.hp<=0)){clearDelay-=dt;if(clearDelay<=0)CompleteRound();}
        }
        void FoeStrike(Foe f){if(f.boss){if(f.pattern==0){if(Mathf.Abs(px-f.p.x)<180)HurtPlayer(f.attack*1.4f,f.p.x);Pulse(f.p-new Vector2(0,10),180,new Color(.9f,.28f,.2f));}
                else if(f.pattern==1){for(int i=-1;i<=1;i++)shots.Add(new Shot{p=f.p-new Vector2(0,90),v=new Vector2(Mathf.Sign(px-f.p.x)*220,i*65),enemy=true,damage=f.attack,life=5});}
                else {float sign=Mathf.Sign(px-f.p.x);float old=f.p.x;f.p.x=Mathf.Clamp(f.p.x+sign*240,100,1180);if(px>Mathf.Min(old,f.p.x)-30&&px<Mathf.Max(old,f.p.x)+30&&py>Ground-70)HurtPlayer(f.attack,old);Pulse(f.p-new Vector2(0,20),75,new Color(.9f,.4f,.2f));}}
            else if(f.kind==2)shots.Add(new Shot{p=f.p-new Vector2(0,43),v=(new Vector2(px,py-40)-(f.p-new Vector2(0,43))).normalized*230,enemy=true,damage=f.attack,life=5});
            else if(Mathf.Abs(px-f.p.x)<95&&Mathf.Abs(py-f.p.y)<80)HurtPlayer(f.attack,f.p.x);}
        public void CompleteRound(){if(phase!=Phase.Battle)return;int reward=Mathf.RoundToInt((50+round*10+stage*15)*(1+.2f*Passive(4)));gold+=reward;materials+=round==3?4:2;shots.Clear();foes.Clear();props.Clear();phase=Phase.Reward;guarding=false;Toast("라운드 클리어 · "+reward+" G / 재료 +"+(round==3?4:2));}
        public void ToCamp(){if(phase!=Phase.Reward)return;round++;if(round>=4){round=0;stage++;if(stage>=2){phase=Phase.Victory;return;}}ClearWorld();px=300;py=Ground;phase=Phase.Camp;RollShop();}
        Color ElementColor(int e=-1){switch(e<0?element:e){case 1:return new Color(1,.48f,.25f);case 2:return new Color(.35f,.75f,1);case 3:return new Color(1,.88f,.35f);case 4:return new Color(.6f,.83f,.35f);default:return pale;}}
        void Box(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),white);GUI.color=Color.white;}
        void Disc(float x,float y,float r,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2),circle);GUI.color=Color.white;}
        void Label(float x,float y,float w,float h,string s,GUIStyle style=null,Color? color=null){Color old=(style??text).normal.textColor;if(color.HasValue)(style??text).normal.textColor=color.Value;GUI.Label(new Rect(x,y,w,h),s,style??text);(style??text).normal.textColor=old;}
        bool Btn(float x,float y,float w,float h,string label,bool enabled=true){bool old=GUI.enabled;GUI.enabled=enabled;GUI.backgroundColor=new Color(.3f,.38f,.37f);bool clicked=GUI.Button(new Rect(x,y,w,h),label,button);GUI.backgroundColor=Color.white;GUI.enabled=old;return clicked;}
        void Line(Vector2 a,Vector2 b,float width,Color c){Matrix4x4 matrix=GUI.matrix;Vector2 v=b-a;GUIUtility.RotateAroundPivot(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,a);Box(a.x,a.y,v.magnitude,width,c);GUI.matrix=matrix;}
        void Sprite(string key,int frame,float x,float bottom,float height,bool flip=false,Color? tint=null){if(!art.TryGetValue(key,out var frames)||frames.Length==0)return;Texture2D t=frames[Mathf.Abs(frame)%frames.Length];float w=height*t.width/t.height;GUI.color=tint??Color.white;GUI.DrawTextureWithTexCoords(new Rect(x-w/2,bottom-height,w,height),t,new Rect(flip?1:0,0,flip?-1:1,1));GUI.color=Color.white;}
        void WeaponIcon(int id,float x,float y,float size){if(art["weapon"].Length==0)return;Texture2D t=art["weapon"].FirstOrDefault(a=>a.name=="weapon_"+id.ToString("D2"))??art["weapon"][0];GUI.DrawTexture(new Rect(x,y,size,size),t,ScaleMode.ScaleToFit,true);}
        void Background(){Color sky=stage==0?new Color(.12f,.22f,.21f):new Color(.18f,.17f,.22f);Box(0,0,1280,720,sky);Disc(1050,190,85,new Color(.76f,.70f,.47f,.11f));
            for(int layer=0;layer<2;layer++){Color c=layer==0?new Color(.095f,.16f,.16f):new Color(.07f,.12f,.12f);for(int i=0;i<12;i++){float x=i*125+Mathf.Sin(i*4.3f)*30-layer*60;if(stage==0){Box(x,180+i%3*40,17+layer*18,390,c);Disc(x+10,230,80+layer*22,c);Disc(x-20,330,95,c);}else{Box(x,270+i%4*35,75,300,c);Line(new Vector2(x,300),new Vector2(x+100,240),14,c);}}}
            Box(0,Ground+4,1280,172,new Color(.06f,.09f,.09f));Box(0,Ground,1280,7,stage==0?new Color(.30f,.43f,.29f):new Color(.45f,.36f,.27f));for(int i=0;i<32;i++){float x=(i*137)%1280;Box(x,Ground+20+(i%5)*25,12+i%9*3,3,new Color(.15f,.18f,.15f));}
            for(int i=0;i<18;i++){float x=(i*137+timeAlive*(5+i%3))%1280;float y=180+(i*67)%340;Disc(x,y,1.4f,new Color(.7f,.85f,.5f,.35f));}}
        void World(){foreach(var p in props){float w=p.barrel?32:45;Box(p.x-w/2,Ground-42,w,42,p.barrel?new Color(.52f,.25f,.13f):new Color(.39f,.32f,.21f));Box(p.x-w/2,Ground-35,w,4,new Color(.14f,.16f,.14f));Box(p.x-w/2,Ground-10,w,4,new Color(.14f,.16f,.14f));if(p.barrel)Label(p.x-8,Ground-34,20,30,"!",bold,accent);else {Line(new Vector2(p.x-18,Ground-38),new Vector2(p.x+18,Ground-5),3,new Color(.19f,.2f,.16f));}}
            foreach(var d in drops){Disc(d.p.x,d.p.y,14,new Color(.9f,.7f,.34f,.2f));Color c=d.type==0?new Color(.88f,.32f,.22f):d.type==1?new Color(.62f,.37f,.8f):new Color(.8f,.2f,.14f);Disc(d.p.x,d.p.y,8,c);Label(d.p.x-25,d.p.y-29,60,20,new[]{"사과","포도","고기"}[d.type],small);}
            foreach(var f in foes){if(f.hp<=0)continue;float h=f.boss?stage==0?200:172:74;bool flip=px<f.p.x;Color tint=f.hit>0?new Color(1,.55f,.4f):f.boss&&stage==1?new Color(.78f,.72f,.6f):Color.white;Disc(f.p.x,Ground+4,f.boss?70:25,new Color(0,0,0,.2f));Sprite(f.boss?"boss":f.kind==0?"goblin":"wolf",(int)(timeAlive*8),f.p.x,f.p.y,h,flip,tint);
                if(f.kind==2&&!f.boss){Disc(f.p.x,f.p.y-87,7,accent);Label(f.p.x-30,f.p.y-115,80,25,"투척수",small,accent);}
                if(f.wind>0){Disc(f.p.x,f.p.y-h-12,9,new Color(1,.22f,.13f));if(f.boss&&f.pattern==0)Box(f.p.x-180,Ground-5,360,5,new Color(1,.25f,.2f,.65f));if(f.boss)Label(f.p.x-80,f.p.y-h-43,180,28,new[]{"내려치기","투사체","돌진"}[f.pattern],small,new Color(1,.65f,.45f));}
                if(!f.boss){Box(f.p.x-26,f.p.y-h-5,52,4,new Color(.12f,.13f,.11f));Box(f.p.x-26,f.p.y-h-5,52*Mathf.Clamp01(f.hp/f.max),4,new Color(.75f,.48f,.3f));}}
            foreach(var s in shots){Disc(s.p.x,s.p.y,s.enemy?6:5,s.enemy?new Color(1,.4f,.25f):ElementColor(s.element));Line(s.p-s.v.normalized*15,s.p,2,s.enemy?accent:pale);}
            Disc(px,Ground+4,28,new Color(0,0,0,.25f));bool visible=invul<=0||(int)(timeAlive*18)%2==0;if(visible){string key=poseTimer>0&&art.ContainsKey(pose)?pose:py<Ground-10?"jump":guarding?"guard":moving?"run":"hero";int frame=poseTimer>0?(int)((1-poseTimer/Mathf.Max(.01f,poseDuration))*art[key].Length):(int)(timeAlive*12);float h=key=="spin"?115:key=="upper"?120:100;Sprite(key,frame,px,py,h,facing<0);if(key=="hero"){Matrix4x4 m=GUI.matrix;Vector2 pivot=new Vector2(px+facing*16,py-42);GUIUtility.RotateAroundPivot(facing>0?-28:28,pivot);WeaponIcon(Weapon.icon,pivot.x-12,pivot.y-30,58);GUI.matrix=m;}}
            if(guarding){Line(new Vector2(px+facing*30,py-75),new Vector2(px+facing*30,py-20),5,new Color(.5f,.8f,1));}
            if(poseTimer>0&&pose!="hero"){float progress=1-poseTimer/Mathf.Max(.01f,poseDuration);Vector2 center=new Vector2(px,py-45);float r=pose=="thrust"?Weapon.reach*1.3f:Weapon.reach*.8f;for(int i=0;i<9;i++){float a=(-1.25f+progress*2.4f+i*.06f)*facing;Vector2 start=center+new Vector2(Mathf.Cos(a)*r*facing,Mathf.Sin(a)*r);Vector2 end=center+new Vector2(Mathf.Cos(a+.10f)*r*facing,Mathf.Sin(a+.10f)*r);Line(start,end,3,new Color(ElementColor().r,ElementColor().g,ElementColor().b,.6f-i*.05f));}}
            foreach(var e in effects){float a=e.life/e.max;Disc(e.p.x,e.p.y,e.radius*(1-a*.65f),new Color(e.color.r,e.color.g,e.color.b,a*.28f));}
            foreach(var p in pops)Label(p.p.x-20,p.p.y,150,30,p.text,bold,new Color(p.color.r,p.color.g,p.color.b,p.life));
            if(phase==Phase.Camp){Sprite("hero",0,540,Ground,95,false,new Color(.85f,.74f,.5f));Box(505,Ground-32,72,30,new Color(.34f,.26f,.15f));Box(497,Ground-36,88,8,accent);Label(480,Ground-125,160,30,"보급 상인",small,accent);Label(750,500,430,30,"음식은 바닥에 드롭됩니다 · 방향키로 이동",small);}}
        void HUD(){Box(0,0,1280,112,new Color(.035f,.055f,.06f,.97f));Box(28,25,4,60,accent);Label(45,16,380,35,"곡괭이 : 연전",bold);Label(45,53,360,27,phase==Phase.Title?"UNITY PLAYABLE PROTOTYPE":"STAGE "+(stage+1)+"  /  "+RushData.StageNames[Mathf.Min(stage,1)],small,accent);
            Label(430,14,220,26,"HP  "+Mathf.CeilToInt(hp)+" / "+Mathf.CeilToInt(MaxHP),small);Box(430,44,250,9,new Color(.2f,.15f,.15f));Box(430,44,250*hp/MaxHP,9,new Color(.75f,.32f,.27f));Label(430,60,220,22,"기력  "+Mathf.CeilToInt(sp)+" / "+MaxSP,small);Box(430,88,250,5,new Color(.15f,.2f,.21f));Box(430,88,250*sp/MaxSP,5,new Color(.35f,.7f,.73f));
            Label(725,16,240,32,Weapon.name+" +"+upgrade,text,accent);Label(725,53,250,28,Weapon.rarity+"  ·  "+RushData.Elements[element]+"  ·  방어 "+Defense,small);
            Label(1010,17,260,30,gold+" G     재료 "+materials,bold);Label(1010,57,260,26,"라운드 "+(Mathf.Min(round,3)+1)+" / 4"+(round==3?"  BOSS":""),small);
            if(phase==Phase.Battle){Label(30,123,400,28,RushData.RoundNames[round]+"  ·  남은 적 "+(foes.Count(f=>f.hp>0)+spawnGoal-spawnIndex),text);var boss=foes.FirstOrDefault(f=>f.boss);if(boss!=null){Label(410,122,510,26,stage==0?"꽃드라 · 시연 패턴":"채석장 수문장 · 시연 보스",small,accent);Box(410,154,460,10,new Color(.2f,.12f,.1f));Box(410,154,460*Mathf.Max(0,boss.hp)/boss.max,10,new Color(.8f,.4f,.22f));}}
            Box(0,650,1280,70,new Color(.035f,.055f,.06f,.98f));Label(28,662,1230,25,"← → 이동   Space 점프   A 공격   S 찌르기 / 공중 내려찍기   W 올려치기   Q 회전베기",small);Label(28,690,1230,22,"↑ 가드   Shift 회피   F 활   E 마법   Esc 일시정지   F1 도움말   M 소리   |   시연 수치·패턴은 원작과 다릅니다",small,new Color(.55f,.64f,.61f));
            if(noticeTime>0&&phase!=Phase.Title){Box(230,607,820,32,new Color(.045f,.075f,.075f,.95f));Label(246,610,800,26,notice,small,accent);}}
        void OnGUI(){Styles();GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));Background();World();HUD();
            if(phase==Phase.Title)TitleUI();else if(phase==Phase.Camp)CampUI();else if(phase==Phase.Reward)RewardUI();else if(phase==Phase.Dead||phase==Phase.Victory)EndUI();
            if(help||paused){Box(220,170,840,400,new Color(.025f,.04f,.05f,.99f));Label(255,193,760,55,help?"시연 안내":"일시정지",title);Label(260,270,760,175,"두 스테이지, 각 4라운드로 구성된 전투·정비 시연입니다.\n음식은 상인 아래 바닥에 떨어지며 가까이 가면 먹습니다.\n무기 제련은 +강화를 유지하고 분기를 선택합니다.\n장신구는 2개 장착, 패시브는 이번 도전 동안 누적됩니다.\n공중 S는 내려찍기입니다. 보스 공격 예고를 관찰하세요.",text);if(Btn(260,480,220,45,"돌아가기")){paused=help=false;}if(Btn(510,480,240,45,confirmedRestart?"도전 종료 확인":"처음 화면으로")){if(confirmedRestart){phase=Phase.Title;paused=help=false;ClearWorld();}else confirmedRestart=true;}}}
        void TitleUI(){Box(110,145,1060,445,new Color(.035f,.065f,.07f,.97f));Label(150,170,930,66,"연전의 시작",title);Label(153,242,950,36,"무기를 고르고, 전투와 정비를 거치며 이번 도전의 조합을 만드세요.",text);string[] ids={"rong1","pow1","mace1"};for(int i=0;i<3;i++){float x=150+i*330;Box(x,300,310,235,new Color(.10f,.15f,.15f));WeaponIcon(RushData.Weapons[ids[i]].icon,x+22,323,80);Label(x+115,324,180,36,RushData.Weapons[ids[i]].name,bold);Label(x+22,410,270,54,new[]{"긴 리치 · 검의 분기 제련","강한 타격 · 연계 또는 속성","강한 넉백 · 충격파로 성장"}[i],small);if(Btn(x+20,475,270,42,"이 무기로 시작"))NewRun(ids[i]);}Label(155,555,930,25,"원작 그래픽 일부 활용 · 별도 Unity 시연 프로젝트 · 본편 세이브와 연결되지 않습니다",small,new Color(.6f,.7f,.66f));}
        void CampUI(){Box(25,124,1230,332,new Color(.035f,.06f,.065f,.98f));Label(45,137,280,38,"정비 구간",bold,accent);string[] tabs={"상점","무기 공방","장비","음식"};for(int i=0;i<4;i++)if(Btn(340+i*140,135,128,35,tabs[i]))tab=tabs[i];if(tab=="商店")tab="상점";if(Btn(1000,135,230,38,"다음 라운드 시작  ↵"))StartRound();
            if(tab=="상점")ShopUI();if(tab=="무기 공방")ForgeUI();if(tab=="장비")EquipmentUI();if(tab=="음식")FoodUI();}
        void ShopUI(){for(int i=0;i<offers.Count;i++){var o=offers[i];float x=45+(i%3)*395,y=187+(i/3)*81;Box(x,y,377,73,new Color(.095f,.14f,.14f));string name=o.category==0?RushData.AccessoryNames[o.id]:o.category==1?RushData.PassiveNames[o.id]:RushData.ArmorNames[o.id];string detail=o.category==0?RushData.AccessoryEffects[o.id]:o.category==1?RushData.PassiveEffects[o.id]:(o.id<3?"군장 세트":"광전사 세트")+" · 방어 +4, 체력 +8";Label(x+10,y+3,255,26,name,small,o.category==1?new Color(.7f,.68f,.96f):pale);Label(x+10,y+29,260,40,detail,small,new Color(.58f,.7f,.65f));if(Btn(x+278,y+12,90,45,o.sold?"구매 완료":o.price+" G",!o.sold))Buy(o);}}
        void ForgeUI(){WeaponIcon(Weapon.icon,50,195,90);Label(155,190,350,35,Weapon.name+" +"+upgrade,bold,accent);Label(155,232,390,50,Weapon.effect,small);if(Btn(50,300,240,43,"강화 +"+(upgrade+1)+"  /  "+(30+upgrade*20)+" G",upgrade<5))UpgradeWeapon();Label(50,359,480,28,"제련 비용: "+(60+evoCount*35)+" G + 재료 "+(3+evoCount)+" · +강화 유지",small);
            for(int i=0;i<Weapon.next.Length;i++){var w=RushData.Weapons[Weapon.next[i]];float x=560+i*335;Box(x,190,315,135,new Color(.10f,.15f,.15f));Label(x+14,203,285,32,w.name+" · "+w.rarity,text,accent);Label(x+14,240,285,48,w.effect,small);if(Btn(x+12,335,290,40,"이 분기로 제련"))Evolve(w.id);}
            if(Weapon.next.Length==0)Label(570,230,560,70,"최종 제련 단계입니다.\n+강화와 속성·장비 조합으로 성장하세요.",text);
            Label(50,410,210,25,"속성 인챈트 · 25 G",small);for(int e=0;e<5;e++){int choice=e;if(Btn(260+e*145,400,135,35,RushData.Elements[e]+(element==e?" ✓":""),element!=e)){if(Spend(25))element=choice;}}}
        void EquipmentUI(){for(int i=0;i<3;i++){float x=45+i*275;Box(x,190,260,115,new Color(.095f,.14f,.14f));Label(x+10,198,240,28,armor[i]>=0?RushData.ArmorNames[armor[i]]+" +"+armorPlus[i]:new[]{"머리","몸통","신발"}[i]+" · 미장착",small);Label(x+10,232,240,25,"부위 강화 비용 "+(20+armorPlus[i]*15)+" G",small);if(Btn(x+10,263,230,32,"방어구 강화",armor[i]>=0&&armorPlus[i]<5)){if(Spend(20+armorPlus[i]*15))armorPlus[i]++;}}
            Label(900,190,320,75,FullSet(0)?"군장 3세트\n최대 체력 +30 · 방어 +8":FullSet(1)?"광전사 3세트\n공격력 +18% · 공격속도 +10%":"3부위의 세트를 맞추면\n추가 효과가 적용됩니다.",small,accent);
            int n=0;foreach(var a in accessoryOwned.ToArray()){int id=a.Key;float x=45+(n%3)*395,y=319+(n/3)*58;bool on=HasAcc(id);Label(x,y,250,26,(on?"● ":"○ ")+RushData.AccessoryNames[id]+" +"+a.Value,small);if(Btn(x+245,y,65,29,on?"해제":"장착")){if(on)equipped[Array.IndexOf(equipped,id)]=-1;else{int slot=Array.IndexOf(equipped,-1);if(slot<0)Toast("장신구는 2개까지 장착합니다. 하나를 먼저 해제하세요.");else equipped[slot]=id;}}if(Btn(x+315,y,60,29,"+ "+(25+a.Value*15),a.Value<3&&id!=3)){if(Spend(25+a.Value*15))accessoryOwned[id]++;}n++;}
            if(n==0)Label(45,330,800,35,"장신구를 구매하면 이곳에서 장착·강화할 수 있습니다. 장착 한도 2개.",small);
            Label(45,421,1140,27,"패시브: "+(passives.Count==0?"없음":string.Join(" · ",passives.Select(p=>RushData.PassiveNames[p.Key]+" ×"+p.Value))),small,new Color(.75f,.7f,.96f));}
        void FoodUI(){string[] names={"사과","포도","고기"};for(int i=0;i<3;i++){float x=60+i*390;Box(x,205,350,160,new Color(.10f,.15f,.15f));Label(x+20,220,300,35,names[i],bold);Label(x+20,263,300,35,"체력 "+new[]{18,30,48}[i]+" 회복 · 바닥 드롭",text);if(Btn(x+20,310,310,38,new[]{12,20,32}[i]+" G · 구매해서 던지기"))BuyFood(i);}Label(60,398,1130,35,"구매 후 상인 근처(화면 아래 중앙)로 이동해 주워 먹으세요. 출발하면 남은 음식은 사라집니다.",small,accent);}
        void RewardUI(){Box(310,230,660,315,new Color(.035f,.06f,.065f,.98f));Label(350,253,580,60,round==3?"스테이지 돌파":"라운드 클리어",title,accent);Label(350,325,580,90,"체력은 다음 라운드로 이어집니다.\n보상을 받아 정비하고, 준비가 되면 직접 출발하세요.",text);if(Btn(350,445,580,50,round==3&&stage==1?"시연 결과 보기":"정비 구간으로 이동"))ToCamp();}
        void EndUI(){Box(285,195,710,385,new Color(.035f,.06f,.065f,.98f));Label(330,220,620,65,phase==Phase.Victory?"연전 완주":"도전 종료",title,accent);Label(335,310,620,130,Weapon.name+" +"+upgrade+" / "+RushData.Elements[element]+"\n처치 "+totalKills+" · 제련 "+evoCount+"회 · 패시브 "+passives.Values.Sum()+"개\n다음 도전에서는 다른 분기와 장비 조합을 시험해보세요.",text);if(Btn(335,485,610,48,"시작 무기 다시 선택")){phase=Phase.Title;ClearWorld();}}
        [Serializable] class SmokeResult {public bool passed;public string detail;public int stages,clears,kills;}
        void SmokeTick(float dt){smokeWait+=dt;if(smokeWait<.15f)return;smokeWait=0;try{if(smokeStep==0){NewRun("pow1",12345);gold=2000;materials=50;if(!UpgradeWeapon()||!Evolve("pow2")||upgrade!=1)throw new Exception("forge");if(!BuyFood(0))throw new Exception("food purchase");hp=50;px=560;for(int i=0;i<30;i++)Tick(.04f,false);if(hp<=50)throw new Exception("food pickup");smokeStep++;}
                else if(smokeStep==1){StartRound();var f=foes[0];px=f.p.x-45;Attack("attack");if(f.hp>=f.max)throw new Exception("attack collision");hp=MaxHP;invul=0;guarding=true;sp=MaxSP;facing=1;HurtPlayer(10,px+20);if(hp!=MaxHP||sp>=MaxSP)throw new Exception("guard");smokeStep++;}
                else if(smokeStep==2){gold=2000;var a=new Offer{category=0,id=0,price=1};if(!Buy(a)||!HasAcc(0))throw new Exception("accessory");var p=new Offer{category=1,id=1,price=1};if(!Buy(p)||Passive(1)!=1)throw new Exception("passive");smokeStep++;}
                else if(smokeStep<11){if(phase!=Phase.Battle)StartRound();foreach(var f in foes.ToArray())HurtFoe(f,99999,0);spawnIndex=spawnGoal;foes.Clear();Tick(1,false);if(phase!=Phase.Reward)throw new Exception("clear");ToCamp();smokeStep++;}
                else {if(phase!=Phase.Victory)throw new Exception("victory");File.WriteAllText(smokePath,JsonUtility.ToJson(new SmokeResult{passed=true,detail="weapon upgrade and evolution; food purchase and pickup; attack collision; guard; accessory; passive; 8 rounds; 2 stages; victory",stages=stage,clears=8,kills=totalKills},true));Application.Quit(0);}}
            catch(Exception ex){File.WriteAllText(smokePath,JsonUtility.ToJson(new SmokeResult{passed=false,detail=ex.ToString()},true));Application.Quit(1);}}
    }
}
