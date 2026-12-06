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
            win.SetResizable(true);

            // before the actual gui is shown to the user,
            // run checks for permissions, device, etc.
            await RunChecks(win);
            Console.WriteLine("Checks passed, now creating the GUI");

            var macroLibrary = new MacroLibrary();
            var notebook = Notebook.New();
            notebook.AppendPage(CreateLightingPage(app, win), Label.New("Lighting"));
            notebook.AppendPage(CreateGamemodePage(), Label.New("Game Mode"));
            notebook.AppendPage(CreateKeybindsPage(macroLibrary), Label.New("Keybinds"));
            notebook.AppendPage(CreateMacroPage(macroLibrary, notebook), Label.New("Macro"));
            notebook.AppendPage(CreateAboutPage(), Label.New("About"));
            win.SetChild(notebook);

            Console.WriteLine("Window Created");
            return win;
        }
    }
}