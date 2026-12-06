using Gtk;

namespace Thor404Controller.UI
{
    partial class MainWindow
    {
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
            noteLabel.SetXalign(0);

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
    }
}
