using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Starfall.Mobile.UI.HudKit;

namespace Starfall.Mobile.UI
{
    public sealed partial class MobileHud
    {
        static readonly string[] Equipment = { "攻击之剑", "法术之书", "生命宝石", "疾风之靴", "魔法护符" };
        static readonly string[] Bonus = { "攻击力 +36", "法强 +70", "生命 +360", "移速 +1.1", "法力 +260" };
        static readonly Sprite[] equipmentIcons = new Sprite[Equipment.Length];
        RectTransform overlay, shop, pause, result;
        CanvasGroup controls;
        Text storeInfo, purchase, outcome, stats;
        readonly Text[] purchaseStates = new Text[Equipment.Length];
        readonly Image[] inventory = new Image[6];

        static Sprite EquipmentIcon(Item item)
        {
            int index = (int)item;
            var icon = equipmentIcons[index];
            if (!icon || !icon.texture)
                equipmentIcons[index] = icon = LoadSprite("ShopIcons/Shop_Items_"+index);
            return icon;
        }

        void Action(Transform parent, string label, float x, float y, UnityAction action, bool main = true)
        {
            var key = Plate(parent,label,Center,x,y,208,63,main?Gold:Ice,main?Hex(0xf4ac37):Navy);
            Kit.Label(key,label,23,0,2,main?Ink:White);
            Bind(key,action);
        }
        void Menus()
        {
            controls = safe.gameObject.AddComponent<CanvasGroup>();
            PickerButton();
            overlay = Full(transform,"Modal blocker");
            Skin(overlay,Hex(0x04132d,.68f),Icon.Plain,true);
            pause = Plate(overlay,"Pause menu",Center,0,0,680,428,Gold,Navy);
            Kit.Label(pause,"对局暂停",37,0,147,Gold);
            Kit.Label(pause,"摧毁任意一座敌方防御塔，再击碎红色水晶",23,0,77,White);
            Kit.Label(pause,"左手移动，右手按住双剑普攻，移动时也能施法",19,0,20,Ice);
            Kit.Label(pause,match.Player.Id == HeroId.Gale
                ? "按住 Q 蓄力，点 W 后选敌，E 翻滚，点 R 后拖动选区"
                : "轻点智能施法，拖动选区或锁定",19,0,-24,Ice);
            Kit.Label(pause,"松手施放，移入右上方 × 后松手取消",19,0,-68,Ice);
            Action(pause,"重新开始",-216,-145,driver.Restart,false);
            Action(pause,"换人重开",0,-145,driver.ChooseHero,false);
            Action(pause,"继续战斗",216,-145,driver.Resume);

            shop = Plate(overlay,"Equipment store",Center,0,0,884,518,Gold,Navy);
            Kit.Label(shop,"装备商店",32,-299,204,Gold);
            storeInfo = Kit.Label(shop,"",20,180,204,Ice,320);
            for (int i=0;i<Equipment.Length;i++)
            {
                var item = (Item)i;
                var r = Plate(shop,Equipment[i],Center,(i-2)*164,42,152,228,Hex(0x547d9f),Ink);
                Disk(r,0,56,79,Gold);
                Disk(r,0,56,73,Navy);
                ImageAt(r,"Item art",White,0,56,68,68).sprite = EquipmentIcon(item);
                Kit.Label(r,Equipment[i],22,0,-7,White,140);
                Kit.Label(r,Bonus[i],17,0,-38,Ice,140);
                Kit.Label(r,MatchSimulation.Price(item)+" 金币",20,0,-65,Gold,140).name = "Item price";
                purchaseStates[i] = Kit.Label(r,"",18,0,-92,Ice,140);
                purchaseStates[i].name = "Item state";
                Bind(r,()=>Buy(item));
            }
            for(int i=0;i<6;i++)
            {
                var slot=Disk(shop,(i-2.5f)*60,-116,53,Ink);
                inventory[i]=Disk(slot.transform,0,0,46,White);
            }
            purchase = Kit.Label(shop,"",19,-132,-197,Gold,400);
            Action(shop,"返回战场",272,-193,driver.Resume);

            result = Plate(overlay,"Match result",Center,0,0,664,390,Gold,Navy);
            Disk(result,0,146,56,Gold,Icon.Star);
            Disk(result,-233,51,78,Aqua);
            Disk(result,233,51,78,Coral);
            ClippedPortrait(result,-233,51,72,Portrait(match.Player.Id,Team.Blue));
            ClippedPortrait(result,233,51,72,Portrait(match.Bot.Id,Team.Red));
            Kit.Label(result,HeroName,17,-233,0,Ice);
            Kit.Label(result,BotName,17,233,0,Coral);
            outcome = Kit.Label(result,"",53,0,75,Gold);
            stats = Kit.Label(result,"",22,0,-23,White);
            Action(result,"更换英雄",-119,-126,driver.ChooseHero,false);
            Action(result,"再来一局",119,-126,driver.Restart);
            Close();
        }

        void Buy(Item item)
        {
            bool ok = match.Buy(item, out var status, out int missingGold);
            purchase.text = ok ? "已装备：" + Equipment[(int)item] : PurchaseText(status,missingGold);
            Store();
        }

        static string PurchaseText(PurchaseStatus status, int missingGold) => status switch
        {
            PurchaseStatus.Available => "可购买",
            PurchaseStatus.InsufficientGold => $"再得 {missingGold} 金币",
            PurchaseStatus.AlreadyOwned => "已购一双",
            PurchaseStatus.InventoryFull => "装备栏已满",
            PurchaseStatus.MatchFinished => "对局已结束",
            _ => "装备不可购买"
        };

        void Store()
        {
            var p = match.Player;
            storeInfo.text = $"金币 {p.Gold}     装备 {p.Items.Count}/6     已暂停";
            for (int i=0;i<purchaseStates.Length;i++)
            {
                var status = match.GetPurchaseStatus((Item)i,out int missingGold);
                purchaseStates[i].text = PurchaseText(status,missingGold);
                purchaseStates[i].color = status == PurchaseStatus.Available ? Ice : Coral;
            }
            for(int i=0;i<inventory.Length;i++)
            {
                inventory[i].enabled = i < p.Items.Count;
                if (inventory[i].enabled) inventory[i].sprite = EquipmentIcon(p.Items[i]);
            }
            Refresh(0);
        }
        public void Open(bool shopping)
        {
            // Disable gameplay immediately, even before the overlay's first rendered frame.
            controls.blocksRaycasts = false;
            overlay.gameObject.SetActive(true);
            shop.gameObject.SetActive(shopping);
            pause.gameObject.SetActive(!shopping);
            result.gameObject.SetActive(false);
            if (shopping)
            {
                purchase.text="点选装备即可购买，属性立即生效";
                Store();
            }
        }
        public void Close()
        {
            overlay.gameObject.SetActive(false);
            controls.blocksRaycasts = true;
        }
        public void Result()
        {
            var p = match.Player;
            bool won = match.Winner == Team.Blue;
            controls.blocksRaycasts = false;
            overlay.gameObject.SetActive(true);
            shop.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            result.gameObject.SetActive(true);
            outcome.text = won ? "胜利" : "失败";
            outcome.color = won ? Gold : Coral;
            stats.text = $"击杀 {p.Kills}     阵亡 {p.Deaths}     助攻 {p.Assists}\n等级 {p.Level}     剩余金币 {p.Gold}     用时 {Timer(match.Time)}";
        }
    }
}
