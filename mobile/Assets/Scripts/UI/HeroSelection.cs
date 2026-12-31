using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.UI;
using static Starfall.Mobile.UI.HudKit;

namespace Starfall.Mobile.UI
{
    public sealed partial class MobileHud
    {
        static readonly (string name, string role, int color, string trait, string resource, string passive,
            (string name, string effect)[] skills)[] Heroes =
        {
            ("星宝", "法师", 0x56ceff, "星轨共鸣", "星能", "技能命中叠满三层，Q 多弹一次", new[] {
                ("星星弹射", "连弹附近目标，途经星标引爆"), ("星之锚点", "拖放星标，持续五秒，可摧毁"),
                ("星门跃迁", "瞬移留门，再点 E 返回"), ("星河星座", "星雨循轨落下，星标增强终爆") }),
            ("炽尾", "战士", 0xff903f, "狐火战意", "怒火", "普攻与受击积怒，满怒强化技能", new[] {
                ("烈焰三连斩", "挥斩可转向，第三斩击退"), ("炎刃格挡", "招架英雄攻击，反击并积怒"),
                ("烈火追猎", "冲锋灼烧敌人，普攻追加伤害"), ("九尾焚天", "狐影沿途燃烧，终点爆炸") }),
            ("澜音", "控制法师", 0x40d8ff, "潮汐循环", "潮汐", "命中积攒潮汐，满层强化下个技能", new[] {
                ("水灵追踪", "追踪近敌，减速并留下水域"), ("生命泉涌", "水域治疗友军，减速敌人"),
                ("潮汐牵引", "水流将沿途敌人拉向终点"), ("深海漩涡", "持续向中心牵引，最后爆发") }),
            ("逐风", "射手", 0x48e5ac, "风之节奏", "风势", "普攻满层强化射击，脱战风势衰减", new[] {
                ("穿云蓄力箭", "按住加长射程，松手穿透射击"), ("风之标记", "攻击标记目标提速，击败返冷却"),
                ("风行步", "翻滚后下次普攻连射双箭"), ("万羽归宗", "多轮箭雨，优先追击标记目标") }),
            ("岩芽", "坦克", 0xbad85b, "大地生息", "地能", "脱战积攒能量，满能量回复生命", new[] {
                ("巨岩投掷", "巨岩命中后炸开并击退"), ("大地屏障", "拖动立起石墙，阻挡双方移动"),
                ("根须缠绕", "禁锢范围内敌人，阻止位移"), ("山岳降临", "跃起砸地，环形石墙困住敌人") }),
            ("夜刃", "刺客", 0xbe99ff, "暗影印记", "影印", "命中英雄叠影印，三层后普攻引爆", new[] {
                ("月影飞刃", "双刃飞出与返回各命中一次"), ("暗影分身", "留下分身模仿移动，吸引攻击"),
                ("影子交换", "与分身换位，无分身时突进留影"), ("终夜猎杀", "锁定突袭，影印和低血量增伤") })
        };

        static readonly Sprite[] models = new Sprite[Heroes.Length], faces = new Sprite[Heroes.Length];
        static Sprite flamehornPortrait;
        static readonly string[] portraitNames = { "starbud", "ember", "tide", "gale", "moss", "dusk" };
        // SkillAtlas rows follow HeroId. Columns are passive, Q, W, E, R and one spare.
        static readonly Sprite[,] skills = new Sprite[Heroes.Length,5];
        static void LoadHeroArt()
        {
            if (models[0] && models[0].texture && skills[0,0] && skills[0,0].texture &&
                flamehornPortrait && flamehornPortrait.texture) return;
            var atlas = Resources.Load<Texture2D>("HeroAtlas");
            var spells = Resources.Load<Texture2D>("SkillAtlas");
            Sprite Tile(Texture2D sheet,int column,int row,int size) => Sprite.Create(sheet,
                new UnityEngine.Rect(column*size+1,sheet.height-(row+1)*size+1,size-2,size-2),
                Center,100,0,SpriteMeshType.FullRect);
            for (int i=0;i<Heroes.Length;i++)
            {
                models[i] = Tile(atlas,i%4,i/4,256);
                faces[i] = LoadSprite("Portraits/Portrait_"+portraitNames[i]);
                for (int j=0;j<5;j++) skills[i,j] = Tile(spells,j,i,128);
            }
            flamehornPortrait = LoadSprite("Portraits/Portrait_flamehorn");
        }

