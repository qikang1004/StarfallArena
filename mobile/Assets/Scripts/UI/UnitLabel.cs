using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.UI;
using static Starfall.Mobile.UI.HudKit;

namespace Starfall.Mobile.UI
{
    internal sealed class UnitLabel
    {
        readonly RectTransform marker, root;
        readonly Image bar, shield;
        readonly Text level;
        int previous;
        public static float Height(UnitKind kind) => kind switch
        {
            UnitKind.Hero => 4.27f, UnitKind.Minion => 1.89f, UnitKind.Tower => 3.72f,
            UnitKind.Base => 4.1f, UnitKind.Boss => 3.1f, _ => 2.18f
        };

        public UnitLabel(Unit unit, MobileHud hud)
        {
            bool hero = unit.Kind == UnitKind.Hero, minion = unit.Kind == UnitKind.Minion;
            Color tint = unit.Team == Team.Blue ? Aqua : unit.Team == Team.Red ? Coral : Gold;
            float d = hero ? 17 : minion ? 5 : unit.Kind == UnitKind.Base ? 14 : unit.Structure ? 10 : 8;
            marker = Disk(hud.Map,0,0,d,hero ? White : Ink).rectTransform;
            if (unit.Structure) marker.localRotation = Quaternion.Euler(0,0,45);
            var center = Disk(marker,0,0,d-(minion?1:3),tint);
            if (unit.Structure) center.sprite = null;
            if (hero) Disk(marker,0,0,8,Ink,Icon.Star);
            else marker.SetSiblingIndex(12); // Just above the lane paths, below hero markers.
            root = Rect(hud.World,"Health",Center,0,0,0,0);
            int width = hero ? 103 : minion ? 42 : unit.Structure ? 110 : 63;
            bar = Bar(root,"Life",0,0,width,hero ? 15 : 10,tint);
            if (!hero) return;
            shield = Bar(root,"Shield",0,-10,width,7,Ice);
            var badge=Disk(root,-width/2,0,31,tint);
            Disk(badge.transform,0,0,27,Ink);
            level=hud.Kit.Label(badge.transform,"1",16,0,1,White);
            var name=hud.Kit.Label(root,unit.Team == Team.Blue ? "星宝" : "焰角",17,0,20,White);
            var outline=name.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f,-1.5f);
            outline.effectColor=Ink;
        }

        public void Hide()
        {
            if(root.gameObject.activeSelf) root.gameObject.SetActive(false);
            if(marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
        }
        public void Draw(Unit unit,Vector3 position,Camera camera,Vector2 size)
        {
            if (!unit.IsAlive) { Hide(); return; }
            if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
            marker.anchoredPosition = MobileHud.MapPoint(unit.Position);
            Vector3 v = camera.WorldToViewportPoint(position+Vector3.up*Height(unit.Kind));
            bool visible = v.x > -.02f && v.x < 1.02f && v.y > -.01f && v.y < 1;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            root.anchoredPosition = (new Vector2(v.x,v.y)-Center)*size + Vector2.up*6;
            SetBar(bar, unit.Hp/unit.MaxHp);
            if (unit is MobileHero hero)
            {
                if (hero.Level!=previous) { previous=hero.Level; level.text=hero.Level.ToString(); }
                var bg = shield.transform.parent.gameObject;
                if (bg.activeSelf != (hero.Shield>0)) bg.SetActive(hero.Shield>0);
                SetBar(shield,hero.Shield/hero.MaxHp);
            }
        }
    }

    internal sealed class DamageNumbers
    {
        readonly Text[] labels = new Text[12];
        readonly Vector3[] anchors = new Vector3[12];
        readonly float[] times = new float[12];
        int index;
        public DamageNumbers(MobileHud hud)
        {
            for(int i=0;i<labels.Length;i++)
            {
                var label = labels[i] = hud.Kit.Label(hud.World,"",24,0,0,Gold);
                label.gameObject.AddComponent<Shadow>().effectColor = Ink;
                label.enabled = false;
            }
        }
        public void Show(Unit victim, float damage)
        {
            var p = victim.Position;
            anchors[index] = new Vector3(p.X+.67f,1.3f,p.Y);
            var label = labels[index];
            label.text = damage < .1f ? "护盾" : "-" + Mathf.CeilToInt(damage);
            label.color = damage < .1f ? Ice : victim.Team == Team.Blue ? Coral : Gold;
            label.enabled = true;
            times[index] = .64f;
            index = (index+1)%labels.Length;
        }
        public void Tick(Camera camera,Vector2 size,float dt)
        {
            for (int i=0;i<labels.Length;i++)
            {
                if (times[i]<=0) continue;
                times[i] -= dt;
                var label=labels[i];
                if (times[i]<=0) { label.enabled=false; continue; }
                Vector2 v=camera.WorldToViewportPoint(anchors[i]);
                label.rectTransform.anchoredPosition = (v-Center)*size+new Vector2(16,(.64f-times[i])*120);
                label.canvasRenderer.SetAlpha(Mathf.Min(1,times[i]*4));
            }
        }
    }
}
