namespace Thor404Controller
{
    // represents a keybind. a key that isn't in the table is just zeroes
    internal sealed record Keybind
    {
        private enum Kind : byte
        {
            Mouse = 0x01,
            Keyboard = 0x02,
            Multimedia = 0x03,
            Special = 0x05,
            Macro = 0x06,
            Combo = 0x07,
        }

        private const byte MOUSE_BUTTON = 0x01;
        private const byte MOUSE_WHEEL = 0x03;
        private const byte SPECIAL_RUN_PROGRAM = 0x02; // not supported: read "What the device doesn't store onboard" in "Device Info" of https://github.com/rrivvi/thor-404-controller/tree/resources
        private const byte SPECIAL_OFF = 0x03;

        public const int MAX_COMBO_KEYS = 3; // its the limit set by the official software and might be fixed size
        public const int MAX_MACRO_REPEATS = 255;

        private readonly byte _kind, _a, _b, _c;

        private Keybind(Kind kind, byte a = 0, byte b = 0, byte c = 0)
        {
            _kind = (byte)kind;
            _a = a;
            _b = b;
            _c = c;
        }

        public byte[] ToBytes() => [_kind, _a, _b, _c];

        internal static Keybind FromBytes(byte[] bytes)
        {
            if (bytes.Length != 4)
            {
                throw new InvalidDataException("A saved keybind must contain exactly four bytes.");
            }

            return new Keybind((Kind)bytes[0], bytes[1], bytes[2], bytes[3]);
        }

        public override string ToString() => $"{(Kind)_kind} {_a:x2} {_b:x2} {_c:x2}";

        // rebinds to another key. f.e: A is 0x04. same values as `MacroAction.Key`
        public static Keybind Keyboard(byte usage, ModifierFlags modifiers = ModifierFlags.None)
        {
            // a modifier key is its bit in the modifier byte
            if (usage is >= 0xE0 and <= 0xE7)
            {
                modifiers |= (ModifierFlags)(1 << (usage - 0xE0));
                usage = 0;
            }

            if (usage == 0 && modifiers == ModifierFlags.None)
            {
                throw new ArgumentException("a keyboard bind needs a key");
            }

            return new(Kind.Keyboard, (byte)modifiers, usage);
        }

        public static Keybind Mouse(MacroAction.MouseButtonEnum button)
        {
            if (!Enum.IsDefined(button))
            {
                throw new ArgumentOutOfRangeException(nameof(button), button, "unknown mouse button");
            }

            return new(Kind.Mouse, MOUSE_BUTTON, (byte)button);
        }

        public static Keybind Wheel(MacroAction.WheelEnum direction)
        {
            if (!Enum.IsDefined(direction))
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "unknown wheel direction");
            }

            return new(Kind.Mouse, MOUSE_WHEEL, (byte)direction);
        }

        public static Keybind Multimedia(MultimediaEnum function)
        {
            if (!Enum.IsDefined(function))
            {
                throw new ArgumentOutOfRangeException(nameof(function), function, "unknown multimedia function");
            }

            ushort usage = (ushort)function;
            return new(Kind.Multimedia, (byte)(usage & 0xFF), (byte)(usage >> 8));
        }

        // these are just key combos and not any special actions
        public static Keybind WindowsHotkey(WindowsHotkeyEnum hotkey) => hotkey switch
        {
            WindowsHotkeyEnum.TaskManager => Keyboard(0x29, ModifierFlags.LeftCtrl | ModifierFlags.LeftShift), // Ctrl+Shift+Esc
            WindowsHotkeyEnum.Desktop => Keyboard(0x07, ModifierFlags.LeftWin), // Win+D
            WindowsHotkeyEnum.ApplicationLoop => Keyboard(0x29, ModifierFlags.LeftAlt), // Alt+Esc
            WindowsHotkeyEnum.SwitchApplication => Keyboard(0x2B, ModifierFlags.LeftAlt), // Alt+Tab
            WindowsHotkeyEnum.ShutDownApplication => Keyboard(0x3D, ModifierFlags.LeftAlt), // Alt+F4
            WindowsHotkeyEnum.Cut => Keyboard(0x1B, ModifierFlags.LeftCtrl), // Ctrl+X
            WindowsHotkeyEnum.Copy => Keyboard(0x06, ModifierFlags.LeftCtrl), // Ctrl+C
            WindowsHotkeyEnum.Paste => Keyboard(0x19, ModifierFlags.LeftCtrl), // Ctrl+V
            _ => throw new ArgumentOutOfRangeException(nameof(hotkey), hotkey, "unknown windows hot-key"),
        };

        // `macroSlot` is the macro's position in the keyboard's macro table `MacroItem.Slot`.
        // `repeats` only matters for MacroModeEnum.Multiple (official software limits it to 0-255)
        public static Keybind Macro(int macroSlot, MacroModeEnum mode, int repeats = 0)
        {
            if (macroSlot < 0 || macroSlot >= Packet.MACRO_SLOTS)
            {
                throw new ArgumentOutOfRangeException(nameof(macroSlot), macroSlot, "macro slot out of range");
            }

            if (!Enum.IsDefined(mode))
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "unknown macro mode");
            }

            if (mode == MacroModeEnum.Multiple)
            {
                if (repeats < 1 || repeats > MAX_MACRO_REPEATS)
                {
                    throw new ArgumentOutOfRangeException(nameof(repeats), repeats, $"repeats must be 1 to {MAX_MACRO_REPEATS}");
                }
            }
            else
            {
                repeats = 0;
            }

            return new(Kind.Macro, (byte)macroSlot, (byte)mode, (byte)repeats);
        }

        // seem to follow the usb hid convention just like macros did, f.e: Win+Shift+S is 0xE3, 0xE1, 0x16
        public static Keybind Combo(params byte[] usages)
        {
            if (usages.Length < 1 || usages.Length > MAX_COMBO_KEYS)
            {
                throw new ArgumentException($"a combo takes 1 to {MAX_COMBO_KEYS} keys");
            }

            return new(Kind.Combo,
                usages[0],
                usages.Length > 1 ? usages[1] : (byte)0,
                usages.Length > 2 ? usages[2] : (byte)0);
        }

        public static Keybind Off() => new(Kind.Special, SPECIAL_OFF);

        [Flags]
        public enum ModifierFlags : byte
        {
            None = 0,
            LeftCtrl = 0x01,
            LeftShift = 0x02,
            LeftAlt = 0x04,
            LeftWin = 0x08,
            RightCtrl = 0x10,
            RightShift = 0x20,
            RightAlt = 0x40,
            RightWin = 0x80,
        }

        // values are HID Consumer page usages
        public enum MultimediaEnum : ushort
        {
            VolumeDown = 0xEA,
            VolumeUp = 0xE9,
            Mute = 0xE2,
            PlayPause = 0xCD,
            Previous = 0xB6,
            Next = 0xB5,
            Stop = 0xB7,
            Homepage = 0x0223,
            ThisPc = 0x0194,
            Email = 0x018A,
            Calculator = 0x0192,
        }

        public enum WindowsHotkeyEnum
        {
            TaskManager,
            Desktop,
            ApplicationLoop,
            SwitchApplication,
            ShutDownApplication,
            Cut,
            Copy,
            Paste,
        }

        public enum MacroModeEnum : byte
        {
            Once = 0,
            Multiple = 1,
            ClickToStop = 2,
        }
    }
}
