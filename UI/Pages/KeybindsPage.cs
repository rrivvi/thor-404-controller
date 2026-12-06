using Gtk;

namespace Thor404Controller.UI
{
    partial class MainWindow
    {
        private static bool _keybindsCssLoaded;

        // `library` is shared with the Macro tab, the macros are picked from it
        static Widget CreateKeybindsPage(MacroLibrary library, ProfileStore profiles)
        {
            LoadKeybindsCss();

            var binds = new KeybindSet();
            var buttons = new Dictionary<string, ToggleButton>();

            // the macros shown in the macro dropdown, in the same order
            List<MacroItem> macroChoices = [];

            var page = Box.New(Orientation.Vertical, 12);
            page.SetMarginTop(12);
            page.SetMarginBottom(12);
            page.SetMarginStart(12);
            page.SetMarginEnd(12);

            // keyboard
            var keyboard = KeyboardWidget.Create(new Dictionary<string, string>(), buttons);

            // function and its options
            string[] keyNames = MacroInput.KeyUsages.Select(key => key.Name).ToArray();
            string[] optionalKeyNames = new[] { "(none)" }.Concat(keyNames).ToArray();

            var functionDropdown = DropDown.NewFromStrings(["Keyboard", "Mouse function", "Macro", "Combo key", "Multimedia", "Windows Hot-key", "Off"]);

            // one row per function, only the selected function's row is visible
            var keyboardKey = DropDown.NewFromStrings(keyNames);
            var mouseFunction = DropDown.NewFromStrings(KeybindSpec.MouseFunctions.Select(spec => spec.Description).ToArray());

            var macroDropdown = DropDown.NewFromStrings([]);
            macroDropdown.SetHexpand(true);
            var macroMode = DropDown.NewFromStrings(KeybindSpec.MacroModes.ToArray());
            var macroRepeats = SpinButton.NewWithRange(1, Keybind.MAX_MACRO_REPEATS, 1);
            macroRepeats.SetValue(2);
            var macroRepeatsLabel = Label.New("times");

            var comboKey1 = DropDown.NewFromStrings(keyNames);
            var comboKey2 = DropDown.NewFromStrings(optionalKeyNames);
            var comboKey3 = DropDown.NewFromStrings(optionalKeyNames);

            var multimediaFunction = DropDown.NewFromStrings(KeybindSpec.Multimedia.Select(spec => spec.Description).ToArray());
            var hotkeyFunction = DropDown.NewFromStrings(KeybindSpec.WindowsHotkeys.Select(spec => spec.Description).ToArray());

            var offLabel = Label.New("The key does nothing when pressed.");
            offLabel.SetXalign(0);

            var rows = new Widget[]
            {
                OptionRow(keyboardKey),
                OptionRow(mouseFunction),
                OptionRow(macroDropdown, macroMode, macroRepeats, macroRepeatsLabel),
                OptionRow(comboKey1, comboKey2, comboKey3),
                OptionRow(multimediaFunction),
                OptionRow(hotkeyFunction),
                OptionRow(offLabel),
            };

            // everything on one line: function, its options, then the actions
            var optionsBox = Box.New(Orientation.Horizontal, 6);
            optionsBox.SetHexpand(true);
            optionsBox.SetValign(Align.Center);

            foreach (Widget row in rows)
            {
                row.SetValign(Align.Center);
                optionsBox.Append(row);
            }

            var bind = Button.NewWithLabel("Bind");
            bool isBusy = false;
            var reset = Button.NewWithLabel("Reset");
            var resetAll = Button.NewWithLabel("Reset all keys");
            resetAll.SetHalign(Align.Start);

            var controls = Box.New(Orientation.Horizontal, 6);
            controls.SetMarginTop(8);
            controls.SetMarginBottom(8);
            controls.SetMarginStart(8);
            controls.SetMarginEnd(8);

            foreach (Widget widget in new Widget[] { functionDropdown, optionsBox, bind, reset })
            {
                widget.SetValign(Align.Center);
                controls.Append(widget);
            }

            var frame = Frame.New("Bind");
            frame.SetChild(controls);

            page.Append(keyboard);
            page.Append(frame);
            page.Append(resetAll);

            //

            string KeyNameAt(DropDown dropdown) => keyNames[(int)dropdown.GetSelected()];

            void UpdateVisibleRow()
            {
                uint selected = functionDropdown.GetSelected();

                for (int i = 0; i < rows.Length; i++)
                {
                    rows[i].SetVisible(i == selected);
                }
            }

            void UpdateBindSensitivity()
            {
                bool macroUnavailable = functionDropdown.GetSelected() == 2 && macroChoices.Count == 0;
                bind.SetSensitive(!isBusy && !macroUnavailable);
            }

            // the macro dropdown only shows the repeat count for "play multiple times"
            void UpdateRepeats()
            {
                bool multiple = macroMode.GetSelected() == (uint)Keybind.MacroModeEnum.Multiple;
                macroRepeats.SetVisible(multiple);
                macroRepeatsLabel.SetVisible(multiple);
            }

            void RefreshKeys()
            {
                foreach (var (keyName, button) in buttons)
                {
                    KeybindSpec? spec = binds.Get(keyName);

                    button.SetTooltipText(spec == null ? keyName : $"{keyName}\n{spec.Label}");

                    if (spec == null)
                    {
                        button.RemoveCssClass("key-bound");
                    }
                    else
                    {
                        button.AddCssClass("key-bound");
                    }
                }
            }

            // runs when a macro gets added, renamed or removed
            void RefreshMacros()
            {
                MacroItem? previous = macroChoices.Count > 0 ? macroChoices[(int)Math.Min(macroDropdown.GetSelected(), (uint)macroChoices.Count - 1)] : null;

                macroChoices = library.Macros.ToList();
                macroDropdown.SetModel(StringList.New(macroChoices.Select(macro => macro.Name).ToArray()));

                int index = previous == null ? -1 : macroChoices.IndexOf(previous);
                macroDropdown.SetSelected((uint)Math.Max(index, 0));

                List<string> removed = binds.RemoveMissingMacros(library);
                RefreshKeys();
                UpdateBindSensitivity();
            }

            KeybindSpec BuildSpec()
            {
                switch (functionDropdown.GetSelected())
                {
                    case 0:
                        return KeybindSpec.Keyboard(KeyNameAt(keyboardKey), MacroInput.KeyUsages[(int)keyboardKey.GetSelected()].Usage);

                    case 1:
                        return KeybindSpec.MouseFunctions[(int)mouseFunction.GetSelected()];

                    case 2:
                        if (macroChoices.Count == 0)
                        {
                            throw new InvalidOperationException("create a macro on the Macro tab first");
                        }

                        return KeybindSpec.Macro(
                            macroChoices[(int)macroDropdown.GetSelected()],
                            (Keybind.MacroModeEnum)macroMode.GetSelected(),
                            macroRepeats.GetValueAsInt());

                    case 3:
                        // the first key is always set, the others are optional
                        var keys = new List<(string Name, byte Usage)> { MacroInput.KeyUsages[(int)comboKey1.GetSelected()] };

                        foreach (DropDown optional in new[] { comboKey2, comboKey3 })
                        {
                            // index 0 is "(none)"
                            if (optional.GetSelected() > 0)
                            {
                                keys.Add(MacroInput.KeyUsages[(int)optional.GetSelected() - 1]);
                            }
                        }

                        return KeybindSpec.Combo(keys);

                    case 4:
                        return KeybindSpec.Multimedia[(int)multimediaFunction.GetSelected()];

                    case 5:
                        return KeybindSpec.WindowsHotkeys[(int)hotkeyFunction.GetSelected()];

                    default:
                        return KeybindSpec.Off();
                }
            }

            string? SelectedKey() => buttons.FirstOrDefault(button => button.Value.GetActive()).Key;

            // only one key can be selected: selecting a key deselects the others
            bool deselecting = false;

            foreach (var (keyName, button) in buttons)
            {
                button.OnToggled += (_, _) =>
                {
                    if (deselecting || !button.GetActive())
                    {
                        return;
                    }

                    deselecting = true;

                    foreach (var (otherName, other) in buttons)
                    {
                        if (otherName != keyName && other.GetActive())
                        {
                            other.SetActive(false);
                        }
                    }

                    deselecting = false;
                };
            }

            void SetBusy(bool busy)
            {
                isBusy = busy;
                UpdateBindSensitivity();
                reset.SetSensitive(!busy);
                resetAll.SetSensitive(!busy);
            }

            var previousCanSwitchProfile = profiles.CanSwitchProfile;
            profiles.CanSwitchProfile = () => !isBusy && (previousCanSwitchProfile?.Invoke() ?? true);

            functionDropdown.OnNotify += (_, _) =>
            {
                UpdateVisibleRow();
                UpdateBindSensitivity();
            };
            macroMode.OnNotify += (_, _) => UpdateRepeats();

            // note it undoes the change when that fails
            async Task ChangeAndApply(Action change, Action undo, string done)
            {
                SetBusy(true);
                bool applied = false;

                try
                {
                    change();

                    Dictionary<int, Keybind> keybinds = binds.ToDictionary(library);
                    var appliedKeybinds = binds.Export();
                    await Task.Run(() => Effects.ApplyKeybind(keybinds));
                    applied = true;

                    if (applied)
                    {
                        profiles.Current.Keybinds = appliedKeybinds;
                    }
                }
                catch (Exception e)
                {
                    undo();
                    Console.WriteLine("`Effects.ApplyKeybind` failed:\n\n" + e.Message + "\n\n" + e.StackTrace + "\n\n");
                }

                if (applied)
                {
                    try
                    {
                        profiles.Save();
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("Could not save profile after applying keybinds: " + e.Message);
                    }
                }

                RefreshKeys();
                SetBusy(false);
            }

            bind.OnClicked += async (_, _) =>
            {
                string? keyName = SelectedKey();

                if (keyName == null)
                {
                    return;
                }

                KeybindSpec spec;

                try
                {
                    spec = BuildSpec();
                }
                catch (Exception e)
                {
                    Console.WriteLine("KeybindsPage bind.OnClicked Error: " + e.Message + "\n\n" + e.StackTrace);
                    return;
                }

                KeybindSpec? previous = binds.Get(keyName);

                await ChangeAndApply(
                    () => binds.Set(keyName, spec),
                    () => { if (previous == null) binds.Reset(keyName); else binds.Set(keyName, previous); },
                    $"Bound {keyName}");
            };

            reset.OnClicked += async (_, _) =>
            {
                string? keyName = SelectedKey();

                if (keyName == null)
                {
                    return;
                }

                KeybindSpec? previous = binds.Get(keyName);

                await ChangeAndApply(
                    () => binds.Reset(keyName),
                    () =>
                    {
                        if (previous == null)
                            binds.Reset(keyName);
                        else
                            binds.Set(keyName, previous);
                    },
                    $"Reset {keyName}");
            };

            resetAll.OnClicked += async (_, _) =>
            {
                var previous = binds.Binds.ToList();

                await ChangeAndApply(
                    binds.Clear,
                    () => { foreach (var (keyName, spec) in previous) binds.Set(keyName, spec); },
                    "Reset all keys");
            };

            library.Changed += RefreshMacros;

            void LoadProfile()
            {
                binds.Replace(profiles.Current.Keybinds, library);
                RefreshKeys();
                UpdateBindSensitivity();
            }

            profiles.ProfileChanged += LoadProfile;

            LoadProfile();
            RefreshMacros();
            RefreshKeys();
            UpdateVisibleRow();
            UpdateBindSensitivity();
            UpdateRepeats();
            return page;
        }

