using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "CameraConfig", menuName = "Platformer/Camera Config", order = 6)]
    public sealed class CameraConfig : ScriptableObject
    {
        [Header("跟随")]
        [Tooltip("摄像头相对角色的偏移，z 建议保持 -10。")]
        public Vector3 followOffset = new Vector3(0f, 0f, -10f);

        [Tooltip("摄像头位置的允许范围（x/y）。摄像头中心不会超出该矩形。")]
        public Rect bounds = new Rect(-14f, -6f, 28f, 12f);

        [Header("剧本")]
        [Tooltip("默认的摄像头剧本。总控进入剧本状态且未指定剧本时使用。")]
        public CameraScriptConfig defaultScript;
    }
}
