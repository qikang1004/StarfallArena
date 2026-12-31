using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Starfall.Mobile.UI
{
    internal enum Icon { Attack, Q, W, E, R, Portrait, Recall, Shop, Sword, Book, Gem, Boots, Charm, Disc, Plate, Star, Plain }

    internal sealed class HudKit
    {
        public static readonly Vector2 TopLeft = new Vector2(0, 1), Top = new Vector2(.5f, 1), TopRight = Vector2.one,
            Center = new Vector2(.5f, .5f), BottomLeft = Vector2.zero, Bottom = new Vector2(.5f, 0), BottomRight = new Vector2(1, 0);
        public static readonly Color Ink = Hex(0x0a1731), Navy = Hex(0x13294c), Ice = Hex(0xc7ecff), Gold = Hex(0xffd477),
            Aqua = Hex(0x57dcff), Coral = Hex(0xff6374), White = Color.white;
        public static Color Hex(int value, float alpha = 1) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, (byte)(alpha * 255));
        static readonly Sprite[] sprites = new Sprite[17];
        readonly Font font;
        public HudKit(Font typeface, Texture2D atlas)
        {
            font = typeface;
            if (sprites[0] && sprites[0].texture == atlas) return;
            for (int i = 0; i < 16; i++)
            {
                var rect = new Rect(i % 4 * 256 + 1, 769 - i / 4 * 256, 254, 254);
                sprites[i] = Sprite.Create(atlas, rect, Center, 100, 0, SpriteMeshType.FullRect,
                    i == (int)Icon.Plate ? new Vector4(42,42,42,42) : Vector4.zero);
            }
        }
        public static Sprite SpriteFor(Icon icon) => sprites[(int)icon];
        public static Sprite LoadSprite(string path)
        {
            var texture = Resources.Load<Texture2D>(path);
            if (!texture) throw new System.InvalidOperationException("Missing HUD texture: "+path);
            var sprite = Sprite.Create(texture, new UnityEngine.Rect(0,0,texture.width,texture.height),
                Center,100,0,SpriteMeshType.FullRect);
            sprite.name = texture.name;
            return sprite;
        }
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
            return r;
        }
        public static RectTransform Full(Transform parent, string name)
        {
            var rect = Rect(parent,name,Center,0,0,0,0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }
        public static Image Skin(RectTransform rect, Color color, Icon icon = Icon.Plain, bool touch = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = touch;
            image.sprite = SpriteFor(icon);
            image.color = color;
            if (icon == Icon.Plate)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2.8f;
            }
            return image;
        }
        public static Image ImageAt(Transform parent, string name, Color tint, float x, float y, float w, float h, Icon icon = Icon.Plain) =>
            Skin(Rect(parent,name,Center,x,y,w,h),tint,icon);
        public static RectTransform Plate(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h, Color edge, Color fill)
        {
            var r = Rect(parent,name,anchor,x,y,w,h);
            Skin(r,Ink,Icon.Plate);
            ImageAt(r,"Trim",edge,0,1,w-4,h-4,Icon.Plate);
            ImageAt(r,"Surface",fill,0,1,w-8,h-8,Icon.Plate);
            return r;
        }
        public static Image Disk(Transform parent, float x, float y, float size, Color color, Icon icon = Icon.Disc) =>
            ImageAt(parent,icon.ToString(),color,x,y,size,size,icon);
        public static Image ClippedPortrait(Transform parent, float x, float y, float size, Sprite sprite, string name = "Portrait art")
        {
            var image = Rect(parent,name,Center,x,y,size,size).gameObject.AddComponent<CircularPortrait>();
            image.raycastTarget = false;
            image.sprite = sprite;
            return image;
        }
        public static Image Medallion(Transform parent, string name, Vector2 anchor, float x, float y, float d,
            Color trim, Sprite icon, bool portrait = false)
        {
            var r = Rect(parent,name,anchor,x,y,d,d);
            var face = Skin(r, Ink, Icon.Disc, true);
            Disk(r,0,1,d-5,trim);
            Disk(r,0,1,d-11,Navy);
            if (portrait) ClippedPortrait(r,0,1,d-16,icon,"Icon");
            else ImageAt(r,"Icon",White,0,1,d-16,d-16).sprite = icon;
            return face;
        }
        public static Button Bind(RectTransform r, UnityAction action)
        {
            var button = r.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = r.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true;
            button.onClick.AddListener(action);
            return button;
        }
        public Text Label(Transform parent, string value, int size, float x, float y, Color color, float w = 240, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var r = Rect(parent,"Text",Center,x,y,w,size*1.6f);
            var label = r.gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = font;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = value;
            return label;
        }
        public static Image Bar(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var bg = ImageAt(parent,name,Hex(0x04132a),x,y,width,height);
            var fill = ImageAt(bg.transform,"Fill",color,0,0,width-4,height-4);
            fill.rectTransform.pivot = new Vector2(0,.5f);
            fill.rectTransform.anchoredPosition = new Vector2(2-width/2,0);
            ImageAt(fill.transform,"Sheen",Hex(0xffffff,.24f),0,height*.23f,width-4,Mathf.Max(1,height*.21f));
            return fill;
        }
        public static void SetBar(Image image, float amount) => image.rectTransform.localScale = new Vector3(Mathf.Clamp01(amount), 1, 1);
    }
}
