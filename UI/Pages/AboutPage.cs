using Gtk;

namespace Thor404Controller.UI
{
    partial class MainWindow
    {
        static Widget CreateAboutPage()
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
                "<a href=\"https://github.com/rrivvi/thor-404-controller\">rrivvi/thor-404-controller</a>\n\nMade with love in Poland -rrivvi."
            );

            noteLabel.SetXalign(0);
            noteLabel.UseMarkup = true;
            noteLabel.Wrap = true;

            options.Append(noteLabel);
            frame.SetChild(options);

            page.Append(frame);
            return page;
        }
    }
}
