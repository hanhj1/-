using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    public enum BlockType
    {
        Ground,
        Platform
    }

    /// <summary>
    /// 场景矩形的美术绑定：按 BlockType 从 GameConfig.environmentArt 取图片和排序层。
    /// 配置或图片为空时保留预制体上的原图。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class EnvironmentArtBinder : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("根配置。场景美术取自 GameConfig.environmentArt。")]
        [SerializeField] private GameConfig config;

        [Tooltip("矩形类型，决定使用地面图片还是平台图片。")]
        [SerializeField] private BlockType blockType = BlockType.Ground;

        private SpriteRenderer spriteRenderer;

        public BlockType BlockType
        {
            get => blockType;
            set => blockType = value;
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            Apply();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            EnvironmentArtConfig art = config != null ? config.environmentArt : null;
            if (art == null)
            {
                return;
            }

            Sprite sprite = blockType == BlockType.Ground ? art.groundSprite : art.platformSprite;
            if (sprite != null && spriteRenderer.sprite != sprite)
            {
                spriteRenderer.sprite = sprite;
            }

            spriteRenderer.sortingOrder = art.sortingOrder;
        }
    }
}
