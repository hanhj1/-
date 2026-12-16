using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "CharacterConfig", menuName = "Platformer/Character Config", order = 1)]
    public sealed class CharacterConfig : ScriptableObject
    {
        [Header("移动")]
        [Tooltip("水平移动速度。无加速过程，有输入时直接达到该速度。")]
        public float moveSpeed = 8f;

        [Tooltip("空中水平移动速度倍率。1 表示与地面相同。")]
        public float airControlMultiplier = 1f;

        [Header("重力与跳跃")]
        [Tooltip("自定义重力加速度（米/秒²）。角色不依赖 Rigidbody2D。")]
        public float gravity = 30f;

        [Tooltip("最大下落速度。")]
        public float terminalVelocity = 25f;

        [Tooltip("跳跃目标高度，运行时换算为起跳初速度。")]
        public float jumpHeight = 2.5f;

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
