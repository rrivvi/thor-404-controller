using HidSharp;

namespace Thor404Controller
{
    partial class Usb
    {
        public const int VENDOR_ID = 0x331A;
        public static readonly int[] PRODUCT_IDs = [0x501C];

        public const string UDEV_RULE_FILE = "/etc/udev/rules.d/70-thor404.rules";

        public static readonly string UDEV_RULE = string.Join("\n", PRODUCT_IDs.Select(productId =>
            $"KERNEL==\"hidraw*\", SUBSYSTEM==\"hidraw\", ATTRS{{idVendor}}==\"{VENDOR_ID:x4}\", ATTRS{{idProduct}}==\"{productId:x4}\", TAG+=\"uaccess\""));

        // command ran by user to add the rule
        public static readonly string UDEV_INSTALL_COMMAND =
            $"echo '{UDEV_RULE}' | sudo tee {UDEV_RULE_FILE} > /dev/null && sudo udevadm control --reload-rules && sudo udevadm trigger";

        public static readonly string[] EFFECT_HANDSHAKE_PACKETS = {
            "04020000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
            "04190000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
            "04130000000000001200000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000"
        };

        public static readonly string[] GAMEMODE_HANDSHAKE_PACKETS = {
            "04ab0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
            "04020000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
            "04020000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
            "04170000000000000100000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000"
        };

        public static readonly string MACRO_BEGIN_PACKET = "04ab" + new string('0', 124);

        public static readonly string RANDOM_PACKET = "dfbf0a53280af765a8a9fcef7c1441cd22a44db48b53c11571c44644eb83c4d93f8dd557f713790b377b0b374da873708a7b9e4550992b216d6f6773a7747c0b";

        // ends both the macro handshake and the macro data
        public static readonly string MACRO_APPLY_PACKET = "0402" + new string('0', 124);

        public static readonly string[] COMMON_PREFIX_PACKETS = {
            "01ff00000000000000100c000000aa55020000ff0000000001100c000000aa55030000ff0000000001100c000000aa55040000ff0000000001100c000000aa55",
            "050000ff0000000001100c000000aa55060000ff0000000000100c000000aa55075affff0000000000100c000000aa55080000ff0000000000100c000000aa55",
            "090000ff0000000001100c030000aa550a0000ff0000000001100c030000aa550b0000ff0000000001100c000000aa550c0000ff0000000001100c000000aa55",
            "0d0000ff0000000001100c000000aa550e0000ff0000000001100c000000aa550f0000ff0000000001100c000000aa55100000ff0000000001100c000000aa55",
            "110000ff0000000001100c000000aa55120000ff0000000001100c000000aa55130000ff0000000001100c000000aa558000000000000000001000000000aa55",
            new string('0', 128),
            new string('0', 128),
            new string('0', 128),
        };

        // custom mode per key
        public static readonly string[] COMMON_FRAME_PACKETS = {
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
            string.Concat(Enumerable.Repeat("80000000", 16)),
        };

        public static readonly string[] EFFECT_FINALIZE_PACKETS = {
            "04020000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
            "04f00000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000",
        };

        public static readonly string[] GAMEMODE_FINALIZE_PACKETS = {
            "04020000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000"
        };

        internal static HidDevice? TryGetHidDevice()
        {
            try
            {
                return EnumerateHidDevices()
                    .FirstOrDefault(d => d.GetMaxFeatureReportLength() == 65); // 64 + 1, otherwise it sometimes selects the wrong device
            }
            catch
            {
                return null;
            }
        }

        // without the udev rule, trying to get the device would return null,
        // so just see if the device is listed in the reported devices instead
        internal static List<HidDevice> GetCandidateHidDevices()
        {
            try
            {
                return EnumerateHidDevices().ToList();
            }
            catch
            {
                return new List<HidDevice>();
            }
        }

        private static IEnumerable<HidDevice> EnumerateHidDevices() => PRODUCT_IDs.SelectMany(productId => DeviceList.Local.GetHidDevices(VENDOR_ID, productId));

        internal static bool CanOpenHidDevice(HidDevice device)
        {
            try
            {
                using var stream = device.Open();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}