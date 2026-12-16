using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "CharacterArtConfig", menuName = "Platformer/Character Art Config", order = 4)]
    public sealed class CharacterArtConfig : ScriptableObject
    {
        [Header("角色")]
        [Tooltip("角色图片。为空时运行时生成白色方块占位图。")]
        public Sprite bodySprite;

        [Tooltip("角色图片排序层。")]
        public int bodySortingOrder = 10;

        [Header("钩锁")]
        [Tooltip("钩头图片。为空时隐藏钩头。")]
        public Sprite hookTipSprite;

        [Tooltip("钩头缩放。")]
        public float hookTipScale = 0.25f;

        [Tooltip("钩头与绳索的排序层。")]
        public int hookSortingOrder = 11;

        [Header("绳索")]
        [Tooltip("绳索材质。为空时运行时使用 Sprites/Default。")]
        public Material ropeMaterial;

        [Tooltip("绳索颜色。")]
        public Color ropeColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        [Tooltip("绳索宽度。")]
        public float ropeWidth = 0.06f;
    }
}
