using Newtonsoft.Json.Linq;

namespace Thor404Controller
{
    // represents what the user picked for a key in the keybinds tab
    internal sealed record KeybindSpec
    {
        private readonly Func<string> _describe;
        private readonly Func<Keybind> _resolve;

        private KeybindSpec(string group, Func<string> describe, Func<Keybind> resolve, MacroItem? macro = null)
        {
            Group = group;
            _describe = describe;
            _resolve = resolve;
            MacroItem = macro;
        }

        // the dropdown category
        public string Group { get; }

        // the macro that this keybind plays
        public MacroItem? MacroItem { get; }

        public string Description => _describe();

        public string Label => $"{Group}: {Description}";

        public Keybind Resolve() => _resolve();

        internal ProfileKeybind Export() => new()
        {
            Group = Group,
            Description = Description,
            Bytes = Resolve().ToBytes(),
            MacroSlot = MacroItem?.Slot
        };

        internal static KeybindSpec Restore(ProfileKeybind saved, MacroLibrary library)
        {
            Keybind keybind = Keybind.FromBytes(saved.Bytes);
            MacroItem? macro = saved.MacroSlot is int slot
                ? library.Macros.FirstOrDefault(item => item.Slot == slot)
                : null;

            return new KeybindSpec(
                saved.Group,
                () => saved.Description,
                () => keybind,
                macro);
        }

        private static KeybindSpec Create(string group, Func<string> describe, Func<Keybind> resolve, MacroItem? macro = null)
        {
            var spec = new KeybindSpec(group, describe, resolve, macro);
            spec.Resolve();
            return spec;
        }

        public static KeybindSpec Keyboard(string keyName, byte usage) => Create("Keyboard", () => keyName, () => Keybind.Keyboard(usage));

        public static KeybindSpec Combo(IReadOnlyList<(string Name, byte Usage)> keys) => Create(
            "Combo",
            () => string.Join(" + ", keys.Select(key => key.Name)),
            () => Keybind.Combo(keys.Select(key => key.Usage).ToArray()));

        public static KeybindSpec Macro(MacroItem macro, Keybind.MacroModeEnum mode, int repeats) => Create(
            "Macro",
            () => mode switch
            {
                Keybind.MacroModeEnum.Multiple => $"{macro.Name} x{repeats}",
                Keybind.MacroModeEnum.ClickToStop => $"{macro.Name} (click to stop)",
                _ => macro.Name,
            },
            () => Keybind.Macro(macro.Slot, mode, repeats),
            macro);

        public static KeybindSpec Off() => Create("Off", () => "Off", Keybind.Off);

        public static readonly IReadOnlyList<KeybindSpec> MouseFunctions =
        [
            Create("Mouse", () => "Left Click", () => Keybind.Mouse(MacroAction.MouseButtonEnum.Left)),
            Create("Mouse", () => "Right Click", () => Keybind.Mouse(MacroAction.MouseButtonEnum.Right)),
            Create("Mouse", () => "Mid Click", () => Keybind.Mouse(MacroAction.MouseButtonEnum.Middle)),
            Create("Mouse", () => "Key 4", () => Keybind.Mouse(MacroAction.MouseButtonEnum.Key4)),
            Create("Mouse", () => "Key 5", () => Keybind.Mouse(MacroAction.MouseButtonEnum.Key5)),
            Create("Mouse", () => "Scroll Up", () => Keybind.Wheel(MacroAction.WheelEnum.Up)),
            Create("Mouse", () => "Scroll Down", () => Keybind.Wheel(MacroAction.WheelEnum.Down)),
        ];

        public static readonly IReadOnlyList<KeybindSpec> Multimedia = BuildMultimedia();

        public static readonly IReadOnlyList<KeybindSpec> WindowsHotkeys = BuildHotkeys();

        public static readonly IReadOnlyList<string> MacroModes = ["Play One Time", "Play Multiple Times", "Click To Stop"];

