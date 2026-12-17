using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 存档点与掉落死亡管理：记录最近激活的存档点（未激活过则使用角色初始位置），
    /// 角色碰撞盒中心低于 GameConfig.respawn.fallDeathY 时传回上一个存档点。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RespawnManager : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("根配置。死亡线取自 GameConfig.respawn。")]
        [SerializeField] private GameConfig config;

        [Header("引用")]
        [Tooltip("角色。为空时自动查找场景中的 PlayerController。")]
        [SerializeField] private PlayerController player;

        private Checkpoint[] checkpoints;
        private Checkpoint currentCheckpoint;
        private Vector2 initialRespawnPosition;
        private bool hasInitialPosition;
        private bool missingConfigLogged;

        public Checkpoint CurrentCheckpoint => currentCheckpoint;

        /// <summary>当前复活位置：最近激活的存档点，没有存档点时使用角色初始位置。</summary>
        public Vector2 CurrentRespawnPosition => currentCheckpoint != null
            ? currentCheckpoint.RespawnPosition
            : initialRespawnPosition;

        private void Awake()
        {
            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
            }

            checkpoints = FindObjectsOfType<Checkpoint>();

            if (player != null)
            {
                initialRespawnPosition = player.transform.position;
                hasInitialPosition = true;
            }
        }

        private void FixedUpdate()
        {
            RespawnConfig respawn = config != null ? config.respawn : null;
            if (respawn == null)
            {
                LogMissingConfigOnce();
                return;
            }

            missingConfigLogged = false;

            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
                if (player == null)
                {
                    return;
                }

                if (!hasInitialPosition)
                {
                    initialRespawnPosition = player.transform.position;
                    hasInitialPosition = true;
                }
            }

            Bounds playerBounds = player.Bounds;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                Checkpoint checkpoint = checkpoints[i];
                if (checkpoint == null || checkpoint == currentCheckpoint)
                {
                    continue;
                }

                if (checkpoint.Overlaps(playerBounds))
                {
                    ActivateCheckpoint(checkpoint);
                }
            }

            if (player.Center.y < respawn.fallDeathY)
            {
                player.Respawn(CurrentRespawnPosition);
            }
        }

        private void ActivateCheckpoint(Checkpoint checkpoint)
        {
            if (currentCheckpoint != null)
            {
                currentCheckpoint.SetActivated(false);
            }

            currentCheckpoint = checkpoint;
            currentCheckpoint.SetActivated(true);
        }

        private void LogMissingConfigOnce()
        {
            if (missingConfigLogged)
            {
                return;
            }

            missingConfigLogged = true;
            Debug.LogError("[RespawnManager] 缺少 GameConfig 或 RespawnConfig，存档点与掉落死亡已停用。", this);
        }
    }
}
