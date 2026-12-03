using System.Collections.Generic;
using Raylib_cs;

namespace RmlUiSharp.Samples.RaylibSample
{
    /// <summary>
    /// Maps raylib-cs <see cref="KeyboardKey"/> values to RmlUi's
    /// Rml::Input::KeyIdentifier constants (core/Input.h), and raylib modifier
    /// state to Rml::Input::KeyModifier bit flags.
    ///
    /// NOTE: these constants mirror the upstream RmlUi header at the time this
    /// sample was written. If RmlUiWrapper is built against a different RmlUi
    /// version, double-check core/Input.h for KeyIdentifier/KeyModifier drift.
    /// Only a practical subset of keys is mapped here (PoC scope).
    /// </summary>
    public static class RmlKeyMap
    {
        // Rml::Input::KeyModifier bit flags.
        public const int KM_SHIFT = 1 << 0;
        public const int KM_CTRL = 1 << 1;
        public const int KM_ALT = 1 << 2;
        public const int KM_META = 1 << 3;
        public const int KM_CAPSLOCK = 1 << 4;
        public const int KM_NUMLOCK = 1 << 5;
        public const int KM_SCROLLLOCK = 1 << 6;

        public static int GetModifierState()
        {
            int mods = 0;
            if (Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift)) mods |= KM_SHIFT;
            if (Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl)) mods |= KM_CTRL;
            if (Raylib.IsKeyDown(KeyboardKey.LeftAlt) || Raylib.IsKeyDown(KeyboardKey.RightAlt)) mods |= KM_ALT;
            if (Raylib.IsKeyDown(KeyboardKey.LeftSuper) || Raylib.IsKeyDown(KeyboardKey.RightSuper)) mods |= KM_META;
            return mods;
        }

        // Rml::Input::KeyIdentifier constants (Windows-VK-derived, as RmlUi defines them).
        private const int KI_BACK = 0x08;
        private const int KI_TAB = 0x09;
        private const int KI_RETURN = 0x0D;
        private const int KI_ESCAPE = 0x1B;
        private const int KI_SPACE = 0x20;
        private const int KI_LEFT = 0x25;
        private const int KI_UP = 0x26;
        private const int KI_RIGHT = 0x27;
        private const int KI_DOWN = 0x28;
        private const int KI_DELETE = 0x2E;
        private const int KI_0 = 0x30; // KI_0..KI_9 follow ASCII '0'..'9'
        private const int KI_A = 0x41; // KI_A..KI_Z follow ASCII 'A'..'Z'

        private static readonly Dictionary<KeyboardKey, int> Map = BuildMap();

        private static Dictionary<KeyboardKey, int> BuildMap()
        {
            var map = new Dictionary<KeyboardKey, int>
            {
                [KeyboardKey.Backspace] = KI_BACK,
                [KeyboardKey.Tab] = KI_TAB,
                [KeyboardKey.Enter] = KI_RETURN,
                [KeyboardKey.KpEnter] = KI_RETURN,
                [KeyboardKey.Escape] = KI_ESCAPE,
                [KeyboardKey.Space] = KI_SPACE,
                [KeyboardKey.Left] = KI_LEFT,
                [KeyboardKey.Up] = KI_UP,
                [KeyboardKey.Right] = KI_RIGHT,
                [KeyboardKey.Down] = KI_DOWN,
                [KeyboardKey.Delete] = KI_DELETE,
            };

            for (int i = 0; i <= 9; i++)
                map[(KeyboardKey)((int)KeyboardKey.Zero + i)] = KI_0 + i;

            for (int i = 0; i < 26; i++)
                map[(KeyboardKey)((int)KeyboardKey.A + i)] = KI_A + i;

            return map;
        }

        public static int ToRmlKeyIdentifier(KeyboardKey key) =>
            Map.TryGetValue(key, out var id) ? id : 0; // 0 == KI_UNKNOWN
    }
}
