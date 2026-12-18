using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 角色控制器：自定义重力、满速移动、地面跳跃、运动学碰撞。
    /// 不挂 Rigidbody2D，位移由 KinematicBoxMover 求解。
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        public enum State
        {
            Idle,
            Normal,
            Grapple
        }

        [Header("配置")]
        [Tooltip("根配置。运动参数取自 GameConfig.character，美术取自 GameConfig.characterArt。")]
        [SerializeField] private GameConfig config;

        private BoxCollider2D boxCollider;
        private SpriteRenderer bodyRenderer;
        private Sprite fallbackSprite;

        private State state = State.Normal;
        private Vector2 velocity;
        private bool isGrounded;
        private float facingDirection = 1f;
        private bool jumpPressPending;
        private int jumpBufferRemaining;
        private int coyoteRemaining;
        private bool keepExitVelocity;
        private bool missingConfigLogged;

        public Vector2 Velocity
        {
            get => velocity;
            set => velocity = value;
        }

        public bool IsGrounded => isGrounded;

        /// <summary>最近一次非零水平输入的方向，+1 为右，-1 为左。</summary>
        public float FacingDirection => facingDirection;

        public State CurrentState => state;

        /// <summary>碰撞盒中心，钩锁的瞄准、绳索起点和圆周计算都以它为准。</summary>
        public Vector2 Center => boxCollider.bounds.center;

        /// <summary>碰撞盒的世界包围盒。</summary>
        public Bounds Bounds => boxCollider.bounds;

        private void Awake()
        {
            boxCollider = GetComponent<BoxCollider2D>();
            bodyRenderer = GetComponent<SpriteRenderer>();
            ApplyColliderConfig();

            if (bodyRenderer == null)
            {
                Debug.LogWarning("[PlayerController] 未找到 SpriteRenderer，角色不会显示。", this);
            }

            if (config != null)
            {
                InputManager.Instance.BindConfig(config);
            }
        }

        private void Update()
        {
            ApplyColliderConfig();

            if (state != State.Idle && InputManager.Instance.JumpPressed)
            {
                // 只锁存按下事件，真正的跳跃判定和帧计数在 FixedUpdate 中处理。
                jumpPressPending = true;
            }
        }

        private void LateUpdate()
        {
            ApplyBodyArt();
        }

        private void FixedUpdate()
        {
            CharacterConfig character = config != null ? config.character : null;
            if (character == null)
            {
                jumpPressPending = false;
                jumpBufferRemaining = 0;
                coyoteRemaining = 0;
                LogMissingConfigOnce();
                return;
            }

            missingConfigLogged = false;

            // 剧本状态下的强制待机：不接受输入，只受重力落到地面。
            if (state == State.Idle)
            {
                TickIdle(character);
                return;
            }

            // Grapple 状态由 GrappleHook 接管运动，本脚本不覆盖它的速度和位移。
            if (state != State.Normal)
            {
                jumpPressPending = false;
                jumpBufferRemaining = 0;
                coyoteRemaining = 0;
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            isGrounded = CheckGrounded(character);

            InputManager input = InputManager.Instance;
            float moveAxis = input.MoveAxis;

            // 松手继承的速度保留到落地为止。
            if (keepExitVelocity && isGrounded)
            {
                keepExitVelocity = false;
            }

            float maxSpeed = character.moveSpeed * (isGrounded ? 1f : character.airControlMultiplier);

            if (!keepExitVelocity)
            {
                float targetSpeed = moveAxis * maxSpeed;

                // 按加速度把横向速度推向输入方向的目标速度：
                // 同方向时加速到最大速度；反方向时先减速到 0，再反向加速到最大速度；无输入时减到 0。
                velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, character.moveAcceleration * deltaTime);
            }
            else if (moveAxis != 0f)
            {
                // 保留动量期间只补速度、不降速度：
                // 输入方向上的当前速度低于目标速度时才加速；已经达到或超过目标速度时保持不变。
                float inputSign = Mathf.Sign(moveAxis);
                float targetSpeed = moveAxis * maxSpeed;
                float speedAlongInput = velocity.x * inputSign;
                if (speedAlongInput < Mathf.Abs(targetSpeed))
                {
                    velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, character.moveAcceleration * deltaTime);
                }
            }

            if (moveAxis != 0f)
            {
                facingDirection = Mathf.Sign(moveAxis);
            }

            TickJump(character);

            velocity.y = Mathf.Max(velocity.y - character.gravity * deltaTime, -character.terminalVelocity);

            MoveResult result = KinematicBoxMover.Move(
                boxCollider, velocity * deltaTime, character.skinWidth, character.solidLayerMask);
            if (result.BlockedX)
            {
                velocity.x = 0f;
            }

            if (result.BlockedUp || result.BlockedDown)
            {
                velocity.y = 0f;
            }
        }

        /// <summary>
        /// 在 FixedUpdate 中处理土狼时间和跳跃预指令输入。
        /// 所有帧计数均以物理帧为单位。
        /// </summary>
        private void TickJump(CharacterConfig character)
        {
            // 站在地面时刷新土狼时间；离地后剩余的帧数在本次跳跃判定之后递减。
            if (isGrounded)
            {
                coyoteRemaining = Mathf.Max(0, character.coyoteFrames);
            }

            // 按下跳跃时写入预指令缓冲。按下当帧若无法跳跃，则之后 jumpBufferFrames 个物理帧内都保留。
            bool bufferedThisStep = false;
            if (jumpPressPending)
            {
                jumpPressPending = false;
                jumpBufferRemaining = Mathf.Max(0, character.jumpBufferFrames);
                bufferedThisStep = jumpBufferRemaining > 0;
            }

            bool canJump = isGrounded || coyoteRemaining > 0;
            if (jumpBufferRemaining > 0 && canJump)
            {
                velocity.y = Mathf.Sqrt(2f * character.gravity * character.jumpHeight);
                isGrounded = false;
                jumpBufferRemaining = 0;
                coyoteRemaining = 0;
                return;
            }

            // 无法起跳时才消耗帧数；刚写入缓冲的这一帧不递减，保证保留完整的 N 帧。
            if (!bufferedThisStep && jumpBufferRemaining > 0)
            {
                jumpBufferRemaining--;
            }

            if (!isGrounded && coyoteRemaining > 0)
            {
                coyoteRemaining--;
            }
        }

        /// <summary>
        /// 强制待机：横向速度立即归零，保留重力并做碰撞，直到落在地面。
        /// </summary>
        private void TickIdle(CharacterConfig character)
        {
            float deltaTime = Time.fixedDeltaTime;
            jumpPressPending = false;
            jumpBufferRemaining = 0;
            coyoteRemaining = 0;
            keepExitVelocity = false;

            isGrounded = CheckGrounded(character);
            velocity.x = 0f;
            velocity.y = Mathf.Max(velocity.y - character.gravity * deltaTime, -character.terminalVelocity);

            MoveResult result = KinematicBoxMover.Move(
                boxCollider, velocity * deltaTime, character.skinWidth, character.solidLayerMask);
            if (result.BlockedX)
            {
                velocity.x = 0f;
            }

            if (result.BlockedUp || result.BlockedDown)
            {
                velocity.y = 0f;
            }
        }

        /// <summary>
        /// 强制回到 Idle：断开钩锁、清空速度与所有跳跃缓冲。供总控在剧本状态使用。
        /// </summary>
        public void ForceIdle()
        {
            GrappleHook hook = GetComponent<GrappleHook>();
            if (hook != null)
            {
                hook.ForceIdle();
            }

            state = State.Idle;
            velocity = Vector2.zero;
            isGrounded = false;
            keepExitVelocity = false;
            jumpPressPending = false;
            jumpBufferRemaining = 0;
            coyoteRemaining = 0;
        }

        /// <summary>
        /// 从强制 Idle 恢复到正常可操作状态。
        /// </summary>
        public void ExitIdle()
        {
            if (state != State.Idle)
            {
                return;
            }

            state = State.Normal;
            velocity = Vector2.zero;
            keepExitVelocity = false;
            jumpPressPending = false;
            jumpBufferRemaining = 0;
            coyoteRemaining = 0;
        }

        /// <summary>
        /// 掉落死亡或复活：收起钩锁、清空速度与跳跃缓冲，并传送到指定位置。
        /// </summary>
        public void Respawn(Vector2 position)
        {
            GrappleHook hook = GetComponent<GrappleHook>();
            if (hook != null)
            {
                hook.ForceIdle();
            }

            if (state != State.Idle)
            {
                state = State.Normal;
            }

            velocity = Vector2.zero;
            isGrounded = false;
            keepExitVelocity = false;
            jumpPressPending = false;
            jumpBufferRemaining = 0;
            coyoteRemaining = 0;

            transform.position = new Vector3(position.x, position.y, transform.position.z);
            Physics2D.SyncTransforms();
        }

        /// <summary>
        /// 进入钩锁摆荡：之后由 GrappleHook 驱动位移，普通移动、跳跃和重力暂停。
        /// </summary>
        public void BeginGrapple()
        {
            state = State.Grapple;
            velocity = Vector2.zero;
            isGrounded = false;
            jumpPressPending = false;
            jumpBufferRemaining = 0;
            coyoteRemaining = 0;
        }

        /// <summary>
        /// 退出钩锁摆荡，以 exitVelocity 继续运动。
        /// 空中保留这份水平速度；按方向键时只补充到目标速度，不会把高于目标速度的动量降下来。
        /// </summary>
        public void EndGrapple(Vector2 exitVelocity)
        {
            state = State.Normal;
            velocity = exitVelocity;
            keepExitVelocity = true;
        }

        /// <summary>
        /// 取出并清除本帧锁存的跳跃按下事件。供钩锁在摆荡状态下响应跳跃使用。
        /// </summary>
        public bool TryConsumeJumpPress()
        {
            if (!jumpPressPending)
            {
                return false;
            }

            jumpPressPending = false;
            return true;
        }

        /// <summary>
        /// 钩锁状态下跳跃脱离：保留断钩瞬间的速度，仅修改竖直速度。
        /// 竖直速度低于跳跃初速度时直接设为跳跃初速度（如同一次普通跳跃）；
        /// 已达到或超过跳跃初速度时保持原样，仅断开钩锁。
        /// </summary>
        public void ApplyGrappleJump(Vector2 exitVelocity)
        {
            state = State.Normal;
            velocity = exitVelocity;
            keepExitVelocity = true;

            CharacterConfig character = config != null ? config.character : null;
            if (character != null)
            {
                float jumpSpeed = Mathf.Sqrt(2f * character.gravity * character.jumpHeight);
                if (velocity.y < jumpSpeed)
                {
                    velocity.y = jumpSpeed;
                }
            }

            jumpPressPending = false;
            jumpBufferRemaining = 0;
            coyoteRemaining = 0;
        }

        /// <summary>
        /// 让角色按 delta 移动并做碰撞求解，供钩锁摆荡等外部驱动使用。
        /// </summary>
        public MoveResult MoveAndCollide(Vector2 delta)
        {
            CharacterConfig character = config != null ? config.character : null;
            if (character == null)
            {
                return default;
            }

            return KinematicBoxMover.Move(
                boxCollider, delta, character.skinWidth, character.solidLayerMask);
        }

        /// <summary>
        /// 用碰撞盒下边向下探测地面。检测盒只在水平方向收缩，底边与碰撞盒底边对齐。
        /// </summary>
        private bool CheckGrounded(CharacterConfig character)
        {
            Bounds bounds = boxCollider.bounds;
            Vector2 probeSize = new Vector2(bounds.size.x - character.skinWidth * 2f, bounds.size.y);
            RaycastHit2D hit = Physics2D.BoxCast(
                bounds.center, probeSize, 0f, Vector2.down, character.groundCheckDistance, character.solidLayerMask);
            return hit.collider != null && velocity.y <= 0f;
        }

        private void ApplyColliderConfig()
        {
            CharacterConfig character = config != null ? config.character : null;
            if (character == null)
            {
                return;
            }

            bool changed = false;
            if (boxCollider.size != character.colliderSize)
            {
                boxCollider.size = character.colliderSize;
                changed = true;
            }

            if (boxCollider.offset != character.colliderOffset)
            {
                boxCollider.offset = character.colliderOffset;
                changed = true;
            }

            if (changed)
            {
                Physics2D.SyncTransforms();
            }
        }

        private void ApplyBodyArt()
        {
            if (bodyRenderer == null)
            {
                return;
            }

            CharacterArtConfig art = config != null ? config.characterArt : null;
            if (art != null && art.bodySprite != null)
            {
                if (bodyRenderer.sprite != art.bodySprite)
                {
                    bodyRenderer.sprite = art.bodySprite;
                }

                bodyRenderer.sortingOrder = art.bodySortingOrder;
            }
            else if (bodyRenderer.sprite == null)
            {
                if (fallbackSprite == null)
                {
                    fallbackSprite = CreatePlaceholderSprite();
                }

                bodyRenderer.sprite = fallbackSprite;
            }
        }

        /// <summary>
        /// 美术配置或图片为空时，生成一张与碰撞盒等大的白色占位图。
        /// </summary>
        private Sprite CreatePlaceholderSprite()
        {
            const float pixelsPerUnit = 32f;
            int width = Mathf.Max(1, Mathf.RoundToInt(boxCollider.size.x * pixelsPerUnit));
            int height = Mathf.Max(1, Mathf.RoundToInt(boxCollider.size.y * pixelsPerUnit));

            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            Texture2D texture = new Texture2D(width, height);
            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(
                texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        private void LogMissingConfigOnce()
        {
            if (missingConfigLogged)
            {
                return;
            }

            missingConfigLogged = true;
            Debug.LogError("[PlayerController] 缺少 GameConfig 或 CharacterConfig，角色运动已停用。", this);
        }

        private void OnDrawGizmosSelected()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box == null)
            {
                return;
            }

            Bounds bounds = box.bounds;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(bounds.center, bounds.size);

            CharacterConfig character = config != null ? config.character : null;
            if (character == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(
                bounds.center + Vector3.down * (character.groundCheckDistance * 0.5f),
                new Vector3(bounds.size.x, character.groundCheckDistance));
        }
    }
}