        internal static Sprite Portrait(HeroId id, Team team = Team.Blue) =>
            id == HeroId.Starbud && team == Team.Red ? flamehornPortrait : faces[(int)id];
        static Sprite SkillIcon(HeroId id,int slot) => skills[(int)id,slot+1];
        static string OpponentName(HeroId id) => id == HeroId.Starbud ? "焰角" : Heroes[(int)id].name;
        public string HeroName => Heroes[(int)match.Player.Id].name;
        public string BotName => OpponentName(match.Bot.Id);
        public string SkillName(Ability slot) => Heroes[(int)match.Player.Id].skills[(int)slot].name;

        RectTransform chooseButton, picker, selection;
        HeroId preview, opponent;
        Text rival;
        bool returnToMenu;
        Image model, backdrop, traitIcon, rivalPortrait;
        Text title, role, trait, passive, confirm, prompt;
        readonly Image[] portraits = new Image[Heroes.Length], icons = new Image[4];
        readonly Text[] names = new Text[4], descriptions = new Text[4];
        public bool ChoosingHero => picker && picker.gameObject.activeSelf;

        void PickerButton()
        {
            chooseButton = Plate(safe,"Choose hero",TopLeft,110,-320,188,68,Gold,Hex(0xf4ac37));
            Disk(chooseButton,-60,1,51,Ink);
            ClippedPortrait(chooseButton,-60,1,46,Portrait(match.Player.Id));
            Kit.Label(chooseButton,"选择英雄",22,19,2,Ink);
            Kit.Label(chooseButton,"›",30,73,3,Ink);
            Bind(chooseButton,driver.ChooseHero);
        }

        void RefreshPickerButton()
        {
            bool visible = !match.Started && !wasAiming;
            if (chooseButton.gameObject.activeSelf != visible) chooseButton.gameObject.SetActive(visible);
        }

