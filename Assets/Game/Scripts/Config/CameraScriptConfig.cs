using System;
using UnityEngine;

namespace HookPlatformer.Config
{
    [CreateAssetMenu(fileName = "CameraScriptConfig", menuName = "Platformer/Camera Script Config", order = 7)]
    public sealed class CameraScriptConfig : ScriptableObject
    {
        [Serializable]
        public struct Step
        {
            [Tooltip("摄像头目标位置（x/y）。")]
            public Vector2 position;

            [Tooltip("从当前位置移动到目标位置所需的时间（秒）。0 表示瞬间到达。")]
            public float moveDuration;

            [Tooltip("到达目标位置后等待的时间（秒）。")]
            public float holdDuration;
        }

        [Tooltip("按顺序执行的镜头步骤。全部完成后摄像头回到跟随状态。")]
        public Step[] steps = new Step[0];
    }
}
