namespace Thor404Controller
{
    internal sealed record MacroAction
    {
        // official software's limit
        public const int MAX_DELAY_MS = 99_999_999;

        private const uint PRESSED = 0x80000000;

        private enum Kind : uint
        {
            Mouse = 1,
            Wheel = 2,
            Key = 3,
            Delay = 5,
        }

        public uint Value { get; }

        private MacroAction(uint value) => Value = value;

        internal static MacroAction FromValue(uint value) => new(value);

        private static MacroAction WithCode(Kind kind, byte code, bool pressed) => new(((uint)kind << 28) | ((uint)code << 16) | (pressed ? PRESSED : 0));

        // the keys i captured seem to match "Keyboard/Keypad Page (0x07)" at https://www.usb.org/sites/default/files/hut1_21_0.pdf
        // (f.e: A is 0x04, LCtrl is 0xE0)
        public static MacroAction Key(byte usage, bool pressed) => WithCode(Kind.Key, usage, pressed);

        public static MacroAction Mouse(MouseButtonEnum button, bool pressed) => WithCode(Kind.Mouse, (byte)button, pressed);

        public static MacroAction Wheel(WheelEnum direction) => WithCode(Kind.Wheel, (byte)direction, false);

        public static MacroAction Delay(int milliseconds)
        {
            if (milliseconds < 0 || milliseconds > MAX_DELAY_MS)
            {
                throw new ArgumentOutOfRangeException(nameof(milliseconds), milliseconds, "macro delay out of range");
            }

            return new(((uint)Kind.Delay << 28) | (uint)milliseconds);
        }

        public enum MouseButtonEnum : byte
        {
            Left = 0x01,
            Right = 0x02,
            Middle = 0x04,
            Key4 = 0x08,
            Key5 = 0x10,
        }

        public enum WheelEnum : byte
        {
            Up = 0x01,
            Down = 0xFF,
        }
    }
}
