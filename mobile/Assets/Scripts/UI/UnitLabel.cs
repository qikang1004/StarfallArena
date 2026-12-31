using Starfall.Mobile.Core;
using UnityEngine;
using UnityEngine.UI;
using static Starfall.Mobile.UI.HudKit;

namespace Starfall.Mobile.UI
{
    internal sealed class UnitLabel
    {
        readonly RectTransform marker, root;
        readonly Image bar, lifetime;
        readonly Text level;
        int previous;
        public float Lift { get; private set; }
        // Only the artwork grew. Keep the original vertical extent for screen picking.
        public static float BarHeight(UnitKind kind) => kind switch
        {
            UnitKind.Hero => 4.92f, UnitKind.Boss => 4.45f, _ => Height(kind)
        };
        public static float Height(UnitKind kind) => kind switch
        {
            UnitKind.Hero => 4.27f, UnitKind.Minion => 1.89f, UnitKind.Tower => 3.72f,
            UnitKind.Base => 4.1f, UnitKind.Boss => 3.1f, UnitKind.Clone => 3.73f,
            UnitKind.Wall => 1.82f, UnitKind.Anchor => 2.05f, _ => 2.18f
        };

        public UnitLabel(Unit unit, MobileHud hud)
        {
            bool hero = unit.Kind == UnitKind.Hero, minion = unit.Kind == UnitKind.Minion;
            Color tint = unit.Team == Team.Blue ? Aqua : unit.Team == Team.Red ? Coral : Gold;
            float d = hero ? 22 : minion ? 5 : unit.Kind == UnitKind.Base ? 14 : unit.Structure ? 10 : 8;
            // Ten ring segments must not cover the minimap with markers.
            if (unit.Kind != UnitKind.Wall)
            {
                marker = Disk(hud.Map,0,0,d,hero ? White : Ink).rectTransform;
                if (unit.Structure) marker.localRotation = Quaternion.Euler(0,0,45);
                var center = Disk(marker,0,0,d-(minion?1:3),tint);
                if (unit.Structure) center.sprite = null;
                if (unit is MobileHero champion)
                    ClippedPortrait(marker,0,0,d-6,MobileHud.Portrait(champion.Id,champion.Team));
                else marker.SetSiblingIndex(12);
            }
            root = Rect(hud.World,"Health",Center,0,0,0,0);
            int width = hero ? 103 : minion || unit.Kind==UnitKind.Wall ? 42 : unit.Structure ? 110 : 63;
            bar = Bar(root,"Life",0,0,width,hero ? 15 : 10,tint);
            if (unit is SummonedUnit)
            {
                lifetime = Bar(root,"Duration",0,-7,width,5,Gold);
                if (unit.Kind==UnitKind.Clone) hud.Kit.Label(root,"分身",15,0,15,White);
            }
            if (!hero) return;
            var badge=Disk(root,-width/2,0,31,tint);
            Disk(badge.transform,0,0,27,Ink);
            level=hud.Kit.Label(badge.transform,"1",16,0,1,White);
            var name=hud.Kit.Label(root,unit.Team == Team.Blue ? hud.HeroName : hud.BotName,17,0,20,White);
            var outline=name.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f,-1.5f);
            outline.effectColor=Ink;
        }

        public void Hide()
        {
            if(root.gameObject.activeSelf) root.gameObject.SetActive(false);
            if(marker && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
        }
        public void Draw(Unit unit,Vector3 position,Camera camera,Vector2 size,MobileHero player,MobileHero opponent)
        {
            if (!unit.IsAlive) { Hide(); return; }
            if (marker)
            {
                if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
                marker.anchoredPosition = MobileHud.MapPoint(unit.Position);
            }
            Vector3 v = camera.WorldToViewportPoint(position+Vector3.up*BarHeight(unit.Kind));
            bool visible = v.x > -.02f && v.x < 1.02f && v.y > -.01f && v.y < 1;
            if (unit is SummonedUnit wall && wall.Kind==UnitKind.Wall && wall.HalfLength<1.5f && wall.Hp==wall.MaxHp)
                visible = false;
            if (unit.Kind==UnitKind.Anchor && (player.IsAlive && player.Near(unit.Position,1.6f) ||
                opponent.IsAlive && opponent.Near(unit.Position,1.6f))) visible = false;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            Lift = 0;
            if (!visible) return;
            var offset = (new Vector2(v.x,v.y)-Center)*size + Vector2.up*6;
            if (unit==opponent && player.IsAlive)
            {
                var other = camera.WorldToViewportPoint(new Vector3(player.Position.X,BarHeight(UnitKind.Hero),player.Position.Y));
                float dy = (v.y-other.y)*size.y;
                if (Mathf.Abs(v.x-other.x)*size.x < 128 && Mathf.Abs(dy) < 48)
                {
                    Lift = 48 - dy;
                    offset.y += Lift;
                }
            }
            root.anchoredPosition = offset;
            SetBar(bar, unit.Hp/unit.MaxHp);
            if (unit is SummonedUnit summon) SetBar(lifetime,summon.Remaining/summon.Lifetime);
            if (unit is MobileHero hero && hero.Level!=previous)
            {
                previous=hero.Level;
                level.text=hero.Level.ToString();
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
            anchors[index] = new Vector3(p.X+(victim.Kind==UnitKind.Hero ? 1.35f : .67f),1.3f,p.Y);
            var label = labels[index];
            label.text = damage < .1f ? "招架" : "-" + Mathf.CeilToInt(damage);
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
