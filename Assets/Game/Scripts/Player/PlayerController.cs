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
        private bool jumpQueued;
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

            if (InputManager.Instance.JumpPressed)
            {
                jumpQueued = true;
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
                jumpQueued = false;
                LogMissingConfigOnce();
                return;
            }

            missingConfigLogged = false;

            // Grapple 状态由 GrappleHook 接管运动，本脚本不覆盖它的速度和位移。
            if (state != State.Normal)
            {
                jumpQueued = false;
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            isGrounded = CheckGrounded(character);

            InputManager input = InputManager.Instance;
            float moveAxis = input.MoveAxis;

            // 松手继承的速度保留到落地或按下方向键为止。
            if (keepExitVelocity && (isGrounded || moveAxis != 0f))
            {
                keepExitVelocity = false;
            }

            if (!keepExitVelocity)
            {
                float speedMultiplier = isGrounded ? 1f : character.airControlMultiplier;
                velocity.x = moveAxis * character.moveSpeed * speedMultiplier;
            }

            if (moveAxis != 0f)
            {
                facingDirection = Mathf.Sign(moveAxis);
            }

            if (jumpQueued && isGrounded)
            {
                velocity.y = Mathf.Sqrt(2f * character.gravity * character.jumpHeight);
                isGrounded = false;
            }

            // 空中按下的跳跃直接丢弃，不做缓存。
            jumpQueued = false;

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
        /// 进入钩锁摆荡：之后由 GrappleHook 驱动位移，普通移动、跳跃和重力暂停。
        /// </summary>
        public void BeginGrapple()
        {
            state = State.Grapple;
            velocity = Vector2.zero;
            isGrounded = false;
        }

        /// <summary>
        /// 退出钩锁摆荡，以 exitVelocity 继续运动。
        /// 空中不按方向键时保留这份水平速度，否则水平速度会立刻被普通移动覆盖。
        /// </summary>
        public void EndGrapple(Vector2 exitVelocity)
        {
            state = State.Normal;
            velocity = exitVelocity;
            keepExitVelocity = true;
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
