using Newtonsoft.Json;

namespace Thor404Controller
{
    internal sealed class ControllerProfile
    {
        public string Name { get; set; } = "Default";
        public LightingProfile Lighting { get; set; } = new();
        public GameModeProfile GameMode { get; set; } = new();
        public Dictionary<string, string> CustomColors { get; set; } = new();
        public List<ProfileMacro> Macros { get; set; } = new();
        public Dictionary<string, ProfileKeybind> Keybinds { get; set; } = new();
    }

    internal sealed class LightingProfile
    {
        public int Effect { get; set; } = (int)Effects.EffectsEnum.Disabled;
        public string Color { get; set; } = "000000";
        public bool Multicolor { get; set; }
        public int Brightness { get; set; } = 16;
        public int Speed { get; set; } = 8;
        public int Direction { get; set; } = (int)Effects.DirectionEnum.Left;
    }

    internal sealed class GameModeProfile
    {
        public bool Enabled { get; set; }
        public bool DisableAltTab { get; set; }
        public bool DisableAltF4 { get; set; }
        public bool DisableWin { get; set; }
    }

    internal sealed class ProfileMacro
    {
        public string Name { get; set; } = "";
        public int Slot { get; set; }
        public List<uint> Steps { get; set; } = new();
    }

    internal sealed class ProfileKeybind
    {
        public string Group { get; set; } = "";
        public string Description { get; set; } = "";
        public byte[] Bytes { get; set; } = new byte[4];
        public int? MacroSlot { get; set; }
    }

    internal sealed class ProfileStore
    {
        private sealed class ProfileDocument
        {
            public int Version { get; set; } = 1;
            public string ActiveProfile { get; set; } = "Default";
            public List<ControllerProfile> Profiles { get; set; } = new();
        }

        private readonly string _path;
        private readonly ProfileDocument _document;

        public event Action? ProfileChanged;
        public event Action? ProfilesChanged;

        // f.e: the macro page's unapplied changes
        public Func<bool>? CanSwitchProfile { get; set; }

        public ProfileStore(string? path = null)
        {
            _path = path ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Thor404Controller",
                "profiles.json");

            if (File.Exists(_path))
            {
                _document = JsonConvert.DeserializeObject<ProfileDocument>(File.ReadAllText(_path)) ?? throw new InvalidDataException("The profile file is empty or invalid.");
                if (ValidateDocument())
                {
                    Save();
                }
            }
            else
            {
                _document = new ProfileDocument();
                _document.Profiles.Add(new ControllerProfile { Name = _document.ActiveProfile });
                Save();
            }
        }

        public string FilePath => _path;
        public ControllerProfile Current => _document.Profiles.FirstOrDefault(profile =>
            string.Equals(profile.Name, _document.ActiveProfile, StringComparison.Ordinal))
            ?? throw new InvalidDataException($"The active profile '{_document.ActiveProfile}' does not exist.");
        public IReadOnlyList<ControllerProfile> Profiles => _document.Profiles;

        public bool SetActive(string name)
        {
            if (name == _document.ActiveProfile)
            {
                return true;
            }

            if (CanSwitchProfile?.Invoke() == false)
            {
                return false;
            }

            ControllerProfile target = _document.Profiles.FirstOrDefault(profile => profile.Name == name)
                ?? throw new ArgumentException($"unknown profile: {name}", nameof(name));

            // if this throws, the active profile stays unchanged
            ApplyProfile(target);

            _document.ActiveProfile = name;
            Save();
            ProfilesChanged?.Invoke();
            ProfileChanged?.Invoke();

            return true;
        }

        // copies
        public void Create(string name)
        {
            if (CanSwitchProfile?.Invoke() == false)
            {
                throw new InvalidOperationException("Apply your macro changes before switching profiles.");
            }

            name = ValidateName(name);
            EnsureUniqueName(name, null);

            ControllerProfile clone = JsonConvert.DeserializeObject<ControllerProfile>(JsonConvert.SerializeObject(Current))!;
            clone.Name = name;
            _document.Profiles.Add(clone);
            _document.ActiveProfile = name;
            Save();

            ProfilesChanged?.Invoke();
            ProfileChanged?.Invoke();
        }

