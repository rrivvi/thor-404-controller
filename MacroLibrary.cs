namespace Thor404Controller
{
    internal sealed class MacroItem(string name, int slot)
    {
        private readonly List<MacroAction> _steps = new();

        public string Name { get; internal set; } = name;

        // the position in the keyboard's macro table
        public int Slot { get; } = slot;

        public IReadOnlyList<MacroAction> Steps => _steps;

        // returns the index of the last inserted step
        public int Insert(int index, params MacroAction[] actions)
        {
            if (_steps.Count + actions.Length > Packet.MACRO_MAX_ACTIONS)
            {
                throw new InvalidOperationException($"a macro can have at most {Packet.MACRO_MAX_ACTIONS} steps");
            }

            _steps.InsertRange(index, actions);
            return index + actions.Length - 1;
        }

        // returns the new index
        public int Move(int from, int to)
        {
            to = Math.Clamp(to, 0, _steps.Count - 1);

            MacroAction action = _steps[from];
            _steps.RemoveAt(from);
            _steps.Insert(to, action);
            return to;
        }

        public void RemoveAt(int index) => _steps.RemoveAt(index);

        public void Clear() => _steps.Clear();

        internal void RestoreSteps(IEnumerable<uint> steps)
        {
            uint[] values = steps.ToArray();
            if (values.Length > Packet.MACRO_MAX_ACTIONS)
            {
                throw new InvalidDataException($"a macro can have at most {Packet.MACRO_MAX_ACTIONS} steps");
            }

            _steps.Clear();
            _steps.AddRange(values.Select(MacroAction.FromValue));
        }
    }

    internal sealed class MacroLibrary
    {
        private readonly List<MacroItem> _macros = new();

        // fires when macro is added, renamed or removed, but not when its steps are modified
        public event Action? Changed;

        // ordered by slot
        public IReadOnlyList<MacroItem> Macros => _macros;

        // creates a macro max to the bottom
        public MacroItem Add(string name)
        {
            name = CheckName(name, null);

            // first gap is the first index that doesn't match
            int slot = 0;
            while (slot < _macros.Count && _macros[slot].Slot == slot)
            {
                slot++;
            }

            if (slot >= Packet.MACRO_SLOTS)
            {
                throw new InvalidOperationException($"there can be at most {Packet.MACRO_SLOTS} macros");
            }

            var macro = new MacroItem(name, slot);
            _macros.Insert(slot, macro);
            Changed?.Invoke();
            return macro;
        }

        public void Rename(MacroItem macro, string name)
        {
            macro.Name = CheckName(name, macro);
            Changed?.Invoke();
        }

        public void Remove(MacroItem macro)
        {
            if (_macros.Remove(macro))
            {
                Changed?.Invoke();
            }
        }

        internal void Replace(IEnumerable<ProfileMacro> profiles)
        {
            var items = profiles.OrderBy(profile => profile.Slot).ToList();
            if (items.Count > Packet.MACRO_SLOTS ||
                items.Any(profile => profile.Slot < 0 || profile.Slot >= Packet.MACRO_SLOTS) ||
                items.Select(profile => profile.Slot).Distinct().Count() != items.Count)
            {
                throw new InvalidDataException("The profile contains invalid or duplicate macro slots.");
            }

            _macros.Clear();
            foreach (ProfileMacro profile in items)
            {
                var macro = new MacroItem(CheckName(profile.Name, null), profile.Slot);
                macro.RestoreSteps(profile.Steps);
                _macros.Add(macro);
            }

            Changed?.Invoke();
        }

        internal List<ProfileMacro> Export() => _macros.Select(macro => new ProfileMacro
        {
            Name = macro.Name,
            Slot = macro.Slot,
            Steps = macro.Steps.Select(step => step.Value).ToList()
        }).ToList();

        // convert to `Effects.ApplyMacro`'s expected format
        public Dictionary<int, IReadOnlyList<MacroAction>> ToDictionary() => _macros.ToDictionary(macro => macro.Slot, macro => (IReadOnlyList<MacroAction>)macro.Steps.ToArray());

        private string CheckName(string name, MacroItem? self)
        {
            name = name.Trim();

            if (name.Length == 0)
            {
                throw new ArgumentException("the macro needs a name");
            }

            // official software doesn't enforce this low of a limit, but this one does
            if (name.Length > 32)
            {
                throw new ArgumentException("please choose a shorter macro name");
            }

            if (_macros.Any(macro => macro != self && macro.Name == name))
            {
                throw new ArgumentException($"a macro named \"{name}\" already exists");
            }

            return name;
        }
    }
}
