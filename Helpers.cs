namespace Thor404Controller
{
    partial class Helpers
    {
        internal struct StartupIssue
        {
            public string Title, Description, BtnText;
            public StartupIssueEnum Id;

            public StartupIssue(StartupIssueEnum id, string title, string description, string buttonText) : this()
            {
                this.Id = id;
                this.Title = title;
                this.Description = description;
                this.BtnText = buttonText;
            }

            public override readonly string ToString()
            {
                return string.Join('\n', [Id.ToString(), Title, Description, BtnText]);
            }
        }

        internal enum StartupIssueEnum
        {
            Permissions,
            DeviceNotFound
        }

        public static string RgbaToHex(Gdk.RGBA rgba)
        {
            var r = (byte)Math.Round(rgba.Red * 255);
            var g = (byte)Math.Round(rgba.Green * 255);
            var b = (byte)Math.Round(rgba.Blue * 255);

            return $"{r:X2}{g:X2}{b:X2}";
        }
    }
}