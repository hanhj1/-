using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "GrappleConfig", menuName = "Platformer/Grapple Config", order = 2)]
    public sealed class GrappleConfig : ScriptableObject
    {
        [Header("发射")]
        [Tooltip("钩锁最大长度。")]
        public float maxRange = 8f;

        [Tooltip("钩头伸出速度（米/秒）。")]
        public float extendSpeed = 30f;

        [Tooltip("钩头命中检测半径。")]
        public float hookRadius = 0.08f;

        [Tooltip("可被钩锁吸附的图层。请在 Inspector 中指定 Ground；Editor 工具生成时会自动设置。")]
        public LayerMask grappleLayerMask;

        [Tooltip("小于该距离时不吸附，避免角色贴墙原地转圈。")]
        public float minRopeLength = 0.5f;

        [Header("摆荡")]
        [Tooltip("摆荡切向速度上限，防止持续输入无限加速。")]
        public float maxSwingSpeed = 40f;

        [Tooltip("松手时切向速度的继承倍率。")]
        public float releaseVelocityMultiplier = 1f;

        [Tooltip("吸附瞬间把角色当前速度投影到切向的比例。")]
        public float initialTangentialTransfer = 1f;

        [Header("摆荡能量转换")]
        [Tooltip("不按方向键时，高度势能转化为速度的转换率（其余部分自动损耗）。")]
        public float idleConversion = 0.8f;

        [Tooltip("在抓钩点下方按住与运动同方向时，高度势能转化为速度的转换率。")]
        public float assistConversion = 1.5f;

        [Tooltip("在抓钩点下方按住与运动反方向时的转换率（无输入转换率 0.8 再乘 0.8）。")]
        public float reverseConversion = 0.64f;

        [Tooltip("速度势能转化为高度势能时的转换率（不损失）。")]
        public float ascendConversion = 1f;

        [Tooltip("没有高度和速度时，按方向键获得的速度能达到的高度，占当前绳长的比例。")]
        public float seedHeightRatio = 0.1f;

        [Tooltip("判定“没有高度”的阈值，占当前绳长的比例。")]
        public float restHeightThreshold = 0.01f;

        [Tooltip("判定“没有速度”的阈值（米/秒）。")]
        public float restSpeedThreshold = 0.1f;
    }
}