        void CreatePicker()
        {
            picker = Full(transform,"Hero picker");
            Skin(picker,Hex(0x031329,.82f),Icon.Plain,true);
            var panel = Plate(picker,"Roster",Center,0,0,1072,602,Gold,Hex(0x0d2140));
            selection = panel;
            Disk(panel,-484,251,36,Gold,Icon.Star);
            Kit.Label(panel,"选择英雄",32,-388,251,White);
            var cycle = Plate(panel,"Next opponent",Center,-142,251,233,56,Coral,Navy);
            Disk(cycle,-87,1,39,Coral);
            rivalPortrait = ClippedPortrait(cycle,-87,1,35,Portrait(match.Bot.Id,Team.Red));
            rival=Kit.Label(cycle,"",20,18,1,White);
            Bind(cycle,()=>ShowOpponent((HeroId)(((int)opponent+1)%Heroes.Length)));
            ImageAt(panel,"Divider",Hex(0x355073),-5,0,2,524);
            for (int i=0;i<Heroes.Length;i++)
            {
                var id=(HeroId)i;
                var card=Plate(panel,"Pick "+id,Center,-427+i%3*165,106-i/3*210,152,196,Hex(0x345579),Navy);
                portraits[i]=card.GetChild(0).GetComponent<Image>();
                Disk(card,0,29,116,Hex(Heroes[i].color));
                Disk(card,0,29,111,Ink);
                ClippedPortrait(card,0,29,108,Portrait(id));
                Kit.Label(card,Heroes[i].name,24,0,-44,White);
                Kit.Label(card,Heroes[i].role,17,0,-73,Hex(Heroes[i].color));
                Bind(card,()=>Preview(id));
            }
            prompt=Kit.Label(panel,"",18,-261,-245,Ice);
            backdrop=Disk(panel,110,178,163,Ice);
            Disk(panel,110,178,155,Navy);
            model=ImageAt(panel,"Hero preview",White,110,180,184,184);
            title=Kit.Label(panel,"",38,258,230,White);
            role=Kit.Label(panel,"",22,351,225,Ice);
            traitIcon=Disk(panel,234,175,33,White);
            trait=Kit.Label(panel,"",19,377,175,Gold,237,TextAnchor.MiddleLeft);
            passive=Kit.Label(panel,"",17,363,128,White,295,TextAnchor.MiddleLeft);
            passive.horizontalOverflow=HorizontalWrapMode.Wrap;
            passive.rectTransform.sizeDelta=new Vector2(295,62);
            for(int i=0;i<4;i++)
            {
                int y=46-i*65;
                ImageAt(panel,"Rule",Hex(0x253e61),264,y+32,470,1);
                icons[i]=Disk(panel,58,y,54,White);
                Kit.Label(panel,((Ability)i).ToString(),19,106,y,Gold);
                names[i]=Kit.Label(panel,"",20,177,y,White,104,TextAnchor.MiddleLeft);
                descriptions[i]=Kit.Label(panel,"",17,373,y,Ice,268,TextAnchor.MiddleLeft);
            }
            Action(panel,"返回",136,-242,BackFromHeroes,false);
            var go=Plate(panel,"Confirm hero",Center,384,-242,242,63,Gold,Hex(0xf4ac37));
            confirm=Kit.Label(go,"",23,0,2,Ink);
            Bind(go,()=>driver.RestartWith(preview,opponent));
        }

        public void ShowHeroes()
        {
            if (!picker) CreatePicker();
            returnToMenu = overlay.gameObject.activeSelf;
            overlay.gameObject.SetActive(false);
            controls.blocksRaycasts = false;
            picker.gameObject.SetActive(true);
            selection.position = safe.TransformPoint(safe.rect.center);
            selection.localScale = Vector3.one*Mathf.Min(1,Mathf.Min(safe.rect.width/1088,safe.rect.height/618));
            prompt.text = match.Started && !match.Winner.HasValue ? "确认后将结束本局，重新开始" :
                match.Player.Items.Count>0 && !match.Started ? "确认后将重置已购装备和金币" : "点选头像查看技能，确认后进入战场";
            ShowOpponent(match.Bot.Id);
            Preview(match.Player.Id);
        }

        void ShowOpponent(HeroId id)
        {
            opponent=id;
            rivalPortrait.sprite = Portrait(id,Team.Red);
            rival.text="对手  ·  "+OpponentName(id)+"   ›";
        }

        void Preview(HeroId id)
        {
            preview=id;
            var hero=Heroes[(int)id];
            for(int i=0;i<Heroes.Length;i++) portraits[i].color=i==(int)id ? Gold : Hex(0x345579);
            model.sprite=models[(int)id];
            backdrop.color=role.color=Hex(hero.color);
            title.text=hero.name;
            role.text=hero.role;
            traitIcon.sprite=skills[(int)id,0];
            trait.text="被动  ·  "+hero.trait;
            passive.text=hero.passive;
            confirm.text=match.Started && !match.Winner.HasValue ? "确认重开" : hero.name+"出战";
            for(int i=0;i<4;i++)
            {
                icons[i].sprite=SkillIcon(id,i);
                names[i].text=hero.skills[i].name;
                descriptions[i].text=hero.skills[i].effect;
            }
        }

        public void BackFromHeroes()
        {
            picker.gameObject.SetActive(false);
            if (returnToMenu) overlay.gameObject.SetActive(true);
            else driver.Resume();
        }
    }
}
