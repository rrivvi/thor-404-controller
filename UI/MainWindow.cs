using System.Diagnostics;
using Gtk;

namespace Thor404Controller.UI
{
    partial class MainWindow
    {
        static readonly StringList DirectionsEntries = StringList.New(["Left", "Up"]);
        private static byte _brightness = 16;
        public static byte GetBrightness() => _brightness;

        static async Task RunChecks(ApplicationWindow win)
        {
            static Helpers.StartupIssue? getStartupIssue()
            {
                var candidates = Usb.GetCandidateHidDevices();
                if (candidates.Count == 0)
                {
                    return new Helpers.StartupIssue(
                        id: Helpers.StartupIssueEnum.DeviceNotFound,
                        title: "Device not found",
                        description: "Make sure you have plugged in the Thor 404 TKL keyboard.\nThis program is made only for that keyboard.",
                        buttonText: "Retry");
                }
                if (!candidates.Any(Usb.CanOpenHidDevice))
                {
                    return new Helpers.StartupIssue(
                        id: Helpers.StartupIssueEnum.Permissions,
                        title: "Permissions not given",
                        description: "This program needs a udev rule to access the keyboard.\nThis way it never has to run as root.",
                        buttonText: "Retry");
                }
                // permissions are fine, so now pick the correct device
                if (Usb.TryGetHidDevice() == null)
                {
                    return new Helpers.StartupIssue(
                        id: Helpers.StartupIssueEnum.DeviceNotFound,
                        title: "Device not found",
                        description: "Make sure you have plugged in the Thor 404 TKL keyboard.\nThis program is made only for that keyboard.",
                        buttonText: "Retry");
                }

                return null;
            }

            // `issueFound = null` would mean that no issues were found
            // this may get set to a non-null value in later checks
            Helpers.StartupIssue? issueFound = getStartupIssue();

            if (issueFound != null)
            {
                var permsWarning = Box.New(Orientation.Vertical, 12);
                permsWarning.Halign = Align.Center;
                permsWarning.Valign = Align.Center;

                var title = Label.New(null);
                title.SetMarkup($"<span size=\"x-large\" weight=\"bold\">{issueFound.Value.Title}</span>");
                title.Halign = Align.Center;
                title.MarginBottom = 8;

                var message = Label.New(issueFound.Value.Description);
                message.Halign = Align.Center;
                message.Justify = Justification.Center;

                // udev only screen
                var udevSteps = Box.New(Orientation.Vertical, 8);
                udevSteps.Halign = Align.Center;

                var stepsList = Label.New(
                    "1. Open a terminal.\n" +
                    "2. Click \"Copy Command\", paste it into the terminal and press Enter.\n" +
                    "3. Enter your password if asked.\n" +
                    "4. Click \"Retry\" below.\n" +
                    "    If it still doesn't work, unplug and replug the keyboard first.");
                stepsList.Halign = Align.Start;
                stepsList.SetXalign(0);
                stepsList.SetSelectable(false);

                var commandBox = Label.New(Usb.UDEV_INSTALL_COMMAND);
                commandBox.AddCssClass("monospace");
                commandBox.SetWrap(true);
                commandBox.SetWrapMode(Pango.WrapMode.Char);
                commandBox.SetMaxWidthChars(60);
                commandBox.SetXalign(0);
                commandBox.SetSelectable(true);

                var commandFrame = Frame.New(null);
                commandFrame.SetChild(commandBox);

                var copyButton = Button.NewWithLabel("Copy Command");
                copyButton.OnClicked += async (_, _) =>
                {
                    copyButton.GetClipboard().SetText(Usb.UDEV_INSTALL_COMMAND);
                    copyButton.SetLabel("Copied");
                    await Task.Delay(1500);
                    copyButton.SetLabel("Copy Command");
                };

                udevSteps.Append(stepsList);
                udevSteps.Append(commandFrame);
                udevSteps.Append(copyButton);
                udevSteps.SetVisible(issueFound.Value.Id == Helpers.StartupIssueEnum.Permissions);

                //

                var retryButton = Button.NewWithLabel(issueFound.Value.BtnText);

                var retryTaskCompletion = new TaskCompletionSource();

                retryButton.OnClicked += async (_, _) =>
                {
                    retryButton.SetSensitive(false);

                    // check for any issues again, the user may have fixed the previous one
                    issueFound = getStartupIssue();

                    if (issueFound != null)
                    {
                        // issue still found, update the UI with the latest details
                        title.SetMarkup($"<span size=\"x-large\" weight=\"bold\">{issueFound.Value.Title}</span>");
                        message.SetText(issueFound.Value.Description);
                        udevSteps.SetVisible(issueFound.Value.Id == Helpers.StartupIssueEnum.Permissions);
                        retryButton.SetLabel(issueFound.Value.BtnText);
                    }
                    else
                    {
                        // no issues found
                        retryTaskCompletion.TrySetResult();
                    }

                    await Task.Delay(500);
                    retryButton.SetSensitive(true);
                };

                permsWarning.Append(title);
                permsWarning.Append(message);
                permsWarning.Append(udevSteps);
                permsWarning.Append(retryButton);

                win.SetChild(permsWarning);
                win.Present();

                await retryTaskCompletion.Task;

                win.SetChild(null);
                permsWarning?.Dispose();
            }
        }

