using HarmonyLib;
using SteamShelf.UI;

namespace ModsPanel
{
    // BOXROOM's toolbar polls Keyboard.current even outside the Player input
    // map. Gate only the shortcut polling; keep UI navigation and text input.
    [HarmonyPatch(typeof(UIToolbar), nameof(UIToolbar.OnUpdate))]
    internal static class ToolbarModalGuard
    {
        private static bool Prefix() => !ModMenuRuntime.HasOpenMenu;
    }
}