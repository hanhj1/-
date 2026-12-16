using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 钩锁的绳索与钩头显示。绳索和钩头在运行时创建，
    /// 材质、颜色、宽度、排序层和图片都取自 GameConfig.characterArt。
    /// </summary>
    [RequireComponent(typeof(GrappleHook))]
    [DisallowMultipleComponent]
    public sealed class HookRopeView : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("根配置。绳索与钩头的美术取自 GameConfig.characterArt。")]
        [SerializeField] private GameConfig config;

        private GrappleHook hook;
        private LineRenderer line;
        private SpriteRenderer tipRenderer;
        private Transform tipTransform;
        private Material fallbackMaterial;

        private void Awake()
        {
            hook = GetComponent<GrappleHook>();

            GameObject visual = new GameObject("HookVisual");
            visual.transform.SetParent(transform, false);

            line = visual.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 2;

            GameObject tip = new GameObject("HookTip");
            tip.transform.SetParent(visual.transform, false);
            tipTransform = tip.transform;
            tipRenderer = tip.AddComponent<SpriteRenderer>();

            // 未指定材质时使用引擎自带的 Sprite 材质。
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                fallbackMaterial = new Material(shader);
            }
        }

        private void LateUpdate()
        {
            ApplyArt();

            bool visible = hook.CurrentState != HookState.Idle;
            line.enabled = visible;
            tipRenderer.enabled = visible && tipRenderer.sprite != null;

            if (!visible)
            {
                return;
            }

            line.SetPosition(0, hook.RopeStart);
            line.SetPosition(1, hook.RopeEnd);
            tipTransform.position = hook.RopeEnd;
        }

        private void ApplyArt()
        {
            // 美术配置缺失时使用占位值，保证钩锁仍然可见。
            Color color = Color.white;
            float width = 0.06f;
            int sortingOrder = 11;
            Material material = fallbackMaterial;

            CharacterArtConfig art = config != null ? config.characterArt : null;
            if (art != null)
            {
                color = art.ropeColor;
                width = art.ropeWidth;
                sortingOrder = art.hookSortingOrder;
                material = art.ropeMaterial != null ? art.ropeMaterial : fallbackMaterial;

                if (tipRenderer.sprite != art.hookTipSprite)
                {
                    tipRenderer.sprite = art.hookTipSprite;
                }

                tipTransform.localScale = Vector3.one * art.hookTipScale;
                tipRenderer.sortingOrder = art.hookSortingOrder;
            }

            if (material != null && line.sharedMaterial != material)
            {
                line.sharedMaterial = material;
            }

            line.startColor = color;
            line.endColor = color;
            line.startWidth = width;
            line.endWidth = width;
            line.sortingOrder = sortingOrder;
        }
    }
}