        internal static async Task<ApplicationWindow> CreateWindow(Application app)
        {
            var win = ApplicationWindow.New(app);
            win.SetTitle("Thor 404 TKL");
            win.SetDefaultSize(640, 420);
            win.SetResizable(false);

            // before the actual gui is shown to the user,
            // run checks for permissions, device, etc.
            await RunChecks(win);
            Console.WriteLine("Checks passed, now creating the GUI");

            // 
            var main = Box.New(Orientation.Vertical, 12);
            main.SetMarginTop(12);
            main.SetMarginBottom(12);
            main.SetMarginStart(12);
            main.SetMarginEnd(12);

            // 
            var lightFrame = Frame.New("Lighting");
            lightFrame.SetHexpand(true);

            var lightingBox = Box.New(Orientation.Vertical, 10);
            lightingBox.SetMarginTop(12);
            lightingBox.SetMarginBottom(12);
            lightingBox.SetMarginStart(12);
            lightingBox.SetMarginEnd(12);

            // 
            var effectBox = Box.New(Orientation.Horizontal, 8);

            var effectLabel = Label.New("Effect");
            effectLabel.SetSizeRequest(80, -1);
            effectLabel.SetXalign(0);

            DropDown presetsDropdown = DropDown.NewFromStrings(Enum.GetNames<Effects.EffectsEnum>());
            presetsDropdown.SetHexpand(true);

            effectBox.Append(effectLabel);
            effectBox.Append(presetsDropdown);

            // 
            var colorBox = Box.New(Orientation.Horizontal, 8);

            var colorLabel = Label.New("Base Color");
            colorLabel.SetSizeRequest(80, -1);
            colorLabel.SetXalign(0);

            var colorDialog = ColorDialog.New();
            colorDialog.SetTitle("Choose a color");
            colorDialog.SetWithAlpha(false);

            // in gtk this opens the dialog on click, and color is accessible through ColorDialogButton.GetRgba
            ColorDialogButton colorPicker = ColorDialogButton.New(colorDialog);

            colorBox.Append(colorLabel);
            colorBox.Append(colorPicker);

            // 
            var brightnessRow = Box.New(Orientation.Horizontal, 8);

            var brightnessLabel = Label.New("Brightness");
            brightnessLabel.SetSizeRequest(80, -1);
            brightnessLabel.SetXalign(0);

            Scale brightnessScale = Scale.NewWithRange(
                Orientation.Horizontal,
                0,
                16,
                1
            );
            brightnessScale.OnNotify += (_, __) =>
            {
                _brightness = (byte)brightnessScale.GetValue();
            };

            brightnessScale.SetValue(16);
            brightnessScale.SetHexpand(true);
            brightnessScale.SetDrawValue(true);

            brightnessRow.Append(brightnessLabel);
            brightnessRow.Append(brightnessScale);

            // 
            var speedRow = Box.New(Orientation.Horizontal, 8);

            var speedLabel = Label.New("Speed");
            speedLabel.SetSizeRequest(80, -1);
            speedLabel.SetXalign(0);

            Scale speedScale = Scale.NewWithRange(
                Orientation.Horizontal,
                0,
                16,
                1
            );

            speedScale.SetValue(8);
            speedScale.SetHexpand(true);
            speedScale.SetDrawValue(true);

            speedRow.Append(speedLabel);
            speedRow.Append(speedScale);

            // 
            var directionRow = Box.New(Orientation.Horizontal, 8);

            var directionLabel = Label.New("Direction");
            directionLabel.SetSizeRequest(80, -1);
            directionLabel.SetXalign(0);

            DropDown directionDropdown = DropDown.New(DirectionsEntries, null);
            directionDropdown.SetHexpand(true);

            directionRow.Append(directionLabel);
            directionRow.Append(directionDropdown);

            // 
            CheckButton multicolorCheck = CheckButton.NewWithLabel("Enable multicolor mode");

            // custom
            var customRow = Box.New(Orientation.Horizontal, 8);

            var customLabel = Label.New("Custom");
            customLabel.SetSizeRequest(80, -1);
            customLabel.SetXalign(0);

            Button perKeyButton = Button.NewWithLabel("Customize per-key lighting");
            perKeyButton.OnClicked += (_, _) =>
            {
                var editor = CustomEditorWindow.CreateWindow(app, win);
                editor.Present();
            };

            perKeyButton.SetHexpand(true);
            perKeyButton.SetSensitive(true);

            customRow.Append(customLabel);
            customRow.Append(perKeyButton);

            //

            lightingBox.Append(effectBox);
            lightingBox.Append(colorBox);
            lightingBox.Append(multicolorCheck);
            lightingBox.Append(brightnessRow);
            lightingBox.Append(speedRow);
            lightingBox.Append(directionRow);
            lightingBox.Append(customRow);

            lightFrame.SetChild(lightingBox);

            // bottom
            var buttonGrid = Grid.New();
            buttonGrid.SetColumnSpacing(8);
            buttonGrid.SetRowSpacing(8);

            var applyButton = Button.NewWithLabel("Apply");
            applyButton.OnClicked += async (_, __) =>
            {
                applyButton.SetSensitive(false);

                var rgb = Helpers.RgbaToHex(colorPicker.GetRgba());
                Effects.EffectsEnum selectedPreset = (Effects.EffectsEnum)presetsDropdown.GetSelected();
                bool enableMulticolor = multicolorCheck.GetActive();
                byte brightnessValue = (byte)brightnessScale.GetValue();
                byte speedValue = (byte)speedScale.GetValue();
                Effects.DirectionEnum selectedDirection = Enum.Parse<Effects.DirectionEnum>(DirectionsEntries.GetString(directionDropdown.GetSelected())!);

                try
                {
                    Effects.ApplyEffect(
                        selectedPreset,
                        rgb,
                        enableMulticolor,
                        brightnessValue,
                        speedValue,
                        selectedDirection
                    );
                }
                catch (Exception e)
                {
                    Console.WriteLine("`Effects.ApplyEffect` failed:\n\n" + e.Message + "\n\n" + e.StackTrace + "\n\n");
                }

                await Task.Delay(1000);
                applyButton.SetSensitive(true);
            };

            applyButton.SetHexpand(true);

            buttonGrid.Attach(applyButton, 0, 0, 1, 1);

            // 
            main.Append(lightFrame);
            main.Append(buttonGrid);

            var notebook = Notebook.New();
            notebook.AppendPage(main, Label.New("Lighting"));
            notebook.AppendPage(CreateGamemodePage(), Label.New("Game Mode"));
            if (Debugger.IsAttached)
            {
                notebook.AppendPage(CreateMacroPage(), Label.New("Macro"));
            }
            notebook.AppendPage(CreateGithubPage(), Label.New("About"));
            win.SetChild(notebook);

            //

            // when switching presets, this updates the enabled states of the controls
            void ToggleEnabledStates(Effects.EffectsEnum preset)
            {
                void UpdateDirectionDropdown(bool horizontal)
                {
                    while (DirectionsEntries.GetNItems() > 0)
                        DirectionsEntries.Remove(0);

                    DirectionsEntries.Append(horizontal ? "Left" : "Up");
                    DirectionsEntries.Append(horizontal ? "Right" : "Down");

                    directionDropdown.SetSelected(0);
                }

                void UpdateSensitiveState(
                    bool perKeyButtonSensitive, bool colorPickerSensitive, bool brightnessScaleSensitive,
                    bool speedScaleSensitive, bool directionDropdownSensitive, bool multicolorCheckSensitive)
                {
                    perKeyButton.SetSensitive(perKeyButtonSensitive);
                    colorPicker.SetSensitive(colorPickerSensitive);
                    brightnessScale.SetSensitive(brightnessScaleSensitive);
                    speedScale.SetSensitive(speedScaleSensitive);
                    directionDropdown.SetSensitive(directionDropdownSensitive);
                    multicolorCheck.SetSensitive(multicolorCheckSensitive);
                }

                if (preset == Effects.EffectsEnum.Custom)
                {
                    UpdateSensitiveState(true, false, true, false, false, false);
                }
                else if (preset == Effects.EffectsEnum.Disabled)
                {
                    UpdateSensitiveState(false, false, false, false, false, false);
                }
                else
                {
                    perKeyButton.SetSensitive(false);
                    switch (preset)
                    {
                        case Effects.EffectsEnum.Static:
                            UpdateSensitiveState(false, true, true, false, false, true);
                            break;
                        case Effects.EffectsEnum.SingleOn:
                        case Effects.EffectsEnum.SingleOff:
                        case Effects.EffectsEnum.Stars:
                        case Effects.EffectsEnum.Raindrops:
                        case Effects.EffectsEnum.Breathing:
                        case Effects.EffectsEnum.Spectrum:
                        case Effects.EffectsEnum.Circle:
                        case Effects.EffectsEnum.EscapeBeam:
                        case Effects.EffectsEnum.Shockwave:
                        case Effects.EffectsEnum.Explosion:
                        case Effects.EffectsEnum.SineWave:
                        case Effects.EffectsEnum.Shuttle:
                            UpdateSensitiveState(false, true, true, true, false, true);
                            break;
                        case Effects.EffectsEnum.Colourful:
                        case Effects.EffectsEnum.Neon:
                            UpdateSensitiveState(false, false, true, true, false, false);
                            break;
                        case Effects.EffectsEnum.Rainbow:
                            UpdateSensitiveState(false, true, true, true, true, true);
                            UpdateDirectionDropdown(horizontal: false);
                            break;
                        case Effects.EffectsEnum.Prismo:
                        case Effects.EffectsEnum.Escape:
                        case Effects.EffectsEnum.Wave:
                            UpdateSensitiveState(false, true, true, true, true, true);
                            UpdateDirectionDropdown(horizontal: true);
                            break;
                    }
                }
            }

            // attached to this event here because ToggleEnabledStates
            // had to be defined after the variables it references
            presetsDropdown.OnNotify += (sender, notifyArgs) =>
            {
                ToggleEnabledStates((Effects.EffectsEnum)presetsDropdown.GetSelected());
            };
            // also call it now so that the state is correct on startup 
            ToggleEnabledStates((Effects.EffectsEnum)presetsDropdown.GetSelected());

            //

            Console.WriteLine("Window Created");
            return win;
        }

