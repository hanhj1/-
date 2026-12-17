using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "CharacterConfig", menuName = "Platformer/Character Config", order = 1)]
    public sealed class CharacterConfig : ScriptableObject
    {
        [Header("移动")]
        [Tooltip("水平移动的最大速度。")]
        public float moveSpeed = 8f;

        [Tooltip("水平移动加速度（米/秒²）。默认 200：在固定物理步长 0.02 秒下，2 个物理帧可加速到默认最大速度 8。")]
        public float moveAcceleration = 200f;

        [Tooltip("空中水平移动最大速度倍率。1 表示与地面相同。")]
        public float airControlMultiplier = 1f;

        [Header("重力与跳跃")]
        [Tooltip("自定义重力加速度（米/秒²）。角色不依赖 Rigidbody2D。")]
        public float gravity = 30f;

        [Tooltip("最大下落速度。")]
        public float terminalVelocity = 25f;

        [Tooltip("跳跃目标高度，运行时换算为起跳初速度。")]
        public float jumpHeight = 2.5f;

        [Header("跳跃手感")]
        [Tooltip("预指令输入：按下跳跃但当前无法跳跃时，指令保留的物理帧数。之后的这些帧内若可跳跃则立即起跳。0 表示关闭。")]
        public int jumpBufferFrames = 2;

        [Tooltip("土狼时间：离开可跳跃状态后，仍允许跳跃的物理帧数。0 表示关闭。")]
        public int coyoteFrames = 1;

        [Header("地面与碰撞")]
        [Tooltip("从碰撞盒下边向下检测地面的距离。")]
        public float groundCheckDistance = 0.08f;

        [Tooltip("碰撞求解保留的皮肤厚度，防止角色嵌入碰撞体。")]
        public float skinWidth = 0.02f;

        [Tooltip("可碰撞 / 可站立的图层。请在 Inspector 中指定 Ground；Editor 工具生成时会自动设置。")]
        public LayerMask solidLayerMask;

        [Tooltip("运行时应用到 BoxCollider2D 的尺寸。")]
        public Vector2 colliderSize = new Vector2(0.8f, 1.6f);

        [Tooltip("运行时应用到 BoxCollider2D 的偏移。")]
        public Vector2 colliderOffset = Vector2.zero;

        [Header("调试")]
        [Tooltip("是否显示运行时调试 HUD。")]
        public bool showDebugHud;
    }
}