        private static List<KeybindSpec> BuildMultimedia()
        {
            var names = new (Keybind.MultimediaEnum Function, string Name)[]
            {
                (Keybind.MultimediaEnum.VolumeDown, "Vol-"),
                (Keybind.MultimediaEnum.VolumeUp, "Vol+"),
                (Keybind.MultimediaEnum.Mute, "Mute"),
                (Keybind.MultimediaEnum.PlayPause, "Play/Pause"),
                (Keybind.MultimediaEnum.Previous, "Previous"),
                (Keybind.MultimediaEnum.Next, "Next"),
                (Keybind.MultimediaEnum.Stop, "Stop"),
                (Keybind.MultimediaEnum.Homepage, "Homepage"),
                (Keybind.MultimediaEnum.ThisPc, "This PC"),
                (Keybind.MultimediaEnum.Email, "Email"),
                (Keybind.MultimediaEnum.Calculator, "Calculator"),
            };

            return names.Select(entry => Create("Multimedia", () => entry.Name, () => Keybind.Multimedia(entry.Function))).ToList();
        }

        private static List<KeybindSpec> BuildHotkeys()
        {
            var names = new (Keybind.WindowsHotkeyEnum Hotkey, string Name)[]
            {
                (Keybind.WindowsHotkeyEnum.TaskManager, "Start Task Manager"),
                (Keybind.WindowsHotkeyEnum.Desktop, "Desktop"),
                (Keybind.WindowsHotkeyEnum.ApplicationLoop, "Application Loop"),
                (Keybind.WindowsHotkeyEnum.SwitchApplication, "Switch Application"),
                (Keybind.WindowsHotkeyEnum.ShutDownApplication, "Shut Down Application"),
                (Keybind.WindowsHotkeyEnum.Cut, "Cut"),
                (Keybind.WindowsHotkeyEnum.Copy, "Copy"),
                (Keybind.WindowsHotkeyEnum.Paste, "Paste"),
            };

            return names.Select(entry => Create("Windows Hot-key", () => entry.Name, () => Keybind.WindowsHotkey(entry.Hotkey))).ToList();
        }
    }

    // keys not here get the default action
    internal sealed class KeybindSet
    {
        private static readonly Lazy<Dictionary<string, int>> KeyIndices = new(LoadKeyIndices);

        private readonly Dictionary<string, KeybindSpec> _binds = new();

        // index of the key in the table, same as led
        public static int KeyIndex(string keyName) =>
            KeyIndices.Value.TryGetValue(keyName, out int index)
                ? index
                : throw new ArgumentException($"unknown key: {keyName}");

        public IReadOnlyDictionary<string, KeybindSpec> Binds => _binds;

        public KeybindSpec? Get(string keyName) => _binds.GetValueOrDefault(keyName);

        public void Set(string keyName, KeybindSpec spec)
        {
            KeyIndex(keyName);
            _binds[keyName] = spec;
        }

        public void Reset(string keyName) => _binds.Remove(keyName);

        public void Clear() => _binds.Clear();

        internal void Replace(IReadOnlyDictionary<string, ProfileKeybind> saved, MacroLibrary library)
        {
            _binds.Clear();
            foreach (var (keyName, keybind) in saved)
            {
                KeyIndex(keyName);
                _binds[keyName] = KeybindSpec.Restore(keybind, library);
            }
        }

        internal Dictionary<string, ProfileKeybind> Export() =>
            _binds.ToDictionary(entry => entry.Key, entry => entry.Value.Export());

        public List<string> RemoveMissingMacros(MacroLibrary library)
        {
            var missing = _binds
                .Where(bind => bind.Value.MacroItem != null && !library.Macros.Contains(bind.Value.MacroItem))
                .Select(bind => bind.Key)
                .ToList();

            foreach (string keyName in missing)
            {
                _binds.Remove(keyName);
            }

            return missing;
        }

        // convert to `Effects.ApplyKeybind`'s expected format
        public Dictionary<int, Keybind> ToDictionary(MacroLibrary library)
        {
            var result = new Dictionary<int, Keybind>();

            foreach (var (keyName, spec) in _binds)
            {
                if (spec.MacroItem != null && !library.Macros.Contains(spec.MacroItem))
                {
                    throw new InvalidOperationException($"key \"{keyName}\" is bound to the deleted macro \"{spec.MacroItem.Name}\"");
                }

                result[KeyIndex(keyName)] = spec.Resolve();
            }

            return result;
        }

        private static Dictionary<string, int> LoadKeyIndices()
        {
            var keys = (JObject)JObject.Parse(Keymap.GetString())["keys"]!;

            return keys.Properties().ToDictionary(
                key => key.Name,
                key => (key.Value["capture"]!["line"]!.Value<int>() - 12) * 16 + key.Value["capture"]!["dword"]!.Value<int>());
        }
    }
}
