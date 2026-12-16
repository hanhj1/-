using HookPlatformer.Config;
using UnityEngine;

namespace HookPlatformer
{
    /// <summary>
    /// 开发期调试面板：显示角色状态、速度、钩锁状态，以及摆荡的高度值和速度值。
    /// 由 CharacterConfig.showDebugHud 控制开关，不属于正式 UI。
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(GrappleHook))]
    [DisallowMultipleComponent]
    public sealed class PlayerDebugHUD : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("根配置。显示开关取自 GameConfig.character.showDebugHud。")]
        [SerializeField] private GameConfig config;

        private PlayerController player;
        private GrappleHook hook;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            hook = GetComponent<GrappleHook>();
        }

        private void OnGUI()
        {
            CharacterConfig character = config != null ? config.character : null;
            if (character == null || !character.showDebugHud)
            {
                return;
            }

            string swingInfo = "- (idle)";
            if (hook.CurrentState == HookState.Attached)
            {
                swingInfo =
                    $"Rope Length: {hook.RopeLength:F2}\n" +
                    $"Theta: {hook.Theta * Mathf.Rad2Deg:F0} deg\n" +
                    $"Height Value: {hook.HeightValue:F2}\n" +
                    $"Speed Value: {hook.SpeedValue:F2}";
            }
            else if (hook.CurrentState == HookState.Flying)
            {
                swingInfo = "- (flying)";
            }

            string text =
                $"State: {player.CurrentState}\n" +
                $"Grounded: {player.IsGrounded}\n" +
                $"Velocity: ({player.Velocity.x:F2}, {player.Velocity.y:F2})\n" +
                $"Hook: {hook.CurrentState}\n" +
                swingInfo;

            GUI.Label(new Rect(10f, 10f, 360f, 150f), text, GUI.skin.box);
        }
    }
}
