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
        public VirtualJoystick Stick { get; private set; }
        public AttackButton Attack { get; private set; }
        public float Scale => canvas.scaleFactor;
        internal RectTransform Map, World;
        internal HudKit Kit;
        MatchDriver driver;
        MatchSimulation match;
        Canvas canvas;
        RectTransform safe, scoreboard, toast, cancel, aimStick, thumb, aimInfo, recast;
        Rect lastSafe;
        Vector2 lastSize;
        Image health, mana, xp, cancelTint, energy, charge;
        readonly Image[] items = new Image[6];
        readonly Text[] kills = new Text[2], baseText = new Text[2];
        readonly Image[] baseHp = new Image[2];
        readonly Unit[] crystals = new Unit[2];
        Text hpText, mpText, level, clock, gold, message, soundLabel, cancelLabel;
        Text resource, instruction, recastLabel;
        RectTransform mark, nextArrow;
        Text markLabel, arrowLabel;
        int markSeconds, arrowState;
        Color heroColor;
        int previousEnergy = -1, recastTenths = -1;
        string activeInstruction, previousHint;
        Ability previousSlot;
        float toastTime, nextRefresh;
        bool wasAiming;
        readonly Image[] shade = new Image[4];
        readonly Text[] seconds = new Text[4];
        readonly Image[,] ranks = new Image[4,4];
        readonly GameObject[] plus = new GameObject[4];
        readonly int[] tenths = { -1,-1,-1,-1 };

        public RawImage ShowCover()
        {
            var art = Resources.Load<Texture2D>("Loading/StarlitValley");
            if (!art) throw new System.InvalidOperationException("Missing Starlit Valley cover");
            var cover = Full(transform,"Loading cover").gameObject.AddComponent<RawImage>();
            cover.texture = art;
            var fit = cover.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)art.width/art.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            return cover;
        }

        public void Initialize(MatchDriver game)
        {
            driver = game;
            match = game.Simulation;
            canvas = GetComponent<Canvas>();
            Kit = new HudKit(Typeface, Atlas);
            LoadHeroArt();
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
            // Share the scoreboard row so an upward flick always leaves the landing marker visible.
            aimInfo = Plate(safe,"Skill guide",Top,0,-30,400,48,heroColor,Ink);
            instruction = Kit.Label(aimInfo,"",19,0,1,White,380);
            charge = Bar(aimInfo,"Charge",0,-23,350,11,Gold);
            aimInfo.gameObject.SetActive(false);
            aimStick = Disk(transform,0,0,192,Hex(0xbaffff,.38f)).rectTransform;
            aimStick.name = "Aim stick";
            Disk(aimStick,0,0,184,Hex(0x123157,.51f));
            thumb=Disk(aimStick,0,0,48,Ice).rectTransform;
            Disk(thumb,0,0,39,Aqua);
            aimStick.gameObject.SetActive(false);
            // Leave the vertical flick paths from both E and R clear.
            cancel = Plate(safe,"Cancel aim",TopRight,-149,-155,102,88,Coral,Navy);
            cancelTint = cancel.GetChild(1).GetComponent<Image>();
            Kit.Label(cancel,"×",35,0,17,White);
            cancelLabel = Kit.Label(cancel,"移入取消",18,0,-18,White);
            if (match.Player.Id == HeroId.Gale)
                Bind(cancel,()=>driver.Router.Cancel());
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
            scoreboard = Plate(safe,"Scoreboard",Top,0,-23,478,84,Gold,Navy);
            for (int i=0;i<2;i++)
            {
                int side = i*2-1;
                Color tint = i==0 ? Aqua : Coral;
                foreach (var unit in match.Units)
                    if (unit.Kind == UnitKind.Base && (int)unit.Team == i) crystals[i] = unit;
                var gem = ImageAt(scoreboard,"Crystal",tint,side*207,-7,19,19);
                gem.rectTransform.localRotation = Quaternion.Euler(0,0,45);
                ImageAt(gem.transform,"Shine",White,-3,3,6,6);
                baseText[i] = Kit.Label(scoreboard,"100%",16,side*154,0,Ice);
                baseHp[i] = Bar(scoreboard,"Crystal health",side*154,-18,72,11,tint);
                kills[i] = Kit.Label(scoreboard,"0",34,side*88,-7,tint);
            }
            var timer = Plate(scoreboard,"Clock",Center,0,-12,119,73,Gold,Ink);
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
            var stats = Plate(safe,"Hero stats",Bottom,-99,65,328,106,Gold,Navy);
            var face = Medallion(stats,"Portrait",Center,-110,0,91,Gold,Portrait(match.Player.Id),portrait:true);
            face.raycastTarget = false;
            Disk(face.transform,31,-28,36,Gold);
            Disk(face.transform,31,-28,31,Ink);
            level = Kit.Label(face.transform,"1",18,31,-27,White);
            Kit.Label(stats,HeroName,19,-34,32,White);
            heroColor = Hex(Heroes[(int)match.Player.Id].color);
            Disk(stats,12,32,27,White).sprite = skills[(int)match.Player.Id,0];
            energy = Bar(stats,"Passive energy",88,26,111,10,heroColor);
            resource = Kit.Label(stats,"",15,88,39,Ice,114);
            if (match.Player.Id == HeroId.Gale)
            {
                mark = Plate(stats,"Wind mark",Center,80,72,160,38,heroColor,Ink);
                Disk(mark,-58,1,28,White).sprite = SkillIcon(HeroId.Gale,(int)Ability.W);
                markLabel = Kit.Label(mark,"",17,17,1,heroColor);
                mark.gameObject.SetActive(false);
            }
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
            var recall = Medallion(safe,"Recall",Bottom,120,69,86,Ice,SpriteFor(Icon.Recall));
            Bind(recall.rectTransform,driver.Recall);
            var attack = Medallion(safe,"Attack",BottomRight,-110,105,153,Gold,SpriteFor(Icon.Attack));
            Attack = attack.gameObject.AddComponent<AttackButton>();
            Attack.Driver = driver;
            if (match.Player.Id == HeroId.Gale)
            {
                nextArrow = Plate(attack.transform,"Next arrow",Center,0,-43,126,37,Gold,Ink);
                arrowLabel = Kit.Label(nextArrow,"",19,0,1,Gold);
                nextArrow.gameObject.SetActive(false);
            }
            AbilityControl(Ability.Q,-350,96,118);
            AbilityControl(Ability.W,-315,223,118);
            AbilityControl(Ability.E,-213,319,118);
            AbilityControl(Ability.R,-85,268,120);
        }

        void AbilityControl(Ability a, int x, int y, int d)
        {
            int i = (int)a;
            var face = Medallion(safe,"Ability " + a,BottomRight,x,y,d,a == Ability.R ? Gold : Ice,SkillIcon(match.Player.Id,i));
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
            if (a == Ability.E)
            {
                recast = Plate(r,"Recast",Center,0,3,93,36,Gold,Ink);
                recastLabel = Kit.Label(recast,"",17,0,1,Gold,89);
                recast.gameObject.SetActive(false);
            }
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
            bool picking = driver.Router.WaitingForPick;
            if (!active || picking || driver.Router.AimingOnMap) aimStick.gameObject.SetActive(false);
            cancelTint.color = cancelling ? Hex(0xcd3752) : Navy;
            cancelLabel.text = cancelling ? "松手取消" : picking ? "点击取消" : "移入取消";
            wasAiming = active;
            scoreboard.gameObject.SetActive(!active);
            aimInfo.gameObject.SetActive(active);
            if (active)
            {
                toast.gameObject.SetActive(false);
                activeInstruction = AimHint(match.Player,driver.Router.Pending.Value);
                RefreshGuide(match.Player);
            }
            RefreshPickerButton();
        }
        string AimHint(MobileHero p, Ability slot)
        {
            if (slot == Ability.E && p.CanReturn) return "松手返回星门";
            if (slot == Ability.E && p.Clone?.IsAlive == true) return "松手与分身换位";
            if (p.Charging) return "按住蓄力，松手射击";
            if (p.Id == HeroId.Gale)
            {
                if (slot == Ability.W) return driver.Router.WaitingForPick ? "点选射程内的敌人" : "轻点选敌，拖动锁定";
                if (slot == Ability.R) return driver.Router.WaitingForPick ? "点选区域，拖动后松手" : "拖动调整落点，松手施放";
                if (slot == Ability.E) return "按移动方向翻滚，停下后向后翻滚";
            }
            var spec = p.Skill(slot);
            return spec.Aim switch
            {
                AimMode.Self => "松手对自身施放",
                AimMode.Wall => "拖动调整墙的位置和朝向",
                AimMode.Target => "点选或拖动锁定目标",
                AimMode.Homing => "自动追踪附近敌人",
                AimMode.Ground => "拖动选择落点",
                _ => spec.Mobility ? "拖动选择位移方向" : "拖动调整方向"
            };
        }

        void RefreshGuide(MobileHero p)
        {
            var slot = driver.Router.Pending.Value;
            var mode = p.Skill(slot).Aim;
            bool noTarget = (mode == AimMode.Target || mode == AimMode.Homing) && driver.Router.AimTarget == null;
            bool invalid = noTarget || p.Blocked(slot,p.CastLimit(slot,driver.Router.Destination()));
            string hint = driver.Router.Cancelling ? "移出取消区可恢复瞄准" : noTarget ? "射程内没有有效目标" :
                invalid ? "无法到达该位置" : p.Charging && p.Charge >= 1 ? "蓄力已满，松手射击" : activeInstruction;
            instruction.color = invalid || driver.Router.Cancelling ? Coral : p.Charge >= 1 ? Gold : White;
            if (previousHint != hint || previousSlot != slot)
            {
                previousHint = hint;
                previousSlot = slot;
                instruction.text = $"{SkillName(slot)}  ·  {hint}";
            }
            var bar = charge.transform.parent.gameObject;
            if (bar.activeSelf != p.Charging) bar.SetActive(p.Charging);
            if (p.Charging)
            {
                charge.color = p.Charge >= 1 ? Gold : heroColor;
                SetBar(charge,p.Charge);
            }
        }

        void RefreshTrait(MobileHero p)
        {
            if (previousEnergy != p.Energy)
            {
                previousEnergy = p.Energy;
                bool ready = p.Energy >= p.MaxEnergy;
                string name = Heroes[(int)p.Id].resource;
                resource.text = ready && p.Id != HeroId.Gale ? name+"已满" : $"{name}  {p.Energy}/{p.MaxEnergy}";
                resource.color = ready ? Gold : Ice;
                energy.color = ready ? Gold : heroColor;
                SetBar(energy,p.Energy/(float)p.MaxEnergy);
            }
            if (p.Id == HeroId.Gale)
            {
                int remaining = p.Marked == null ? 0 : Mathf.CeilToInt(p.MarkTime);
                if (markSeconds != remaining)
                {
                    markSeconds = remaining;
                    mark.gameObject.SetActive(remaining > 0);
                    if (remaining > 0) markLabel.text = $"标记中  {remaining} 秒";
                }
                int state = (p.Energy >= p.MaxEnergy ? 1 : 0) | (p.DoubleShotTime > 0 ? 2 : 0);
                if (arrowState != state)
                {
                    arrowState = state;
                    nextArrow.gameObject.SetActive(state != 0);
                    arrowLabel.color = state == 2 ? heroColor : Gold;
                    arrowLabel.text = state == 1 ? "强化射击" : state == 2 ? "双箭" : "强化双箭";
                }
                return;
            }
            bool gate = p.IsAlive && p.CanReturn;
            bool swap = p.IsAlive && p.Clone?.IsAlive == true && (p.IsRecast(Ability.E) || p.Cooldowns[Ability.E] == 0);
            if (recast.gameObject.activeSelf != (gate || swap)) recast.gameObject.SetActive(gate || swap);
            if (!gate && !swap) { recastTenths = -1; return; }
            int time = Mathf.CeilToInt((gate ? p.ReturnTime : p.Clone.Remaining)*10);
            if (time == recastTenths) return;
            recastTenths = time;
            recastLabel.text = (gate ? "回门 " : "换位 ") + (time*.1f).ToString("0.0");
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
            RefreshPickerButton();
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
            if (wasAiming) RefreshGuide(p);
            RefreshTrait(p);
            for(int i=0;i<4;i++)
            {
                var a = (Ability)i;
                float time = p.IsRecast(a) ? 0 : p.Cooldowns[a];
                shade[i].fillAmount = time > 0 ? time/p.SkillCooldown(a) : !p.CanPay(a) ? 1 : 0;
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
            if (!p.IsAlive) message.text = $"{HeroName}将在 {Mathf.CeilToInt(p.Respawn)} 秒后复活";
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
                items[i].sprite = EquipmentIcon(p.Items[i]);
                items[i].color = White;
            }
        }
    }
}
