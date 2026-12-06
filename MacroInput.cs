namespace Thor404Controller
{
    internal enum MacroInputKindEnum
    {
        Delay,
        KeyOrMouse,
        Wheel,
    }

    // represents an entry for the insert step dropdown in the macros tab
    internal sealed record MacroInput(string Name, MacroInputKindEnum Kind, Func<bool, MacroAction>? Create = null)
    {
        private static readonly List<(string Name, byte Usage)> KeyList = new();

        public static readonly IReadOnlyList<MacroInput> All = BuildAll();

        // the keyboard keys of the list above with their hid usage ids
        public static IReadOnlyList<(string Name, byte Usage)> KeyUsages => KeyList;

        public static string ToString(MacroAction action)
        {
            uint kind = (action.Value >> 28) & 0x7;

            if (kind == 5)
            {
                return $"Delay {action.Value & 0x0FFFFFFF}ms";
            }

            foreach (MacroInput input in All)
            {
                if (input.Create == null)
                {
                    continue;
                }

                if (input.Kind == MacroInputKindEnum.Wheel && input.Create(false) == action)
                {
                    return input.Name;
                }

                if (input.Kind == MacroInputKindEnum.KeyOrMouse)
                {
                    if (input.Create(true) == action)
                    {
                        return input.Name + " Down";
                    }

                    if (input.Create(false) == action)
                    {
                        return input.Name + " Up";
                    }
                }
            }

            return $"Unknown (0x{action.Value:x8})";
        }

        private static List<MacroInput> BuildAll()
        {
            var inputs = new List<MacroInput> { new("Delay", MacroInputKindEnum.Delay) };

            void Button(string name, MacroAction.MouseButtonEnum button) => inputs.Add(new(name, MacroInputKindEnum.KeyOrMouse, pressed => MacroAction.Mouse(button, pressed)));

            void Wheel(string name, MacroAction.WheelEnum direction) => inputs.Add(new(name, MacroInputKindEnum.Wheel, _ => MacroAction.Wheel(direction)));

            void Key(string name, int usage)
            {
                KeyList.Add((name, (byte)usage));
                inputs.Add(new(name, MacroInputKindEnum.KeyOrMouse, pressed => MacroAction.Key((byte)usage, pressed)));
            }

            // consecutive hid usage ids
            void Keys(int firstUsage, params string[] names)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    Key(names[i], firstUsage + i);
                }
            }

            Button("Left Button", MacroAction.MouseButtonEnum.Left);
            Button("Right Button", MacroAction.MouseButtonEnum.Right);
            Button("Middle Button", MacroAction.MouseButtonEnum.Middle);
            Button("Mouse Key 4", MacroAction.MouseButtonEnum.Key4);
            Button("Mouse Key 5", MacroAction.MouseButtonEnum.Key5);
            Wheel("Scroll Wheel Up", MacroAction.WheelEnum.Up);
            Wheel("Scroll Wheel Down", MacroAction.WheelEnum.Down);

            // the alphabet
            for (int i = 0; i < 26; i++)
            {
                Key(((char)('A' + i)).ToString(), 0x04 + i);
            }

            Keys(0x1E, "1", "2", "3", "4", "5", "6", "7", "8", "9", "0");
            Keys(0x28, "Enter", "Escape", "Backspace", "Tab", "Space", "-", "=", "[", "]", "\\");
            Keys(0x33, ";", "'", "`", ",", ".", "/", "Caps Lock");
            Keys(0x3A, "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12");
            Keys(0x46, "Print Screen", "Scroll Lock", "Pause", "Insert", "Home", "Page Up", "Delete", "End", "Page Down");
            Keys(0x4F, "Right Arrow", "Left Arrow", "Down Arrow", "Up Arrow");
            Key("Menu", 0x65);
            Keys(0xE0, "Left Ctrl", "Left Shift", "Left Alt", "Left Win", "Right Ctrl", "Right Shift", "Right Alt", "Right Win");

            return inputs;
        }
    }
}
