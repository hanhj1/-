using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "RespawnConfig", menuName = "Platformer/Respawn Config", order = 8)]
    public sealed class RespawnConfig : ScriptableObject
    {
        [Header("掉落死亡")]
        [Tooltip("角色碰撞盒中心低于该 Y 坐标时判定死亡，并回到上一个存档点。")]
        public float fallDeathY = -10f;
    }
}