        private static Box OptionRow(params Widget[] children)
        {
            var row = Box.New(Orientation.Horizontal, 6);

            foreach (Widget child in children)
            {
                row.Append(child);
            }

            return row;
        }

        private static void LoadKeybindsCss()
        {
            if (_keybindsCssLoaded)
            {
                return;
            }

            _keybindsCssLoaded = true;

            const string css = """
            .key-tile {
                padding: 0;
                margin: 0;
                border-radius: 6px;
                border-width: 1px;
                min-height: 45px;
                font-size: 12px;
            }

            .keyboard {
                border-radius: 8px;
                padding: 8px;
            }

            button.toggle.key-bound,
            button.toggle.key-bound:hover,
            button.toggle.key-bound:checked,
            button.toggle.key-bound:checked:hover {
                border: 2px solid var(--accent-bg-color);
                margin: -2px;
                background-image: none;
                background-color: color-mix(in srgb, var(--accent-bg-color) 30%, var(--window-bg-color) 70%);
                border-radius: 10px;
                font-weight: bold;
            }
            """;

            var provider = CssProvider.New();
            provider.LoadFromString(css);

            var display = Gdk.Display.GetDefault();
            if (display != null)
            {
                StyleContext.AddProviderForDisplay(display, provider, 1000);
            }
        }
    }
}
