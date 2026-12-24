using Starfall.Mobile.Core;
using Starfall.Mobile.Input;
using UnityEngine;
using UnityEngine.UI;
using static Starfall.Mobile.UI.HudKit;

namespace Starfall.Mobile.UI
{
    public sealed partial class MobileHud : MonoBehaviour
    {
        public Font Typeface;
        public Texture2D Atlas;
        public static readonly string[] Abilities = { "星星弹", "星光护盾", "星辰冲击", "星河爆发" };
        public VirtualJoystick Stick { get; private set; }
        public AttackButton Attack { get; private set; }
        public float Scale => canvas.scaleFactor;
        internal RectTransform Map, World;
        internal HudKit Kit;
        MatchDriver driver;
        MatchSimulation match;
        Canvas canvas;
        RectTransform safe, toast, cancel, aimStick, thumb;
        Rect lastSafe;
        Vector2 lastSize;
        Image health, mana, xp, cancelTint;
        readonly Image[] stars = new Image[3], items = new Image[6];
        readonly Text[] kills = new Text[2], baseText = new Text[2];
        readonly Image[] baseHp = new Image[2];
        readonly Unit[] crystals = new Unit[2];
        Text hpText, mpText, level, clock, gold, message, soundLabel;
        float toastTime, nextRefresh;
        bool wasAiming;
        readonly Image[] shade = new Image[4];
        readonly Text[] seconds = new Text[4];
        readonly Image[,] ranks = new Image[4,4];
        readonly GameObject[] plus = new GameObject[4];
        readonly int[] tenths = { -1,-1,-1,-1 };

        public void Initialize(MatchDriver game)
        {
            driver = game;
            match = game.Simulation;
            canvas = GetComponent<Canvas>();
            Kit = new HudKit(Typeface, Atlas);
            var floor = Full(transform,"Tap to select");
            Skin(floor,Color.clear,Icon.Plain,true);
            floor.gameObject.AddComponent<BattleTap>().Driver = driver;
            World = Full(transform,"World labels");
            safe = Full(transform,"Safe area");
            Fit();
            Score();
            MiniMap();
            Stats();
            Controls();
            toast = Plate(safe,"Battle message",Top,0,-99,376,43,Hex(0x739bb6),Navy);
            message = Kit.Label(toast,"",19,0,1,White);
            aimStick = Disk(transform,0,0,192,Hex(0xbaffff,.38f)).rectTransform;
            aimStick.name = "Aim stick";
            Disk(aimStick,0,0,184,Hex(0x123157,.51f));
            thumb=Disk(aimStick,0,0,48,Ice).rectTransform;
            Disk(thumb,0,0,39,Aqua);
            aimStick.gameObject.SetActive(false);
            cancel = Plate(safe,"Cancel aim",BottomRight,-137,505,218,64,Coral,Navy);
            cancelTint = cancel.GetChild(1).GetComponent<Image>();
            Kit.Label(cancel,"×  拖远或滑到此处取消",18,0,1,White);
            cancel.gameObject.SetActive(false);
            Menus();
            SoundState();
        }

        void Fit()
        {
            var bounds = Screen.safeArea;
            var size = new Vector2(Screen.width,Screen.height);
            if (lastSafe == bounds && lastSize == size || size.x <= 0 || size.y <= 0) return;
            lastSafe = bounds;
            lastSize = size;
            safe.anchorMin = bounds.size.sqrMagnitude == 0 ? Vector2.zero : bounds.min / size;
            safe.anchorMax = bounds.size.sqrMagnitude == 0 ? Vector2.one : bounds.max / size;
        }
        void OnRectTransformDimensionsChange() { if (safe) Fit(); }

