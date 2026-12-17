using System;
using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    public enum CameraMode
    {
        Follow,
        Script
    }

    /// <summary>
    /// 摄像头控制：跟随状态下尽量让角色居中，并限制在镜头范围内；
    /// 剧本状态下按配置的步骤移动到指定点位，等待后继续下一步，全部完成后回到跟随。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class CameraController : MonoBehaviour
    {
        private enum ScriptPhase
        {
            Moving,
            Holding
        }

        [Header("配置")]
        [Tooltip("根配置。镜头参数取自 GameConfig.camera。")]
        [SerializeField] private GameConfig config;

        [Header("引用")]
        [Tooltip("跟随目标。为空时自动查找场景中的 PlayerController。")]
        [SerializeField] private Transform followTarget;

        private CameraMode mode = CameraMode.Follow;
        private CameraScriptConfig activeScript;
        private Action onScriptFinished;
        private int stepIndex;
        private ScriptPhase phase;
        private float timer;
        private Vector3 moveStart;
        private Vector2 moveTarget;
        private bool missingConfigLogged;

        public CameraMode CurrentMode => mode;

        public bool IsFollowing => mode == CameraMode.Follow;

        public bool IsPlayingScript => mode == CameraMode.Script;

        public bool HasConfig => config != null && config.camera != null;

        private void Awake()
        {
            if (followTarget == null)
            {
                PlayerController player = FindObjectOfType<PlayerController>();
                if (player != null)
                {
                    followTarget = player.transform;
                }
            }
        }

        /// <summary>
        /// 场景中没有手动指定配置时，由总控在 Awake 中绑定。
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

        /// <summary>
        /// 切换到跟随状态。若正在播放剧本，会直接取消且不触发完成回调。
        /// </summary>
        public void EnterFollow()
        {
            mode = CameraMode.Follow;
            activeScript = null;
            onScriptFinished = null;
            stepIndex = 0;
            timer = 0f;
        }

        /// <summary>
        /// 进入剧本状态。剧本为空或没有步骤时立即回到跟随并触发回调。
        /// </summary>
        public void PlayScript(CameraScriptConfig script, Action onComplete = null)
        {
            activeScript = script;
            onScriptFinished = onComplete;

            if (script == null || script.steps == null || script.steps.Length == 0)
            {
                FinishScript();
                return;
            }

            mode = CameraMode.Script;
            stepIndex = 0;
            BeginStep();
        }

        private void LateUpdate()
        {
            CameraConfig cameraConfig = config != null ? config.camera : null;
            if (cameraConfig == null)
            {
                LogMissingConfigOnce();
                return;
            }

            if (mode == CameraMode.Follow)
            {
                UpdateFollow(cameraConfig);
                return;
            }

            UpdateScript();
        }

        private void UpdateFollow(CameraConfig cameraConfig)
        {
            if (followTarget == null)
            {
                PlayerController player = FindObjectOfType<PlayerController>();
                if (player == null)
                {
                    return;
                }

                followTarget = player.transform;
            }

            Vector3 target = followTarget.position + cameraConfig.followOffset;
            target = ClampToBounds(target, cameraConfig);
            transform.position = target;
        }

        private void BeginStep()
        {
            CameraScriptConfig.Step step = activeScript.steps[stepIndex];
            moveStart = transform.position;
            moveTarget = step.position;
            timer = 0f;
            phase = ScriptPhase.Moving;

            if (step.moveDuration <= 0f)
            {
                transform.position = BuildScriptPosition(moveTarget);
                phase = ScriptPhase.Holding;
            }
        }

        private void UpdateScript()
        {
            if (activeScript == null)
            {
                FinishScript();
                return;
            }

            CameraScriptConfig.Step step = activeScript.steps[stepIndex];

            if (phase == ScriptPhase.Moving)
            {
                timer += Time.deltaTime;
                float t = step.moveDuration <= 0f ? 1f : Mathf.Clamp01(timer / step.moveDuration);
                Vector3 targetPosition = BuildScriptPosition(moveTarget);
                transform.position = Vector3.Lerp(moveStart, targetPosition, t);

                if (t >= 1f)
                {
                    transform.position = targetPosition;
                    phase = ScriptPhase.Holding;
                    timer = 0f;
                }

                return;
            }

            timer += Time.deltaTime;
            if (timer < step.holdDuration)
            {
                return;
            }

            stepIndex++;
            if (stepIndex >= activeScript.steps.Length)
            {
                FinishScript();
            }
            else
            {
                BeginStep();
            }
        }

        private Vector3 BuildScriptPosition(Vector2 position)
        {
            CameraConfig cameraConfig = config != null ? config.camera : null;
            float z = cameraConfig != null ? cameraConfig.followOffset.z : transform.position.z;
            Vector3 result = new Vector3(position.x, position.y, z);
            if (cameraConfig != null)
            {
                result = ClampToBounds(result, cameraConfig);
            }

            return result;
        }

        private static Vector3 ClampToBounds(Vector3 position, CameraConfig cameraConfig)
        {
            position.x = Mathf.Clamp(position.x, cameraConfig.minX, cameraConfig.maxX);
            position.y = Mathf.Clamp(position.y, cameraConfig.minY, cameraConfig.maxY);
            return position;
        }

        private void FinishScript()
        {
            mode = CameraMode.Follow;
            activeScript = null;
            stepIndex = 0;
            timer = 0f;

            Action callback = onScriptFinished;
            onScriptFinished = null;

            CameraConfig cameraConfig = config != null ? config.camera : null;
            if (cameraConfig != null)
            {
                UpdateFollow(cameraConfig);
            }

            if (callback != null)
            {
                callback();
            }
        }

        private void LogMissingConfigOnce()
        {
            if (missingConfigLogged)
            {
                return;
            }

            missingConfigLogged = true;
            Debug.LogError("[CameraController] 缺少 GameConfig 或 CameraConfig，摄像头控制已停用。", this);
        }
    }
}
