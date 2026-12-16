using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "InputConfig", menuName = "Platformer/Input Config", order = 3)]
    public sealed class InputConfig : ScriptableObject
    {
        [Header("移动")]
        [Tooltip("左移按键。")]
        public KeyCode moveLeft = KeyCode.A;

        [Tooltip("右移按键。")]
        public KeyCode moveRight = KeyCode.D;

        [Tooltip("上方向按键。MVP 中保留为四方向输入，不参与平台移动。")]
        public KeyCode moveUp = KeyCode.W;

        [Tooltip("下方向按键。MVP 中保留为四方向输入，不参与平台移动。")]
        public KeyCode moveDown = KeyCode.S;

        [Header("动作")]
        [Tooltip("跳跃按键。")]
        public KeyCode jump = KeyCode.Space;

        [Tooltip("钩锁按键。默认鼠标左键，支持按下、长按、松开。")]
        public KeyCode hook = KeyCode.Mouse0;

        [Header("瞄准")]
        [Tooltip("开启时用鼠标世界坐标决定钩锁方向；关闭时使用角色面朝方向。")]
        public bool aimWithMouse = true;
    }
}
