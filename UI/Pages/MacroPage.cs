using Gtk;

namespace Thor404Controller.UI
{
    partial class MainWindow
    {
        // `library` is shared with the Keybinds tab
        static Widget CreateMacroPage(MacroLibrary library, Notebook notebook, ProfileStore profiles)
        {
            MacroItem? selected = null;

            // for ignoring selections while refreshing
            bool refreshing = false;

            int changes = 0;
            int appliedChanges = 0;
            bool isApplying = false;
            bool HasUnappliedChanges() => changes != appliedChanges;

            var page = Box.New(Orientation.Vertical, 12);
            page.SetMarginTop(12);
            page.SetMarginBottom(12);
            page.SetMarginStart(12);
            page.SetMarginEnd(12);

            var infoBox = Box.New(Orientation.Horizontal, 8);

            void UpdateInfoBox() => infoBox.SetVisible(HasUnappliedChanges());

            void MarkChanged()
            {
                changes++;
                UpdateInfoBox();
            }

            var infoLabel = Label.New("You have unapplied changes");
            infoLabel.HeightRequest = 36;
            infoLabel.SetXalign(0);
            infoLabel.AddCssClass("infobox");
            infoLabel.SetHexpand(true);

            var provider = CssProvider.New();
            provider.LoadFromString($$"""
            .infobox {
                background-color: #ff000080;
                padding-left: 10px;
            }
            """);

            infoLabel.GetStyleContext().AddProvider(provider, 1000);
            infoBox.Append(infoLabel);
            page.Append(infoBox);
            UpdateInfoBox();

            var columns = Box.New(Orientation.Horizontal, 12);
            columns.SetVexpand(true);

            // macros column
            var nameEntry = Entry.New();
            nameEntry.SetPlaceholderText("Macro name");

            var addMacro = Button.NewWithLabel("Add");
            addMacro.SetHexpand(true);
            var renameMacro = Button.NewWithLabel("Rename");
            renameMacro.SetHexpand(true);
            var deleteMacro = IconButton("user-trash-symbolic", "Delete macro");

            var macroButtons = Box.New(Orientation.Horizontal, 6);
            macroButtons.Append(addMacro);
            macroButtons.Append(renameMacro);
            macroButtons.Append(deleteMacro);

            var macroList = ListBox.New();

            var macroBox = ColumnBox();
            macroBox.Append(nameEntry);
            macroBox.Append(macroButtons);
            macroBox.Append(Scrollable(macroList));

            var macroFrame = Frame.New("Macro");
            macroFrame.SetChild(macroBox);
            macroFrame.SetSizeRequest(220, -1);

            // steps column
            var stepList = ListBox.New();

            var moveTop = IconButton("go-top-symbolic", "Move to the very top");
            var moveUp = IconButton("go-up-symbolic", "Move up");
            var moveDown = IconButton("go-down-symbolic", "Move down");
            var moveBottom = IconButton("go-bottom-symbolic", "Move to the very bottom");
            var deleteStep = IconButton("list-remove-symbolic", "Delete step");
            var clearSteps = Button.NewWithLabel("Clear All");

            var stepButtons = Box.New(Orientation.Horizontal, 6);
            stepButtons.SetHalign(Align.Center);
            foreach (var button in new[] { moveTop, moveUp, moveDown, moveBottom, deleteStep, clearSteps })
            {
                stepButtons.Append(button);
            }

            // insert row
            var inputDropdown = DropDown.NewFromStrings(MacroInput.All.Select(input => input.Name).ToArray());
            inputDropdown.SetHexpand(true);

            var stateDropdown = DropDown.NewFromStrings(["Down", "Up"]);

            var delaySpin = SpinButton.NewWithRange(0, MacroAction.MAX_DELAY_MS, 1);
            delaySpin.SetValue(5);
            var delayUnit = Label.New("ms");

            var insertStep = Button.NewWithLabel("Add step");

            var insertRow = Box.New(Orientation.Horizontal, 6);
            insertRow.Append(inputDropdown);
            insertRow.Append(stateDropdown);
            insertRow.Append(delaySpin);
            insertRow.Append(delayUnit);
            insertRow.Append(insertStep);

            var stepBox = ColumnBox();
            stepBox.Append(Scrollable(stepList));
            stepBox.Append(stepButtons);
            stepBox.Append(insertRow);

            var stepFrame = Frame.New("Steps");
            stepFrame.SetChild(stepBox);
            stepFrame.SetHexpand(true);

            columns.Append(macroFrame);
            columns.Append(stepFrame);

            // bottom
            var status = Label.New("Apply replaces ALL macros stored on the keyboard.");
            status.SetWrap(true);
            status.SetXalign(0);

            var apply = Button.NewWithLabel("Apply");
            apply.SetHexpand(true);

            page.Append(columns);
            page.Append(status);
            page.Append(apply);

            notebook.OnNotify += (_, _) =>
                {
                    if (HasUnappliedChanges() && notebook.GetCurrentPage() != notebook.PageNum(page))
                    {
                        status.SetLabel("Apply your macro changes before switching tabs.");
                        notebook.SetCurrentPage(notebook.PageNum(page));
                    }
                };

            int SelectedStep() => stepList.GetSelectedRow()?.GetIndex() ?? -1;

            void UpdateSensitivity()
            {
                bool hasMacro = selected != null;
                int step = SelectedStep();
                int count = selected?.Steps.Count ?? 0;

                renameMacro.SetSensitive(hasMacro);
                deleteMacro.SetSensitive(hasMacro);
                insertStep.SetSensitive(hasMacro);
                clearSteps.SetSensitive(count > 0);
                deleteStep.SetSensitive(step >= 0);
                moveTop.SetSensitive(step > 0);
                moveUp.SetSensitive(step > 0);
                moveDown.SetSensitive(step >= 0 && step < count - 1);
                moveBottom.SetSensitive(step >= 0 && step < count - 1);
            }

            void UpdateInsertRow()
            {
                var kind = MacroInput.All[(int)inputDropdown.GetSelected()].Kind;

                stateDropdown.SetVisible(kind == MacroInputKindEnum.KeyOrMouse);
                delaySpin.SetVisible(kind == MacroInputKindEnum.Delay);
                delayUnit.SetVisible(kind == MacroInputKindEnum.Delay);
            }

            void RefreshSteps(int select = -1)
            {
                refreshing = true;
                Fill(stepList, selected?.Steps.Select(MacroInput.ToString) ?? [], select);
                refreshing = false;
                UpdateSensitivity();
            }

            void RefreshMacros()
            {
                refreshing = true;
                int index = library.Macros.ToList().FindIndex(macro => macro == selected);
                Fill(macroList, library.Macros.Select(macro => macro.Name), index);
                refreshing = false;
                RefreshSteps();
            }

            void TryExecuteAction(Action action)
            {
                try
                {
                    action();
                    MarkChanged();
                    status.SetLabel("Apply replaces ALL macros stored on the keyboard.");
                }
                catch (Exception e)
                {
                    status.SetLabel("Error: " + e.Message);
                }
            }

            void AddMacro() => TryExecuteAction(() =>
            {
                selected = library.Add(nameEntry.GetBuffer().GetText());
                RefreshMacros();
            });

            void InsertStep() => TryExecuteAction(() =>
            {
                if (selected == null)
                {
                    return;
                }

                MacroInput input = MacroInput.All[(int)inputDropdown.GetSelected()];

                MacroAction[] actions = input.Kind switch
                {
                    MacroInputKindEnum.Delay => [MacroAction.Delay(delaySpin.GetValueAsInt())],
                    MacroInputKindEnum.Wheel => [input.Create!(false)],
                    _ => stateDropdown.GetSelected() switch
                    {
                        0 => [input.Create!(true)],
                        _ => [input.Create!(false)],
                    },
                };

                // below the selected step, or at the end
                int current = SelectedStep();
                int at = current >= 0 ? current + 1 : selected.Steps.Count;

                RefreshSteps(selected.Insert(at, actions));
            });

            void MoveSelected(Func<int, int> target)
            {
                int from = SelectedStep();

                if (selected != null && from >= 0)
                {
                    RefreshSteps(selected.Move(from, target(from)));
                    MarkChanged();
                }
            }

            addMacro.OnClicked += (_, _) => AddMacro();
            nameEntry.OnActivate += (_, _) => AddMacro();

            renameMacro.OnClicked += (_, _) => TryExecuteAction(() =>
            {
                if (selected == null)
                    return;

                library.Rename(selected, nameEntry.GetBuffer().GetText());
                RefreshMacros();
            });

            deleteMacro.OnClicked += (_, _) =>
            {
                if (selected == null)
                    return;

                library.Remove(selected);
                MarkChanged();
                selected = null;
                RefreshMacros();
            };

            macroList.OnRowSelected += (_, _) =>
            {
                if (refreshing)
                    return;

                int index = macroList.GetSelectedRow()?.GetIndex() ?? -1;
                selected = index >= 0 ? library.Macros[index] : null;
                nameEntry.GetBuffer().SetText(selected?.Name ?? "", -1);
                RefreshSteps();
            };

            stepList.OnRowSelected += (_, _) =>
            {
                if (!refreshing)
                    UpdateSensitivity();
            };

            moveTop.OnClicked += (_, _) => MoveSelected(_ => 0);
            moveUp.OnClicked += (_, _) => MoveSelected(index => index - 1);
            moveDown.OnClicked += (_, _) => MoveSelected(index => index + 1);
            moveBottom.OnClicked += (_, _) => MoveSelected(_ => int.MaxValue);

            deleteStep.OnClicked += (_, _) =>
            {
                int index = SelectedStep();

                if (selected == null || index < 0)
                    return;

                selected.RemoveAt(index);
                MarkChanged();
                RefreshSteps(Math.Min(index, selected.Steps.Count - 1));
            };

            clearSteps.OnClicked += (_, _) =>
            {
                if (selected != null && selected.Steps.Count > 0)
                {
                    selected.Clear();
                    MarkChanged();
                }
                RefreshSteps();
            };

            insertStep.OnClicked += (_, _) => InsertStep();
            inputDropdown.OnNotify += (_, _) => UpdateInsertRow();

            profiles.CanSwitchProfile = () =>
            {
                if (!isApplying && !HasUnappliedChanges())
                {
                    return true;
                }

                status.SetLabel(isApplying
                    ? "Wait for the macro operation to finish before switching profiles."
                    : "Apply your macro changes before switching profiles.");
                return false;
            };

            void LoadProfile()
            {
                selected = null;
                nameEntry.GetBuffer().SetText("", -1);
                changes = 0;
                appliedChanges = 0;
                library.Replace(profiles.Current.Macros);
                RefreshMacros();
                UpdateInfoBox();
                status.SetLabel("Apply replaces ALL macros stored on the keyboard.");
            }

            profiles.ProfileChanged += LoadProfile;
            LoadProfile();

            apply.OnClicked += async (_, _) =>
            {
                isApplying = true;
                apply.SetSensitive(false);
                status.SetLabel("Applying...");

                try
                {
                    int applyingChanges = changes;
                    var macros = library.ToDictionary();
                    var applyingProfileMacros = library.Export();
                    // run outside ui thread
                    await Task.Run(() => Effects.ApplyMacro(macros));
                    appliedChanges = applyingChanges;
                    UpdateInfoBox();
                    profiles.Current.Macros = applyingProfileMacros;
                    try
                    {
                        profiles.Save();
                        status.SetLabel("Macros applied.");
                    }
                    catch (Exception e)
                    {
                        status.SetLabel("Warning: Macros applied, but the profile could not be saved: " + e.Message);
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("`Effects.ApplyMacro` failed:\n\n" + e.Message + "\n\n" + e.StackTrace + "\n\n");
                    status.SetLabel("Error: " + e.Message);
                }

                isApplying = false;
                await Task.Delay(1000);
                apply.SetSensitive(true);
            };

            UpdateInsertRow();
            UpdateSensitivity();
            return page;
        }

        private static Box ColumnBox()
        {
            var box = Box.New(Orientation.Vertical, 8);
            box.SetMarginTop(8);
            box.SetMarginBottom(8);
            box.SetMarginStart(8);
            box.SetMarginEnd(8);
            return box;
        }

        private static ScrolledWindow Scrollable(Widget child)
        {
            var scroller = ScrolledWindow.New();
            scroller.SetChild(child);
            scroller.SetVexpand(true);
            scroller.SetHasFrame(true);
            scroller.SetMinContentHeight(180);
            return scroller;
        }

        private static Button IconButton(string iconName, string tooltip)
        {
            var button = Button.NewFromIconName(iconName);
            button.SetTooltipText(tooltip);
            return button;
        }

        private static void Fill(ListBox list, IEnumerable<string> texts, int select)
        {
            while (list.GetRowAtIndex(0) is { } row)
            {
                list.Remove(row);
            }

            foreach (string text in texts)
            {
                var label = Label.New(text);
                label.SetXalign(0);
                label.SetMarginStart(6);
                list.Append(label);
            }

            if (select >= 0)
            {
                list.SelectRow(list.GetRowAtIndex(select));
            }
        }
    }
}
