using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    public enum GameState
    {
        Play,
        Script
    }

    /// <summary>
    /// 总控：管理游玩状态与剧本状态。
    /// 剧本状态下摄像头播放剧本，角色屏蔽全部输入并强制回到 Idle；
    /// 剧本结束后恢复游玩状态与输入。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }

        [Header("配置")]
        [Tooltip("根配置。默认剧本取自 GameConfig.camera.defaultScript。")]
        [SerializeField] private GameConfig config;

        [Header("引用")]
        [SerializeField] private PlayerController player;
        [SerializeField] private CameraController cameraController;

        public GameState CurrentState { get; private set; } = GameState.Play;

        public bool IsPlayState => CurrentState == GameState.Play;

        public bool IsScriptState => CurrentState == GameState.Script;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameFlowController] 场景中存在多个总控，已禁用多余实例。", this);
                enabled = false;
                return;
            }

            Instance = this;

            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
            }

            if (cameraController == null)
            {
                cameraController = FindObjectOfType<CameraController>();
            }

            if (cameraController != null && config != null)
            {
                cameraController.BindConfig(config);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            EnterPlayState();
        }

        /// <summary>
        /// 进入游玩状态：恢复角色输入，摄像头回到跟随。
        /// </summary>
        public void EnterPlayState()
        {
            CurrentState = GameState.Play;

            InputManager inputManager = InputManager.Instance;
            if (inputManager != null)
            {
                inputManager.SetGameplayInputEnabled(true);
            }

            if (player != null)
            {
                player.ExitIdle();
            }

            if (cameraController != null)
            {
                cameraController.EnterFollow();
            }
        }

        /// <summary>
        /// 使用默认剧本进入剧本状态。
        /// </summary>
        public void EnterScriptState()
        {
            EnterScriptState(null);
        }

        /// <summary>
        /// 进入剧本状态：摄像头播放指定剧本（为空时使用默认剧本），
        /// 角色停止接收全部输入并强制回到 Idle。
        /// </summary>
        public void EnterScriptState(CameraScriptConfig script)
        {
            CameraScriptConfig scriptToPlay = script;
            if (scriptToPlay == null && config != null && config.camera != null)
            {
                scriptToPlay = config.camera.defaultScript;
            }

            if (cameraController == null || !cameraController.HasConfig)
            {
                Debug.LogWarning("[GameFlowController] 缺少摄像头控制器或镜头配置，无法进入剧本状态。", this);
                return;
            }

            if (scriptToPlay == null || scriptToPlay.steps == null || scriptToPlay.steps.Length == 0)
            {
                Debug.LogWarning("[GameFlowController] 摄像头剧本为空，无法进入剧本状态。", this);
                return;
            }

            CurrentState = GameState.Script;

            InputManager inputManager = InputManager.Instance;
            if (inputManager != null)
            {
                inputManager.SetGameplayInputEnabled(false);
            }

            if (player != null)
            {
                player.ForceIdle();
            }

            cameraController.PlayScript(scriptToPlay, HandleScriptFinished);
        }

        private void HandleScriptFinished()
        {
            if (CurrentState == GameState.Script)
            {
                EnterPlayState();
            }
        }
    }
}