        static Widget CreateGamemodePage()
        {
            var page = Box.New(Orientation.Vertical, 12);
            page.SetMarginTop(12);
            page.SetMarginBottom(12);
            page.SetMarginStart(12);
            page.SetMarginEnd(12);

            var frame = Frame.New("Game Mode");
            var options = Box.New(Orientation.Vertical, 10);
            options.SetMarginTop(12);
            options.SetMarginBottom(12);
            options.SetMarginStart(12);
            options.SetMarginEnd(12);

            var enable = CheckButton.NewWithLabel("Enable Game Mode");
            var altTab = CheckButton.NewWithLabel("Disable Alt+Tab");
            var altF4 = CheckButton.NewWithLabel("Disable Alt+F4");
            var winKey = CheckButton.NewWithLabel("Disable Win");

            var noteLabel = Label.New("Note: The following behaviour is the same as the official software's.\n" +
            "Checking \"Alt+F4\" will disable both Alt and F4.\n" +
            "Checking \"Alt+Tab\" will disable both Alt and Tab.");

            // these options only matter while game mode is on
            void SyncSensitivity()
            {
                bool on = enable.GetActive();
                altTab.SetSensitive(on);
                altF4.SetSensitive(on);
                winKey.SetSensitive(on);
            }
            enable.OnToggled += (_, _) => SyncSensitivity();
            SyncSensitivity();

            options.Append(enable);
            options.Append(altTab);
            options.Append(altF4);
            options.Append(winKey);
            options.Append(noteLabel);
            frame.SetChild(options);

            var apply = Button.NewWithLabel("Apply");
            apply.SetHexpand(true);
            apply.OnClicked += async (_, _) =>
            {
                apply.SetSensitive(false);
                try
                {
                    Effects.ApplyGamemode(
                        enable.GetActive(),
                        altTab.GetActive(),
                        altF4.GetActive(),
                        winKey.GetActive());
                }
                catch (Exception e)
                {
                    Console.WriteLine("`Effects.ApplyGamemode` failed:\n\n" + e.Message + "\n\n" + e.StackTrace + "\n\n");
                }
                await Task.Delay(1000);
                apply.SetSensitive(true);
            };

            page.Append(frame);
            page.Append(apply);
            return page;
        }

