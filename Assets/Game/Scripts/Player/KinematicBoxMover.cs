using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 一次分轴移动的碰撞结果。
    /// </summary>
    public readonly struct MoveResult
    {
        public readonly bool BlockedX;
        public readonly bool BlockedUp;
        public readonly bool BlockedDown;
        public readonly Collider2D HitCollider;

        public MoveResult(bool blockedX, bool blockedUp, bool blockedDown, Collider2D hitCollider)
        {
            BlockedX = blockedX;
            BlockedUp = blockedUp;
            BlockedDown = blockedDown;
            HitCollider = hitCollider;
        }
    }

    /// <summary>
    /// 运动学分轴碰撞求解。角色不挂 Rigidbody2D，
    /// 位移先经 BoxCast 检测，再写入 Transform。
    /// </summary>
    public static class KinematicBoxMover
    {
        /// <summary>
        /// 按 X → Y 顺序移动 box 所属的 Transform。
        /// 命中时角色停在接触点前 skinWidth 处；
        /// 若已比 skinWidth 更近（或嵌入），会沿反方向推出到该距离。
        /// </summary>
        public static MoveResult Move(BoxCollider2D box, Vector2 delta, float skinWidth, LayerMask solidMask)
        {
            Physics2D.SyncTransforms();

            bool blockedX = false;
            bool blockedUp = false;
            bool blockedDown = false;
            Collider2D hitCollider = null;
            Vector3 position = box.transform.position;

            // X 轴：检测盒上下各收缩 skinWidth，避免贴地 / 贴顶时误判为撞墙。
            if (delta.x != 0f)
            {
                Bounds bounds = box.bounds;
                Vector2 castSize = new Vector2(bounds.size.x, bounds.size.y - skinWidth * 2f);
                float sign = Mathf.Sign(delta.x);
                float travel = Sweep(bounds.center, castSize, Vector2.right * sign,
                    Mathf.Abs(delta.x), skinWidth, solidMask, out Collider2D collider);
                if (collider != null)
                {
                    blockedX = true;
                    hitCollider = collider;
                    delta.x = travel * sign;
                }
            }

            position.x += delta.x;
            box.transform.position = position;
            Physics2D.SyncTransforms();

            // Y 轴：检测盒左右各收缩 skinWidth，避免贴墙下滑时误判为落地。
            if (delta.y != 0f)
            {
                Bounds bounds = box.bounds;
                Vector2 castSize = new Vector2(bounds.size.x - skinWidth * 2f, bounds.size.y);
                float sign = Mathf.Sign(delta.y);
                float travel = Sweep(bounds.center, castSize, Vector2.up * sign,
                    Mathf.Abs(delta.y), skinWidth, solidMask, out Collider2D collider);
                if (collider != null)
                {
                    if (sign > 0f)
                    {
                        blockedUp = true;
                    }
                    else
                    {
                        blockedDown = true;
                    }

                    hitCollider = collider;
                    delta.y = travel * sign;
                }
            }

            position.y += delta.y;
            box.transform.position = position;
            Physics2D.SyncTransforms();

            return new MoveResult(blockedX, blockedUp, blockedDown, hitCollider);
        }

        /// <summary>
        /// 沿 direction 扫描 travel 距离。返回修正后的可移动距离，
        /// 未命中时等于 travel，命中时为“命中距离 - skinWidth”，可能为负值。
        /// </summary>
        private static float Sweep(Vector2 origin, Vector2 castSize, Vector2 direction, float travel,
            float skinWidth, LayerMask solidMask, out Collider2D hitCollider)
        {
            hitCollider = null;
            float distance = travel + skinWidth;
            RaycastHit2D hit = Physics2D.BoxCast(origin, castSize, 0f, direction, distance, solidMask);

            if (hit.collider != null && hit.distance < distance)
            {
                hitCollider = hit.collider;
                return hit.distance - skinWidth;
            }

            return travel;
        }
    }
}