        public void RenameCurrent(string name)
        {
            name = ValidateName(name);
            EnsureUniqueName(name, Current);
            if (Current.Name == name)
            {
                return;
            }

            Current.Name = name;
            _document.ActiveProfile = name;
            Save();

            ProfilesChanged?.Invoke();
        }

        public void DeleteCurrent()
        {
            if (_document.Profiles.Count <= 1)
            {
                throw new InvalidOperationException("At least one profile must remain.");
            }

            if (CanSwitchProfile?.Invoke() == false)
            {
                throw new InvalidOperationException("Apply your macro changes before switching profiles.");
            }

            int index = _document.Profiles.FindIndex(profile => profile.Name == _document.ActiveProfile);
            ControllerProfile next = _document.Profiles[index == 0 ? 1 : index - 1];

            // if this throws, nothing gets deleted
            ApplyProfile(next);

            _document.Profiles.RemoveAt(index);
            _document.ActiveProfile = next.Name;
            Save();

            ProfilesChanged?.Invoke();
            ProfileChanged?.Invoke();
        }

        // sends the whole profile to the keyboard in the same order as the official software:
        // keybinds, LED, game mode, macros.
        // deliberately blocks the calling (UI) thread, the official software freezes for about a second too
        internal static void ApplyProfile(ControllerProfile profile)
        {
            var previousCustomColors = Program.customColorsPairs;

            // when changing profiles, the official software sends those 4 batches
            // in this specific order: Keybinds, Lighting, Game Mode, Macro
            try
            {
                Effects.ApplyKeybind(profile.Keybinds.ToDictionary(
                    entry => KeybindSet.KeyIndex(entry.Key),
                    entry => Keybind.FromBytes(entry.Value.Bytes)));

                // `Effects.ApplyEffect` reads the per-key colors of the custom effect from here
                Program.customColorsPairs = new Dictionary<string, string>(profile.CustomColors);
                LightingProfile lighting = profile.Lighting;
                Effects.ApplyEffect(
                    (Effects.EffectsEnum)lighting.Effect,
                    lighting.Color,
                    lighting.Multicolor,
                    lighting.Brightness,
                    lighting.Speed,
                    (Effects.DirectionEnum)lighting.Direction);

                GameModeProfile gameMode = profile.GameMode;
                Effects.ApplyGamemode(gameMode.Enabled, gameMode.DisableAltTab, gameMode.DisableAltF4, gameMode.DisableWin);

                Effects.ApplyMacro(profile.Macros.ToDictionary(
                    macro => macro.Slot,
                    macro => (IReadOnlyList<MacroAction>)macro.Steps.Select(MacroAction.FromValue).ToArray()));
            }
            catch (Exception e)
            {
                Program.customColorsPairs = previousCustomColors;
                throw new Exception($"Profiles.ApplyProfile: failed to apply profile! Message: {e.Message}\n\nStacktrace: {e.StackTrace}", e);
            }
        }

        public void Save()
        {
            string? directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temporaryPath = _path + ".tmp";
            File.WriteAllText(temporaryPath, JsonConvert.SerializeObject(_document, Formatting.Indented));
            File.Move(temporaryPath, _path, true);
        }

        private string ValidateName(string name)
        {
            name = name.Trim();
            if (name.Length == 0)
            {
                throw new ArgumentException("Enter a profile name.");
            }

            if (name.Length > 40)
            {
                throw new ArgumentException("Profile names can be at most 40 characters.");
            }

            return name;
        }

