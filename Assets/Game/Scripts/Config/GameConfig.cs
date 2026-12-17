using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Platformer/Game Config", order = 0)]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("玩法配置")]
        [Tooltip("角色移动、重力、跳跃、碰撞参数。必填。")]
        public CharacterConfig character;

        [Tooltip("钩锁发射与摆荡参数。必填。")]
        public GrappleConfig grapple;

        [Tooltip("键位与瞄准配置。必填。")]
        public InputConfig input;

        [Header("镜头配置")]
        [Tooltip("摄像头跟随范围与默认剧本配置。")]
        public CameraConfig camera;

        [Header("存档与复活")]
        [Tooltip("掉落死亡阈值配置。")]
        public RespawnConfig respawn;

        [Header("美术配置")]
        [Tooltip("角色、钩头、绳索的美术引用。可为空，运行时使用占位图。")]
        public CharacterArtConfig characterArt;

        [Tooltip("地面与平台的美术引用。可为空，保留预制体原图。")]
        public EnvironmentArtConfig environmentArt;
    }
}
