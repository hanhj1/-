using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    public enum HookState
    {
        Idle,
        Flying,
        Attached
    }

    /// <summary>
    /// 钩锁：按下后朝目标方向伸出，长按持续延长，命中可抓取物件后进入圆周摆荡，松开后脱离。
    /// 本脚本在 PlayerController 之前执行，摆荡期间接管角色的位移。
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerController))]
    [DisallowMultipleComponent]
    public sealed class GrappleHook : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("根配置。钩锁参数取自 GameConfig.grapple，摆荡重力取自 GameConfig.character。")]
        [SerializeField] private GameConfig config;

        private PlayerController player;

        private HookState state = HookState.Idle;

        // 飞行阶段
        private Vector2 aimDirection = Vector2.right;
        private Vector2 launchOrigin;
        private float hookLength;
        private bool tipStopped;

        // 摆荡阶段
        private Vector2 anchor;
        private float ropeLength;
        private float theta;
        private float tangentialSpeed;

        private bool pressQueued;
        private bool releaseQueued;
        private bool missingConfigLogged;

        public HookState CurrentState => state;

        public bool IsAttached => state == HookState.Attached;

        /// <summary>吸附点。未吸附时无意义。</summary>
        public Vector2 Anchor => anchor;

        /// <summary>当前钩头位置。空闲时无意义。</summary>
        public Vector2 TipPosition => launchOrigin + aimDirection * hookLength;

        /// <summary>绳索终点：飞行中为钩头，吸附后为锚点。</summary>
        public Vector2 RopeEnd => state == HookState.Attached ? anchor : TipPosition;

        /// <summary>绳索起点，即角色碰撞盒中心。</summary>
        public Vector2 RopeStart => player.Center;

        /// <summary>摆荡半径，即角色中心到锚点的距离。</summary>
        public float RopeLength => ropeLength;

        /// <summary>
        /// 摆荡角度。0 表示角色在锚点正下方（圆周最低点），沿逆时针方向增大。
        /// </summary>
        public float Theta => theta;

        /// <summary>
        /// 高度值：以圆周最低点为 0，等于 ropeLength * (1 - cos(theta))。
        /// </summary>
        public float HeightValue => ropeLength * (1f - Mathf.Cos(theta));

        /// <summary>速度值：切向速度的大小。</summary>
        public float SpeedValue => Mathf.Abs(tangentialSpeed);

        private void Awake()
        {
            player = GetComponent<PlayerController>();
        }

        private void Update()
        {
            InputManager input = InputManager.Instance;
            if (input.HookPressed)
            {
                pressQueued = true;
            }

            if (input.HookReleased)
            {
                releaseQueued = true;
            }
        }

        private void FixedUpdate()
        {
            if (!HasConfig)
            {
                pressQueued = false;
                releaseQueued = false;

                if (state != HookState.Idle)
                {
                    state = HookState.Idle;
                    player.EndGrapple(Vector2.zero);
                }

                LogMissingConfigOnce();
                return;
            }

            missingConfigLogged = false;

            bool pressed = pressQueued;
            bool released = releaseQueued;
            pressQueued = false;
            releaseQueued = false;

            // 只有松开钩锁输入才会退出钩锁状态。
            if (released)
            {
                Release();
                return;
            }

            switch (state)
            {
                case HookState.Idle:
                    if (pressed)
                    {
                        StartFlying();
                    }

                    break;

                case HookState.Flying:
                    TickFlying();
                    break;

                case HookState.Attached:
                    if (player.TryConsumeJumpPress())
                    {
                        JumpOff();
                    }
                    else
                    {
                        TickAttached();
                    }

                    break;
            }
        }

        private void OnDisable()
        {
            if (state == HookState.Attached && player != null)
            {
                player.EndGrapple(Vector2.zero);
            }

            state = HookState.Idle;
            pressQueued = false;
            releaseQueued = false;
        }

        private bool HasConfig => config != null && config.grapple != null && config.character != null;

        private void StartFlying()
        {
            InputManager input = InputManager.Instance;

            launchOrigin = player.Center;
            if (input.HasPointer)
            {
                aimDirection = (input.PointerWorldPosition - launchOrigin).normalized;
            }
            else
            {
                aimDirection = new Vector2(player.FacingDirection, 0f);
            }

            hookLength = 0f;
            tipStopped = false;
            state = HookState.Flying;

            TickFlying();
        }

        /// <summary>
        /// 飞行阶段：长按期间持续延长，命中后停在命中点；距离足够时吸附。
        /// 到达最大射程仍未命中时钩头直接消失。
        /// </summary>
        private void TickFlying()
        {
            if (tipStopped)
            {
                return;
            }

            GrappleConfig grapple = config.grapple;
            float deltaTime = Time.fixedDeltaTime;

            float previousLength = hookLength;
            hookLength = Mathf.Min(previousLength + grapple.extendSpeed * deltaTime, grapple.maxRange);
            float segment = hookLength - previousLength;
            if (segment > 0f)
            {
                Vector2 start = launchOrigin + aimDirection * previousLength;
                RaycastHit2D hit = Physics2D.CircleCast(
                    start, grapple.hookRadius, aimDirection, segment, grapple.grappleLayerMask);
                if (hit.collider != null)
                {
                    hookLength = previousLength + hit.fraction * segment;
                    tipStopped = true;

                    Vector2 center = player.Center;
                    float distance = Vector2.Distance(center, hit.point);

                    // 距离太近时不吸附，避免角色贴着命中点高速转圈。
                    if (distance < grapple.minRopeLength)
                    {
                        return;
                    }

                    anchor = hit.point;
                    ropeLength = distance;
                    theta = Mathf.Atan2(center.x - anchor.x, anchor.y - center.y);

                    Vector2 tangent = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                    tangentialSpeed = Vector2.Dot(player.Velocity, tangent) * grapple.initialTangentialTransfer;

                    state = HookState.Attached;
                    player.BeginGrapple();
                    return;
                }
            }

            // 到达最大射程仍未勾到任何东西：钩头立即收回消失。
            if (hookLength >= grapple.maxRange)
            {
                state = HookState.Idle;
            }
        }

        /// <summary>
        /// 摆荡阶段：高度势能与速度按配置转换率互相转换，位置被约束在圆周上；
        /// 只有角色低于抓钩点时方向输入才会影响转换率。
        /// </summary>
        private void TickAttached()
        {
            GrappleConfig grapple = config.grapple;
            CharacterConfig character = config.character;
            float deltaTime = Time.fixedDeltaTime;
            float gravity = character.gravity;

            Vector2 center = player.Center;
            bool belowAnchor = center.y < anchor.y;
            float moveAxis = InputManager.Instance.MoveAxis;

            // 没有高度和速度时，方向键给一个极低的起步速度，使其刚好能摆到 seedHeightRatio * 绳长 的高度。
            bool atRest = HeightValue <= grapple.restHeightThreshold * ropeLength
                && Mathf.Abs(tangentialSpeed) <= grapple.restSpeedThreshold;
            if (atRest && belowAnchor && moveAxis != 0f)
            {
                float seedSpeed = Mathf.Sqrt(2f * gravity * grapple.seedHeightRatio * ropeLength);
                tangentialSpeed = Mathf.Sign(moveAxis) * seedSpeed;
            }

            float sinTheta = Mathf.Sin(theta);
            float motionSign = Mathf.Abs(tangentialSpeed) > Mathf.Epsilon
                ? Mathf.Sign(tangentialSpeed)
                : Mathf.Sign(-sinTheta);
            bool ascending = tangentialSpeed * sinTheta > 0f;

            float conversion;
            if (ascending)
            {
                // 速度势能转化为高度势能：不损失。
                conversion = grapple.ascendConversion;
            }
            else
            {
                // 高度势能转化为速度：无输入 0.8，同向输入 1.5，反方向 0.8 * 0.8；
                // 高于抓钩点时方向输入不提供加速，按无输入处理。
                float inputSign = belowAnchor ? Mathf.Sign(moveAxis) : 0f;
                if (inputSign == 0f)
                {
                    conversion = grapple.idleConversion;
                }
                else if (inputSign == motionSign)
                {
                    conversion = grapple.assistConversion;
                }
                else
                {
                    conversion = grapple.reverseConversion;
                }
            }

            float tangentialAcceleration = -gravity * sinTheta * conversion;
            tangentialSpeed = Mathf.Clamp(
                tangentialSpeed + tangentialAcceleration * deltaTime,
                -grapple.maxSwingSpeed,
                grapple.maxSwingSpeed);

            // 角速度由当前速度和绳长决定：速度越大转得越快。
            float nextTheta = theta + tangentialSpeed / ropeLength * deltaTime;
            Vector2 target = anchor + new Vector2(
                ropeLength * Mathf.Sin(nextTheta),
                -ropeLength * Mathf.Cos(nextTheta));

            MoveResult result = player.MoveAndCollide(target - center);
            bool blocked = result.BlockedX || result.BlockedUp || result.BlockedDown;
            if (blocked)
            {
                // 摆荡被挡住时速度归零，但仍保持吸附；松手才会退出。
                tangentialSpeed = 0f;
            }

            // 以实际位置重算半径和角度，保证下一帧的圆周约束与画面一致。
            Vector2 offset = player.Center - anchor;
            ropeLength = offset.magnitude;
            theta = Mathf.Atan2(offset.x, -offset.y);

            Vector2 tangent = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
            player.Velocity = tangent * tangentialSpeed;
        }

        /// <summary>
        /// 摆荡中按跳跃：断开钩锁并立刻在空中起跳，保留当前切向速度。
        /// </summary>
        private void JumpOff()
        {
            Vector2 tangent = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
            Vector2 exitVelocity = tangent * tangentialSpeed * config.grapple.releaseVelocityMultiplier;
            state = HookState.Idle;
            player.ApplyGrappleJump(exitVelocity);
        }

        /// <summary>
        /// 强制收起钩锁并回到 Idle，不产生松手速度。供总控在剧本状态使用。
        /// </summary>
        public void ForceIdle()
        {
            state = HookState.Idle;
            pressQueued = false;
            releaseQueued = false;
            tipStopped = false;
            hookLength = 0f;
        }

        private void Release()
        {
            if (state == HookState.Attached)
            {
                // 松手后沿切向飞出。
                Vector2 tangent = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                player.EndGrapple(tangent * tangentialSpeed * config.grapple.releaseVelocityMultiplier);
            }

            state = HookState.Idle;
        }

        private void LogMissingConfigOnce()
        {
            if (missingConfigLogged)
            {
                return;
            }

            missingConfigLogged = true;
            Debug.LogError("[GrappleHook] 缺少 GameConfig、GrappleConfig 或 CharacterConfig，钩锁已停用。", this);
        }
    }
}