        private void EnsureUniqueName(string name, ControllerProfile? except)
        {
            if (_document.Profiles.Any(profile => profile != except &&
                string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException($"A profile named \"{name}\" already exists.");
            }
        }

        // returns true when the document is ok
        private bool ValidateDocument()
        {
            if (_document.Version != 1)
            {
                throw new InvalidDataException($"Unsupported profile file version: {_document.Version}.");
            }

            bool changed = false;
            if (_document.Profiles is null)
            {
                _document.Profiles = new List<ControllerProfile>();
                changed = true;
            }

            if (_document.Profiles.Count == 0)
            {
                _document.Profiles.Add(new ControllerProfile());
                changed = true;
            }

            string activeName = _document.ActiveProfile?.Trim() ?? string.Empty;

            // prevent taking the name of an existing profile
            var reservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ControllerProfile? profile in _document.Profiles)
            {
                string? existingName = profile?.Name?.Trim();
                if (!string.IsNullOrEmpty(existingName))
                {
                    reservedNames.Add(existingName);
                }
            }

            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _document.Profiles.Count; i++)
            {
                ControllerProfile? profile = _document.Profiles[i];
                if (profile is null)
                {
                    profile = new ControllerProfile();
                    _document.Profiles[i] = profile;
                    changed = true;
                }

                string? name = profile.Name?.Trim();
                if (string.IsNullOrEmpty(name))
                {
                    string? preferredName = i == 0 ? activeName : null;
                    name = GenerateUniqueName(preferredName, i + 1, usedNames, reservedNames);
                    profile.Name = name;
                    changed = true;
                    usedNames.Add(name);
                }
                else if (!usedNames.Add(name))
                {
                    name = GenerateUniqueName(null, i + 1, usedNames, reservedNames);
                    profile.Name = name;
                    usedNames.Add(name);
                    changed = true;
                }
                else if (!string.Equals(profile.Name, name, StringComparison.Ordinal))
                {
                    profile.Name = name;
                    changed = true;
                }

                if (profile.Lighting is null)
                {
                    profile.Lighting = new LightingProfile();
                    changed = true;
                }

                if (profile.GameMode is null)
                {
                    profile.GameMode = new GameModeProfile();
                    changed = true;
                }

                if (profile.CustomColors is null)
                {
                    profile.CustomColors = new Dictionary<string, string>();
                    changed = true;
                }

                if (profile.Macros is null)
                {
                    profile.Macros = new List<ProfileMacro>();
                    changed = true;
                }

                if (profile.Keybinds is null)
                {
                    profile.Keybinds = new Dictionary<string, ProfileKeybind>();
                    changed = true;
                }
            }

            ControllerProfile? activeProfile = _document.Profiles.FirstOrDefault(profile =>
                string.Equals(profile.Name, activeName, StringComparison.OrdinalIgnoreCase));
            if (activeProfile is null)
            {
                // if stale then use the first profile that exists
                activeProfile = _document.Profiles[0];
                changed = true;
            }

            if (!string.Equals(_document.ActiveProfile, activeProfile.Name, StringComparison.Ordinal))
            {
                _document.ActiveProfile = activeProfile.Name;
                changed = true;
            }

            return changed;
        }

        private static string GenerateUniqueName(
            string? preferredName,
            int profileNumber,
            HashSet<string> usedNames,
            HashSet<string> reservedNames)
        {
            if (!string.IsNullOrWhiteSpace(preferredName))
            {
                preferredName = preferredName.Trim();
                if (!usedNames.Contains(preferredName) && !reservedNames.Contains(preferredName))
                {
                    return preferredName;
                }
            }

            string baseName = $"Profile{profileNumber}";
            if (!usedNames.Contains(baseName) && !reservedNames.Contains(baseName))
            {
                return baseName;
            }

            for (int suffix = 2; ; suffix++)
            {
                string candidate = $"{baseName} ({suffix})";
                if (!usedNames.Contains(candidate) && !reservedNames.Contains(candidate))
                {
                    return candidate;
                }
            }
        }
    }
}
