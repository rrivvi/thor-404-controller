using Gtk;

namespace Thor404Controller.UI
{
    internal static partial class KeyboardWidget
    {
        internal readonly record struct KeyDef(string Name, string Label, int Width);

        public static Widget Create(Dictionary<string, string> colors, Dictionary<string, ToggleButton> buttons)
        {
            var keyboard = Box.New(Orientation.Horizontal, 8);
            keyboard.SetMarginTop(6);
            keyboard.SetMarginStart(6);
            keyboard.SetMarginEnd(6);
            keyboard.AddCssClass("keyboard");

            var left = Box.New(Orientation.Vertical, 18);
            left.SetSpacing(4);

            var right = Box.New(Orientation.Vertical, 18);
            right.SetMarginStart(8);
            right.SetSpacing(4);

            left.Append(Row(
                Key(buttons, colors, K("escape", "ESC", 45)),
                EmptyKey(),
                Key(buttons, colors, K("f1", "F1", 45)),
                Key(buttons, colors, K("f2", "F2", 45)),
                Key(buttons, colors, K("f3", "F3", 45)),
                Key(buttons, colors, K("f4", "F4", 45)),
                EmptyKey(22),
                Key(buttons, colors, K("f5", "F5", 45)),
                Key(buttons, colors, K("f6", "F6", 45)),
                Key(buttons, colors, K("f7", "F7", 45)),
                Key(buttons, colors, K("f8", "F8", 45)),
                EmptyKey(22),
                Key(buttons, colors, K("f9", "F9", 45)),
                Key(buttons, colors, K("f10", "F10", 45)),
                Key(buttons, colors, K("f11", "F11", 45)),
                Key(buttons, colors, K("f12", "F12", 45))
            ));

            left.Append(Row(
                Key(buttons, colors, K("backtick", "`", 45)),
                Key(buttons, colors, K("1", "1", 45)),
                Key(buttons, colors, K("2", "2", 45)),
                Key(buttons, colors, K("3", "3", 45)),
                Key(buttons, colors, K("4", "4", 45)),
                Key(buttons, colors, K("5", "5", 45)),
                Key(buttons, colors, K("6", "6", 45)),
                Key(buttons, colors, K("7", "7", 45)),
                Key(buttons, colors, K("8", "8", 45)),
                Key(buttons, colors, K("9", "9", 45)),
                Key(buttons, colors, K("0", "0", 45)),
                Key(buttons, colors, K("-", "-", 45)),
                Key(buttons, colors, K("=", "=", 45)),
                Key(buttons, colors, K("backspace", "Back", 93))
            ));

            left.Append(Row(
                Key(buttons, colors, K("tab", "Tab", 69)),
                Key(buttons, colors, K("q", "Q", 45)),
                Key(buttons, colors, K("w", "W", 45)),
                Key(buttons, colors, K("e", "E", 45)),
                Key(buttons, colors, K("r", "R", 45)),
                Key(buttons, colors, K("t", "T", 45)),
                Key(buttons, colors, K("y", "Y", 45)),
                Key(buttons, colors, K("u", "U", 45)),
                Key(buttons, colors, K("i", "I", 45)),
                Key(buttons, colors, K("o", "O", 45)),
                Key(buttons, colors, K("p", "P", 45)),
                Key(buttons, colors, K("[", "[", 45)),
                Key(buttons, colors, K("]", "]", 45)),
                Key(buttons, colors, K("reverse slash", "\\", 69))
            ));

            left.Append(Row(
                Key(buttons, colors, K("caps lock", "CapsLk", 82)),
                Key(buttons, colors, K("a", "A", 45)),
                Key(buttons, colors, K("s", "S", 45)),
                Key(buttons, colors, K("d", "D", 45)),
                Key(buttons, colors, K("f", "F", 45)),
                Key(buttons, colors, K("g", "G", 45)),
                Key(buttons, colors, K("h", "H", 45)),
                Key(buttons, colors, K("j", "J", 45)),
                Key(buttons, colors, K("k", "K", 45)),
                Key(buttons, colors, K("l", "L", 45)),
                Key(buttons, colors, K(";", ";", 45)),
                Key(buttons, colors, K("'", "'", 45)),
                Key(buttons, colors, K("enter", "Enter", 103))
            ));

            left.Append(Row(
                Key(buttons, colors, K("left shift", "Shift", 103)),
                Key(buttons, colors, K("z", "Z", 45)),
                Key(buttons, colors, K("x", "X", 45)),
                Key(buttons, colors, K("c", "C", 45)),
                Key(buttons, colors, K("v", "V", 45)),
                Key(buttons, colors, K("b", "B", 45)),
                Key(buttons, colors, K("n", "N", 45)),
                Key(buttons, colors, K("m", "M", 45)),
                Key(buttons, colors, K(",", ",", 45)),
                Key(buttons, colors, K(".", ".", 45)),
                Key(buttons, colors, K("/", "/", 45)),
                Key(buttons, colors, K("right shift", "Shift", 129))
            ));

            left.Append(Row(
                Key(buttons, colors, K("left ctrl", "Ctrl", 54)),
                Key(buttons, colors, K("windows", "Win", 54)),
                Key(buttons, colors, K("left alt", "Alt", 54)),
                Key(buttons, colors, K("space", "Space", 312)),
                Key(buttons, colors, K("right alt", "Alt", 54)),
                Key(buttons, colors, K("function", "Fn", 54)),
                Key(buttons, colors, K("menu", "Menu", 54)),
                Key(buttons, colors, K("right ctrl", "Ctrl", 54))
            ));

            right.Append(Row(
                Key(buttons, colors, K("prtsc", "PrtSc", 45)),
                Key(buttons, colors, K("scrllk", "ScrLk", 45)),
                Key(buttons, colors, K("pause", "Pause", 45))
            ));

            right.Append(Row(
                Key(buttons, colors, K("insert", "Ins", 45)),
                Key(buttons, colors, K("home", "Home", 45)),
                Key(buttons, colors, K("page up", "PgUp", 45))
            ));

            right.Append(Row(
                Key(buttons, colors, K("del", "Del", 45)),
                Key(buttons, colors, K("end", "End", 45)),
                Key(buttons, colors, K("page down", "PgDn", 45))
            ));

            right.Append(Row(
                EmptyKey(),
                EmptyKey(),
                EmptyKey()
            ));

            right.Append(Row(
                EmptyKey(),
                Key(buttons, colors, K("up arrow", "Up", 45)),
                EmptyKey()
            ));

            right.Append(Row(
                Key(buttons, colors, K("left arrow", "Left", 45)),
                Key(buttons, colors, K("down arrow", "Down", 45)),
                Key(buttons, colors, K("right arrow", "Right", 45))
            ));

            keyboard.Append(left);
            keyboard.Append(right);

            return keyboard;
        }

        private static KeyDef K(string name, string label, int width) => new(name, label, width);

        private static Box Row(params Widget[] children)
        {
            var row = Box.New(Orientation.Horizontal, 2);

            foreach (var child in children)
            {
                row.Append(child);
            }

            return row;
        }

        private static ToggleButton Key(
            Dictionary<string, ToggleButton> buttons,
            Dictionary<string, string> colors,
            KeyDef key)
        {
            var rgb = colors.TryGetValue(key.Name, out var existing) ? existing : "000000";

            var button = ToggleButton.NewWithLabel(key.Label);
            button.AddCssClass("key-tile");
            button.SetSizeRequest(key.Width, 45);
            button.SetHexpand(false);
            button.SetVexpand(false);
            button.SetTooltipText($"{key.Name}\n#{rgb}");

            buttons[key.Name] = button;
            return button;
        }

        private static Widget EmptyKey(int width = 45, int height = 45)
        {
            var box = Box.New(Orientation.Horizontal, 0);
            box.SetSizeRequest(width, height);
            box.SetHexpand(false);
            box.SetVexpand(false);
            return box;
        }
    }
}