using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 全局输入单例：读取键鼠并合并 UI / 触屏虚拟输入。
    /// 业务脚本只读取这里提供的输入快照，不直接调用 UnityEngine.Input。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class InputManager : MonoBehaviour
    {
        private static InputManager instance;

        [Header("配置")]
        [Tooltip("由 PlayerController 在 Awake 中绑定；也可在场景中手动指定。")]
        [SerializeField] private GameConfig config;

        private float virtualMoveAxis;
        private Vector2 virtualMoveVector;

        private bool virtualJumpHeld;
        private bool virtualJumpPressedLatch;
        private bool virtualJumpReleasedLatch;

        private bool virtualHookHeld;
        private bool virtualHookPressedLatch;
        private bool virtualHookReleasedLatch;

        private bool missingConfigLogged;

        /// <summary>
        /// 场景中不存在时自动创建；非运行模式下不会创建。
        /// </summary>
        public static InputManager Instance
        {
            get
            {
                if (instance != null)
                {
                    return instance;
                }

                instance = FindObjectOfType<InputManager>();
                if (instance != null || !Application.isPlaying)
                {
                    return instance;
                }

                GameObject go = new GameObject("InputManager (Auto)");
                instance = go.AddComponent<InputManager>();
                return instance;
            }
        }

        public float MoveAxis { get; private set; }
        public Vector2 MoveVector { get; private set; }

        /// <summary>是否接收玩法输入。总控在剧本状态下会关闭它。</summary>
        public bool GameplayInputEnabled { get; private set; } = true;

        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpReleased { get; private set; }

        public bool HookPressed { get; private set; }
        public bool HookHeld { get; private set; }
        public bool HookReleased { get; private set; }

        public Vector2 PointerWorldPosition { get; private set; }
        public bool HasPointer { get; private set; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                enabled = false;
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        /// <summary>
        /// 场景中没有手动指定配置时，由角色在 Awake 中绑定。
        /// 已有配置不会被覆盖。
        /// </summary>
        public void BindConfig(GameConfig gameConfig)
        {
            if (gameConfig == null || config != null)
            {
                return;
            }

            config = gameConfig;
            missingConfigLogged = false;
        }

        private void Update()
        {
            if (!GameplayInputEnabled)
            {
                ClearFrameState();
                ClearVirtualEdgeLatches();
                ClearVirtualHeldState();
                return;
            }

            if (config == null || config.input == null)
            {
                ClearFrameState();
                ClearVirtualEdgeLatches();
                LogMissingConfigOnce();
                return;
            }

            missingConfigLogged = false;
            InputConfig input = config.input;

            bool left = IsHeld(input.moveLeft);
            bool right = IsHeld(input.moveRight);
            bool up = IsHeld(input.moveUp);
            bool down = IsHeld(input.moveDown);

            float horizontal = Mathf.Clamp(
                (right ? 1f : 0f) - (left ? 1f : 0f) + virtualMoveAxis + virtualMoveVector.x,
                -1f,
                1f);
            float vertical = Mathf.Clamp(
                (up ? 1f : 0f) - (down ? 1f : 0f) + virtualMoveVector.y,
                -1f,
                1f);

            MoveAxis = horizontal;
            // 保留四方向原始值，不做对角线归一化；平台移动逻辑只使用 MoveAxis。
            MoveVector = new Vector2(horizontal, vertical);

            JumpHeld = IsHeld(input.jump) || virtualJumpHeld;
            JumpPressed = IsPressed(input.jump) || virtualJumpPressedLatch;
            JumpReleased = IsReleased(input.jump) || virtualJumpReleasedLatch;

            HookHeld = IsHeld(input.hook) || virtualHookHeld;
            HookPressed = IsPressed(input.hook) || virtualHookPressedLatch;
            HookReleased = IsReleased(input.hook) || virtualHookReleasedLatch;

            UpdatePointer(input);
            ClearVirtualEdgeLatches();
        }

        // 触屏 / UI 层调用以下方法注入虚拟输入。

        /// <summary>
        /// 开启或关闭玩法输入。关闭后键盘、鼠标与虚拟输入全部不生效。
        /// </summary>
        public void SetGameplayInputEnabled(bool enabled)
        {
            if (GameplayInputEnabled == enabled)
            {
                return;
            }

            GameplayInputEnabled = enabled;
            if (!enabled)
            {
                ClearFrameState();
                ClearVirtualEdgeLatches();
                ClearVirtualHeldState();
            }
        }

        public void SetVirtualMoveAxis(float axis)
        {
            virtualMoveAxis = Mathf.Clamp(axis, -1f, 1f);
        }

        public void SetVirtualMoveVector(Vector2 vector)
        {
            virtualMoveVector = Vector2.ClampMagnitude(vector, 1f);
        }

        public void PressJump()
        {
            virtualJumpHeld = true;
            virtualJumpPressedLatch = true;
        }

        public void ReleaseJump()
        {
            virtualJumpHeld = false;
            virtualJumpReleasedLatch = true;
        }

        public void PressHook()
        {
            virtualHookHeld = true;
            virtualHookPressedLatch = true;
        }

        public void ReleaseHook()
        {
            virtualHookHeld = false;
            virtualHookReleasedLatch = true;
        }

        private void UpdatePointer(InputConfig input)
        {
            HasPointer = false;
            PointerWorldPosition = Vector2.zero;

            if (!input.aimWithMouse || !Input.mousePresent)
            {
                return;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }

            Vector3 screenPosition = Input.mousePosition;
            float depth = Mathf.Abs(mainCamera.transform.position.z);
            Vector3 world = mainCamera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, depth));

            PointerWorldPosition = new Vector2(world.x, world.y);
            HasPointer = true;
        }

        private void ClearFrameState()
        {
            MoveAxis = 0f;
            MoveVector = Vector2.zero;

            JumpPressed = false;
            JumpHeld = false;
            JumpReleased = false;

            HookPressed = false;
            HookHeld = false;
            HookReleased = false;

            PointerWorldPosition = Vector2.zero;
            HasPointer = false;
        }

        private void ClearVirtualEdgeLatches()
        {
            virtualJumpPressedLatch = false;
            virtualJumpReleasedLatch = false;
            virtualHookPressedLatch = false;
            virtualHookReleasedLatch = false;
        }

        private void ClearVirtualHeldState()
        {
            virtualMoveAxis = 0f;
            virtualMoveVector = Vector2.zero;
            virtualJumpHeld = false;
            virtualHookHeld = false;
        }

        private void LogMissingConfigOnce()
        {
            if (missingConfigLogged)
            {
                return;
            }

            missingConfigLogged = true;
            Debug.LogError("[InputManager] 缺少 GameConfig 或 InputConfig，输入已停用。请检查配置资产并在场景或 PlayerController 上绑定。");
        }

        private static bool IsHeld(KeyCode key)
        {
            if (key == KeyCode.None)
            {
                return false;
            }

            if (IsMouseKey(key))
            {
                return Input.GetMouseButton((int)key - (int)KeyCode.Mouse0);
            }

            return Input.GetKey(key);
        }

        private static bool IsPressed(KeyCode key)
        {
            if (key == KeyCode.None)
            {
                return false;
            }

            if (IsMouseKey(key))
            {
                return Input.GetMouseButtonDown((int)key - (int)KeyCode.Mouse0);
            }

            return Input.GetKeyDown(key);
        }

        private static bool IsReleased(KeyCode key)
        {
            if (key == KeyCode.None)
            {
                return false;
            }

            if (IsMouseKey(key))
            {
                return Input.GetMouseButtonUp((int)key - (int)KeyCode.Mouse0);
            }

            return Input.GetKeyUp(key);
        }

        private static bool IsMouseKey(KeyCode key)
        {
            int value = (int)key;
            return value >= (int)KeyCode.Mouse0 && value <= (int)KeyCode.Mouse6;
        }
    }
}