        void Score()
        {
            var strip = Plate(safe,"Scoreboard",Top,0,-23,478,84,Gold,Navy);
            for (int i=0;i<2;i++)
            {
                int side = i*2-1;
                Color tint = i==0 ? Aqua : Coral;
                foreach (var unit in match.Units)
                    if (unit.Kind == UnitKind.Base && (int)unit.Team == i) crystals[i] = unit;
                var gem = ImageAt(strip,"Crystal",tint,side*207,-7,19,19);
                gem.rectTransform.localRotation = Quaternion.Euler(0,0,45);
                ImageAt(gem.transform,"Shine",White,-3,3,6,6);
                baseText[i] = Kit.Label(strip,"100%",16,side*154,0,Ice);
                baseHp[i] = Bar(strip,"Crystal health",side*154,-18,72,11,tint);
                kills[i] = Kit.Label(strip,"0",34,side*88,-7,tint);
            }
            var timer = Plate(strip,"Clock",Center,0,-12,119,73,Gold,Ink);
            clock = Kit.Label(timer,"00:00",25,0,-2,White);
            Disk(timer,0,-34,20,Gold,Icon.Star);
            var pause = Plate(safe,"Pause",TopRight,-50,-48,66,61,Gold,Navy);
            for (int s=-1;s<=1;s+=2) ImageAt(pause,"Pause bar",White,s*6,1,6,23);
            Bind(pause,()=>driver.Pause());
            var sound = Plate(safe,"Audio",TopRight,-127,-48,74,60,Ice,Navy);
            soundLabel = Kit.Label(sound,"音效",18,0,1,White);
            Bind(sound,driver.ToggleSound);
        }
        public void SoundState() => soundLabel.text = driver.Audio.mute ? "静音" : "音效";

