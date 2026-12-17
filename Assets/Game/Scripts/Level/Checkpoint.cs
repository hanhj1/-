using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 存档点：角色进入触发区域后由 RespawnManager 激活，
    /// 激活后的位置成为角色掉落死亡时的复活点。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Checkpoint : MonoBehaviour
    {
        [Header("复活点")]
        [Tooltip("角色复活位置。为空时使用本物体位置。")]
        [SerializeField] private Transform respawnPoint;

        [Header("触发区域")]
        [Tooltip("触发区域大小（世界单位），以本物体位置为中心。")]
        [SerializeField] private Vector2 triggerSize = new Vector2(1.5f, 2.4f);

        [Header("外观")]
        [Tooltip("用于显示激活状态的 SpriteRenderer。为空时自动查找同物体上的 SpriteRenderer。")]
        [SerializeField] private SpriteRenderer indicator;

        [Tooltip("未激活时的颜色。")]
        [SerializeField] private Color inactiveColor = new Color(0.55f, 0.6f, 0.7f, 1f);

        [Tooltip("激活后的颜色。")]
        [SerializeField] private Color activeColor = new Color(0.35f, 0.9f, 0.55f, 1f);

        public bool IsActivated { get; private set; }

        /// <summary>角色复活时使用的世界坐标。</summary>
        public Vector2 RespawnPosition => respawnPoint != null
            ? new Vector2(respawnPoint.position.x, respawnPoint.position.y)
            : new Vector2(transform.position.x, transform.position.y);

        private void Awake()
        {
            if (indicator == null)
            {
                indicator = GetComponent<SpriteRenderer>();
            }

            ApplyIndicator();
        }

        /// <summary>角色碰撞盒是否与触发区域重叠。</summary>
        public bool Overlaps(Bounds playerBounds)
        {
            Vector2 center = transform.position;
            Vector2 half = triggerSize * 0.5f;
            return playerBounds.max.x >= center.x - half.x
                && playerBounds.min.x <= center.x + half.x
                && playerBounds.max.y >= center.y - half.y
                && playerBounds.min.y <= center.y + half.y;
        }

        public void SetActivated(bool activated)
        {
            IsActivated = activated;
            ApplyIndicator();
        }

        private void ApplyIndicator()
        {
            if (indicator == null)
            {
                return;
            }

            indicator.color = IsActivated ? activeColor : inactiveColor;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(triggerSize.x, triggerSize.y, 0f));

            Vector3 point = respawnPoint != null ? respawnPoint.position : transform.position;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(point, 0.2f);
        }
    }
}
