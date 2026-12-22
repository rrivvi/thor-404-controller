using Gtk;

namespace Thor404Controller.UI
{
    internal static partial class CustomEditorWindow
    {
        public static ApplicationWindow CreateWindow(Application app, Window? win, ProfileStore profiles)
        {
            ApplyCss();

            var window = ApplicationWindow.New(app);
            window.SetTitle("Thor 404 TKL: Custom Configuration");
            window.SetDefaultSize(914, 520);
            window.SetResizable(false);

            if (win != null)
            {
                window.SetTransientFor(win);
                window.SetModal(true);
            }

            var colors = new Dictionary<string, string>(profiles.Current.CustomColors);
            var buttons = new Dictionary<string, ToggleButton>();

            var root = Box.New(Orientation.Vertical, 12);
            root.SetMarginTop(12);
            root.SetMarginBottom(12);
            root.SetMarginStart(12);
            root.SetMarginEnd(12);

            var topRow = Box.New(Orientation.Horizontal, 10);

            var colorLabel = Label.New("Color");
            colorLabel.SetSizeRequest(70, -1);
            colorLabel.SetXalign(0);

            var colorDialog = ColorDialog.New();
            colorDialog.SetTitle("Choose a key color");
            colorDialog.SetWithAlpha(false);

            var colorButton = ColorDialogButton.New(colorDialog);

            topRow.Append(colorLabel);
            topRow.Append(colorButton);

            var actionRow = Box.New(Orientation.Horizontal, 8);

            var selectAll = Button.NewWithLabel("Select All");
            selectAll.OnClicked += (_, _) => SetAllButtons(buttons, true);

            var clearSelection = Button.NewWithLabel("Clear Selection");
            clearSelection.OnClicked += (_, _) => SetAllButtons(buttons, false);

            var applySelection = Button.NewWithLabel("Apply to selection");
            applySelection.OnClicked += (_, _) => ApplyToActiveButtons(buttons, colors, colorButton);

            var applyAll = Button.NewWithLabel("Apply to All");
            applyAll.OnClicked += (_, _) =>
            {
                var rgb = Helpers.RgbaToHex(colorButton.GetRgba());
                foreach (var (keyName, button) in buttons)
                {
                    UpdateKeyColor(colors, button, keyName, rgb);
                }
            };

            var resetAll = Button.NewWithLabel("Reset All");
            resetAll.OnClicked += (_, _) =>
            {
                var rgb = Helpers.RgbaToHex(colorButton.GetRgba());
                foreach (var (keyName, button) in buttons)
                {
                    UpdateKeyColor(colors, button, keyName, "000000");
                }

                SetAllButtons(buttons, false);
            };

            actionRow.Append(selectAll);
            actionRow.Append(clearSelection);
            actionRow.Append(Separator.New(Orientation.Vertical));
            actionRow.Append(applySelection);
            actionRow.Append(applyAll);
            actionRow.Append(Separator.New(Orientation.Vertical));
            actionRow.Append(resetAll);

            var scroller = ScrolledWindow.New();
            scroller.SetPolicy(PolicyType.Automatic, PolicyType.Automatic);
            scroller.SetVexpand(true);
            scroller.SetHexpand(true);

            var keyboard = KeyboardWidget.Create(colors, buttons);
            foreach (var (keyName, button) in buttons)
            {
                if (colors.TryGetValue(keyName, out var saved))
                {
                    ApplyButtonColor(button, saved);
                }
            }

            scroller.SetChild(keyboard);

            var bottomRow = Box.New(Orientation.Horizontal, 8);

            var cancelButton = Button.NewWithLabel("Cancel");
            cancelButton.OnClicked += (_, _) => window.Close();

            bool ApplyCustomEffect()
            {
                var previousColors = Program.customColorsPairs;
                Program.customColorsPairs = new Dictionary<string, string>(colors);
                try
                {
                    // EffectsEnum.Custom only cares about brightness and the per-key packets, not the main packet's rgb hex
                    Effects.ApplyEffect(
                        Effects.EffectsEnum.Custom,
                        "000000",
                        false,
                        MainWindow.GetBrightness(),
                        0,
                        0
                    );
                }
                catch (Exception e)
                {
                    Program.customColorsPairs = previousColors;
                    Console.WriteLine("`Effects.ApplyEffect` failed in CustomEditorWindow.cs:\n\n" + e.Message + "\n\n" + e.StackTrace + "\n\n");
                    return false;
                }

                profiles.Current.CustomColors = new Dictionary<string, string>(colors);
                profiles.Current.Lighting.Effect = (int)Effects.EffectsEnum.Custom;
                profiles.Current.Lighting.Brightness = MainWindow.GetBrightness();
                
                try
                {
                    profiles.Save();
                }
                catch (Exception e)
                {
                    Console.WriteLine("Could not save custom lighting colors: " + e.Message);
                }

                return true;
            }

            var saveButton = Button.NewWithLabel("Save");
            saveButton.OnClicked += (_, _) =>
            {
                if (ApplyCustomEffect())
                {
                    window.Close();
                }
            };

            var applyButton = Button.NewWithLabel("Apply");
            applyButton.OnClicked += async (_, _) =>
            {
                applyButton.SetSensitive(false);
                ApplyCustomEffect();
                await Task.Delay(1000);
                applyButton.SetSensitive(true);
            };

            bottomRow.Append(cancelButton);
            bottomRow.Append(saveButton);
            bottomRow.Append(Separator.New(Orientation.Vertical));
            bottomRow.Append(applyButton);

            root.Append(topRow);
            root.Append(actionRow);
            root.Append(scroller);
            root.Append(bottomRow);

            window.SetChild(root);
            return window;
        }

        private static void SetAllButtons(Dictionary<string, ToggleButton> buttons, bool active)
        {
            foreach (var button in buttons.Values)
            {
                button.SetActive(active);
            }
        }

        private static void ApplyToActiveButtons(
            Dictionary<string, ToggleButton> buttons,
            Dictionary<string, string> colors,
            ColorDialogButton colorButton)
        {
            var rgb = Helpers.RgbaToHex(colorButton.GetRgba());

            foreach (var (keyName, button) in buttons)
            {
                if (button.GetActive())
                {
                    UpdateKeyColor(colors, button, keyName, rgb);
                }
            }
        }

        private static void UpdateKeyColor(
            Dictionary<string, string> colors,
            ToggleButton button,
            string keyName,
            string rgb)
        {
            colors[keyName] = rgb;
            ApplyButtonColor(button, rgb);
            button.SetTooltipText($"{keyName}\n#{rgb}");
        }

        private static void ApplyButtonColor(ToggleButton button, string rgb)
        {
            var className = $"key-{button.GetHashCode():X}";
            button.AddCssClass(className);

            var provider = CssProvider.New();
            provider.LoadFromString($$"""
            .{{className}} {
                color: #{{rgb}};
            }
            """);

            button.GetStyleContext().AddProvider(provider, 1000);
        }

        private static void ApplyCss()
        {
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
            """;

            var provider = CssProvider.New();
            provider.LoadFromString(css);

            var display = Gdk.Display.GetDefault();
            if (display != null)
                StyleContext.AddProviderForDisplay(display, provider, 1000);
        }
    }
}