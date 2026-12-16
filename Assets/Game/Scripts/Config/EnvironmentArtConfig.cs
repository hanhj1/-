using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "EnvironmentArtConfig", menuName = "Platformer/Environment Art Config", order = 5)]
    public sealed class EnvironmentArtConfig : ScriptableObject
    {
        [Header("场景图片")]
        [Tooltip("地面矩形使用的图片。")]
        public Sprite groundSprite;

        [Tooltip("平台矩形使用的图片。")]
        public Sprite platformSprite;

        [Header("渲染")]
        [Tooltip("场景物件的排序层。")]
        public int sortingOrder;
    }
}
