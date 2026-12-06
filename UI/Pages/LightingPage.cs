using Gtk;

namespace Thor404Controller.UI
{
    partial class MainWindow
    {
        static Widget CreateLightingPage(Application app, Window? win, ProfileStore profiles)
        {
            // 
            var page = Box.New(Orientation.Vertical, 12);
            page.SetMarginTop(12);
            page.SetMarginBottom(12);
            page.SetMarginStart(12);
            page.SetMarginEnd(12);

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
            colorBox.Append(multicolorCheck);

            // custom
            var customRow = Box.New(Orientation.Horizontal, 8);

            var customLabel = Label.New("Custom");
            customLabel.SetSizeRequest(80, -1);
            customLabel.SetXalign(0);

            Button perKeyButton = Button.NewWithLabel("Customize per-key lighting");
            perKeyButton.OnClicked += (_, _) =>
            {
                var editor = CustomEditorWindow.CreateWindow(app, win, profiles);
                editor.Present();
            };

            perKeyButton.SetHexpand(true);
            perKeyButton.SetSensitive(true);

            customRow.Append(customLabel);
            customRow.Append(perKeyButton);

            //

            lightingBox.Append(effectBox);
            lightingBox.Append(colorBox);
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

                bool applied = false;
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
                    applied = true;
                }
                catch (Exception e)
                {
                    Console.WriteLine("`Effects.ApplyEffect` failed:\n\n" + e.Message + "\n\n" + e.StackTrace + "\n\n");
                }

                if (applied)
                {
                    profiles.Current.Lighting = new LightingProfile
                    {
                        Effect = (int)selectedPreset,
                        Color = rgb,
                        Multicolor = enableMulticolor,
                        Brightness = brightnessValue,
                        Speed = speedValue,
                        Direction = (int)selectedDirection
                    };

                    _brightness = brightnessValue;
                    
                    try
                    {
                        profiles.Save();
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("Could not save profile after applying lighting: " + e.Message);
                    }
                }

                await Task.Delay(1000);
                applyButton.SetSensitive(true);
            };

            applyButton.SetHexpand(true);

            buttonGrid.Attach(applyButton, 0, 0, 1, 1);

            // 
            page.Append(lightFrame);
            page.Append(buttonGrid);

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

            void LoadProfile()
            {
                LightingProfile settings = profiles.Current.Lighting;
                var effect = Enum.IsDefined(typeof(Effects.EffectsEnum), settings.Effect)
                    ? (Effects.EffectsEnum)settings.Effect
                    : Effects.EffectsEnum.Disabled;

                presetsDropdown.SetSelected((uint)effect);

                string color = settings.Color is { Length: 6 } savedColor && savedColor.All(Uri.IsHexDigit)
                    ? savedColor
                    : "000000";
                using var rgba = new Gdk.RGBA
                {
                    Red = Convert.ToByte(color.Substring(0, 2), 16) / 255f,
                    Green = Convert.ToByte(color.Substring(2, 2), 16) / 255f,
                    Blue = Convert.ToByte(color.Substring(4, 2), 16) / 255f,
                    Alpha = 1f
                };
                colorPicker.SetRgba(rgba);

                multicolorCheck.SetActive(settings.Multicolor);
                brightnessScale.SetValue(Math.Clamp(settings.Brightness, 0, 16));
                _brightness = (byte)brightnessScale.GetValue();
                speedScale.SetValue(Math.Clamp(settings.Speed, 0, 16));

                ToggleEnabledStates(effect);

                string desiredDirection = settings.Direction is >= 0 and <= 3
                    ? ((Effects.DirectionEnum)settings.Direction).ToString()
                    : Effects.DirectionEnum.Left.ToString();
                    
                if (DirectionsEntries.GetString(0) == desiredDirection)
                {
                    directionDropdown.SetSelected(0);
                }
                else if (DirectionsEntries.GetString(1) == desiredDirection)
                {
                    directionDropdown.SetSelected(1);
                }
                else
                {
                    directionDropdown.SetSelected(0);
                }

                Program.customColorsPairs = new Dictionary<string, string>(profiles.Current.CustomColors);
            }

            profiles.ProfileChanged += LoadProfile;
            // also call it now so that the state is correct on startup 
            LoadProfile();

            //

            return page;
        }
    }
}