        internal static Vector2 MapPoint(Vec2 p) => new Vector2(p.X*3.27f,p.Y*3.27f);
        void MiniMap()
        {
            Map = Plate(safe,"Minimap",TopLeft,118,-95,204,158,Gold,Hex(0x154151));
            ImageAt(Map,"Stream",Hex(0x2186a0),0,0,13,143);
            for (int i=-1;i<=1;i++)
            {
                Vector2 left= MapPoint(new Vec2(-16,14*i)), right = MapPoint(new Vec2(16,14*i));
                Lane(MapPoint(new Vec2(-25,0)),left);
                Lane(left,right);
                Lane(right,MapPoint(new Vec2(25,0)));
            }
            var shop = Plate(safe,"Shop",TopLeft,110,-211,188,60,Gold,Hex(0x332537));
            Disk(shop,-63,1,45,White,Icon.Shop);
            Kit.Label(shop,"商店",19,-16,1,White);
            gold = Kit.Label(shop,"500",21,46,2,Gold);
            Bind(shop,()=>driver.Pause(true));
            for (int i=0;i<items.Length;i++)
            {
                items[i] = Skin(Rect(safe,"Slot",TopLeft,38+i*31,-262,30,30),Ink,Icon.Disc);
                items[i].enabled = false;
            }
        }
        void Lane(Vector2 a, Vector2 b)
        {
            var lane = ImageAt(Map,"Lane",Hex(0x91ae93), (a.x+b.x)/2, (a.y+b.y)/2, Vector2.Distance(a,b)+3,5);
            lane.rectTransform.localRotation = Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,b-a));
        }

        void Stats()
        {
            var stats = Plate(safe,"Starbud",Bottom,-99,65,328,106,Gold,Navy);
            var face = Medallion(stats,"Portrait",Center,-110,0,91,Gold,Icon.Portrait);
            face.raycastTarget = false;
            Disk(face.transform,31,-28,36,Gold);
            Disk(face.transform,31,-28,31,Ink);
            level = Kit.Label(face.transform,"1",18,31,-27,White);
            Kit.Label(stats,"星宝",19,-34,32,White);
            for (int i=0;i<3;i++) stars[i] = Disk(stats,72+i*28,32,23,Ice,Icon.Star);
            health = Bar(stats,"HP",45,6,203,23,Hex(0x17bd85));
            mana = Bar(stats,"MP",45,-17,203,20,Hex(0x1a8cea));
            xp = Bar(stats,"XP",45,-34,203,9,Gold);
            hpText = Kit.Label(stats,"",15,45,7,White);
            mpText = Kit.Label(stats,"",14,45,-16,White);
        }

        void Controls()
        {
            var area = Rect(safe,"Move",BottomLeft,210,165,420,330);
            Skin(area,Color.clear,Icon.Plain,true);
            var joy = Rect(area,"Move base",Center,-62,-17,216,216);
            Skin(joy,Hex(0xe0feff,.52f),Icon.Disc);
            Disk(joy,0,0,209,Hex(0x102948,.76f));
            Disk(joy,0,0,164,Hex(0x61d8ff,.23f));
            Disk(joy,0,0,157,Hex(0x122d53,.4f));
            for(int i=0;i<4;i++)
            {
                var arrow = Kit.Label(joy,"›",35,0,0,Hex(0xffffff,.76f)).rectTransform;
                arrow.localRotation = Quaternion.Euler(0,0,90*i);
                arrow.anchoredPosition = arrow.localRotation * new Vector3(91,3,0);
            }
            Stick = area.gameObject.AddComponent<VirtualJoystick>();
            Stick.Base = joy;
            Stick.Driver = driver;
            Stick.Handle = Disk(joy,0,0,89,Ink).rectTransform;
            Disk(Stick.Handle,0,1,84,Ice);
            Disk(Stick.Handle,0,1,76,Hex(0x1687c5));
            Disk(Stick.Handle,0,5,66,Hex(0x57c5fb));
            Disk(Stick.Handle,0,5,48,White,Icon.Star);
            var recall = Medallion(safe,"Recall",Bottom,120,69,86,Ice,Icon.Recall);
            Bind(recall.rectTransform,driver.Recall);
            var attack = Medallion(safe,"Attack",BottomRight,-110,105,153,Gold,Icon.Attack);
            Attack = attack.gameObject.AddComponent<AttackButton>();
            Attack.Driver = driver;
            AbilityControl(Ability.Q,-350,96,118);
            AbilityControl(Ability.W,-315,223,118);
            AbilityControl(Ability.E,-213,319,118);
            AbilityControl(Ability.R,-85,268,120);
        }

        void AbilityControl(Ability a, int x, int y, int d)
        {
            int i = (int)a;
            var face = Medallion(safe,"Ability " + a,BottomRight,x,y,d,a == Ability.R ? Gold : Ice,(Icon)((int)Icon.Q+i));
            var r = face.rectTransform;
            var skill = r.gameObject.AddComponent<AbilityButton>();
            skill.Slot = a;
            skill.Router = driver.Router;
            shade[i] = Disk(r,0,1,d-12,Hex(0x031328,.83f));
            shade[i].type = Image.Type.Filled;
            shade[i].fillMethod = Image.FillMethod.Radial360;
            shade[i].fillOrigin = (int)Image.Origin360.Top;
            shade[i].fillAmount = 0;
            seconds[i] = Kit.Label(r,"",31,0,2,White);
            var shadow = seconds[i].gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(1,-2);
            Disk(r,-36,-32,33,Ice);
            Disk(r,-36,-32,29,Ink);
            Kit.Label(r,a.ToString(),18,-36,-31,White);
            ImageAt(r,"Ranks",Ink,5,-d*.43f,50,12,Icon.Plate);
            for (int rank=0;rank<4;rank++) ranks[i,rank]=Disk(r,-12+rank*11,-d*.43f,7,Gold);
            var add = Rect(r,"Upgrade " + a,Center,-37,40,52,52);
            Skin(add,Ink,Icon.Disc);
            Disk(add,0,0,47,Gold);
            ImageAt(add,"Plus",Ink,0,0,21,5);
            ImageAt(add,"Plus",Ink,0,0,5,21);
            Bind(add,()=>match.Upgrade(a));
            plus[i] = add.gameObject;
        }

        public bool OverCancel(Vector2 point) => RectTransformUtility.RectangleContainsScreenPoint(cancel,point,canvas.worldCamera);
        public void AimStick(Vector2 origin, Vector2 delta)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, origin, canvas.worldCamera, out var start)) return;
            aimStick.anchoredPosition = start;
            thumb.anchoredPosition = Vector2.ClampMagnitude(delta/Scale,MobileInputRouter.AimRadius);
            aimStick.gameObject.SetActive(true);
        }
        public void SetAim(bool active, bool cancelling)
        {
            cancel.gameObject.SetActive(active);
            if (!active) aimStick.gameObject.SetActive(false);
            cancelTint.color = cancelling ? Hex(0xcd3752) : Navy;
            wasAiming = active;
        }
        public void Toast(string text, float duration=1.25f)
        {
            message.text = text;
            toastTime = duration;
        }
        static string Timer(float t) => $"{(int)t/60:00}:{(int)t%60:00}";
        public void Refresh(float dt)
        {
            Fit();
            var p = match.Player;
            toastTime -= dt;
            if (toastTime <= 0 && !match.Started) message.text = "移动或攻击开始  ·  先推塔，再拆水晶";
            bool persistent = !p.IsAlive || p.RecallTime > 0;
            if (persistent) toastTime = 0;
            bool visible = !wasAiming && (persistent || !match.Started || toastTime > 0);
            if (visible != toast.gameObject.activeSelf) toast.gameObject.SetActive(visible);
            float smooth = dt <= 0 ? 1 : 1-Mathf.Exp(-16*dt);
            SetBar(health,Mathf.Lerp(health.transform.localScale.x,p.Hp/p.MaxHp,smooth));
            SetBar(mana,Mathf.Lerp(mana.transform.localScale.x,p.Mp/p.MaxMp,smooth));
            SetBar(xp,p.Level>=12?1:(float)p.Xp/p.XpToLevel);
            for(int i=0;i<4;i++)
            {
                var a = (Ability)i;
                float time = p.Cooldowns[a];
                shade[i].fillAmount = time > 0 ? time/MobileHero.CooldownFor(a) : p.Mp < MobileHero.CostFor(a) ? 1 : 0;
                int value = Mathf.CeilToInt(time*10);
                if (tenths[i] != value)
                {
                    seconds[i].text = value == 0 ? "" : value >= 30 ? Mathf.CeilToInt(time).ToString() : (value*.1f).ToString("0.0");
                    tenths[i] = value;
                }
            }
            nextRefresh -= dt;
            if (dt > 0 && nextRefresh > 0) return;
            nextRefresh = .12f;
            if (!p.IsAlive) message.text = $"星宝将在 {Mathf.CeilToInt(p.Respawn)} 秒后复活";
            else if (p.RecallTime > 0) message.text = $"回城中  {p.RecallTime:0.0} 秒";
            for (int i=0;i<2;i++)
            {
                float portion = crystals[i].Hp/crystals[i].MaxHp;
                SetBar(baseHp[i],portion);
                baseText[i].text = Mathf.CeilToInt(portion*100)+"%";
                kills[i].text = (i==0? match.PlayerKills : match.BotKills).ToString();
            }
            level.text = p.Level.ToString();
            hpText.text = $"{p.Hp:0} / {p.MaxHp:0}";
            mpText.text = $"{p.Mp:0} / {p.MaxMp:0}";
            clock.text = Timer(match.Time);
            gold.text = p.Gold.ToString();
            for(int i=0;i<3;i++) stars[i].color = i < p.Energy ? Gold : Hex(0x466487);
            for(int i=0;i<4;i++)
            {
                int rank = p.Rank((Ability)i);
                for(int k=0;k<4;k++) ranks[i,k].color = k < rank ? Gold : Hex(0x58688a);
                bool show = p.SkillPoints > 0 && rank < 4 && !wasAiming && !match.Winner.HasValue;
                if (plus[i].activeSelf != show) plus[i].SetActive(show);
            }
            for(int i=0;i<p.Items.Count;i++)
            {
                items[i].enabled = true;
                items[i].sprite = SpriteFor((Icon)((int)Icon.Sword+(int)p.Items[i]));
                items[i].color = White;
            }
        }
    }
}