        static Widget CreateGithubPage()
        {
            var page = Box.New(Orientation.Vertical, 12);
            page.SetMarginTop(12);
            page.SetMarginBottom(12);
            page.SetMarginStart(12);
            page.SetMarginEnd(12);

            var frame = Frame.New("About");
            var options = Box.New(Orientation.Vertical, 10);
            options.SetMarginTop(12);
            options.SetMarginBottom(12);
            options.SetMarginStart(12);
            options.SetMarginEnd(12);

            var noteLabel = Label.New(
                "This software is licensed under the <b>Unlicense</b>.\n" +
                "Source code is available on GitHub at " +
                "<a href=\"https://github.com/rrivvi/thor-404-controller\">rrivvi/thor-404-controller</a>."
            );

            noteLabel.UseMarkup = true;
            noteLabel.Wrap = true;

            options.Append(noteLabel);
            frame.SetChild(options);

            page.Append(frame);
            return page;
        }

        static Widget CreateMacroPage()
        {
            var page = Box.New(Orientation.Vertical, 12);
            page.SetMarginTop(12);
            page.SetMarginBottom(12);
            page.SetMarginStart(12);
            page.SetMarginEnd(12);

            var frame = Frame.New("Macro");
            var options = Box.New(Orientation.Vertical, 10);
            options.SetMarginTop(12);
            options.SetMarginBottom(12);
            options.SetMarginStart(12);
            options.SetMarginEnd(12);

            var noteLabel = Label.New(
                "work in progress"
            );

            noteLabel.UseMarkup = true;
            noteLabel.Wrap = true;

            options.Append(noteLabel);
            frame.SetChild(options);

            page.Append(frame);
            return page;
        }
    }
}