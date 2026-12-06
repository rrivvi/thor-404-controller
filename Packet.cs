using System.Buffers.Binary;
using HidSharp;
using Newtonsoft.Json.Linq;

namespace Thor404Controller
{
    partial class Packet
    {
        public static string BuildEffectPacket(
            Effects.EffectsEnum effectId,
            string rgb,
            bool multicolor,
            int brightness,
            int speed,
            Effects.DirectionEnum direction)
        {
            brightness = Math.Clamp(brightness, 1, 16);
            speed = Math.Clamp(speed, 1, 16);

            byte r = Convert.ToByte(rgb.Substring(0, 2), 16);
            byte g = Convert.ToByte(rgb.Substring(2, 2), 16);
            byte b = Convert.ToByte(rgb.Substring(4, 2), 16);

            byte[] packet = new byte[64];

            packet[0] = (byte)effectId;
            packet[1] = r;
            packet[2] = g;
            packet[3] = b;

            packet[8] = multicolor ? (byte)0x01 : (byte)0x00;
            packet[9] = (byte)brightness;
            packet[10] = (byte)speed;
            packet[11] = (byte)direction;

            packet[14] = 0xAA;
            packet[15] = 0x55;

            return Convert.ToHexString(packet).ToLower();
        }

        public static string BuildGamemodePacket(
            bool enableGamemode,
            bool disableAltTab,
            bool disableAltF4,
            bool disableWin)
        {
            byte[] packet = new byte[64];

            packet[0] = 0x0a;
            packet[1] = enableGamemode ? (byte)0x01 : (byte)0x00;
            packet[2] = disableAltTab ? (byte)0x01 : (byte)0x00;
            packet[3] = disableAltF4 ? (byte)0x01 : (byte)0x00;
            packet[4] = disableWin ? (byte)0x01 : (byte)0x00;

            packet[62] = 0xAA;
            packet[63] = 0x55;

            return Convert.ToHexString(packet).ToLower();
        }

        // i don't know the actual limits for these, but these seem to be safe boudnaries
        public const int MACRO_SLOTS = 100; // *4=400
        public const int MACRO_MAX_ACTIONS = 1000;
        private const int MACRO_MAX_PACKETS = 255;
        private const int PACKET_SIZE = 64;

        public static List<string> BuildMacroPacket(
            IReadOnlyDictionary<int, IReadOnlyList<MacroAction>> macros)
        {
            const int tableSize = MACRO_SLOTS * 4;
            const int headerSize = 8;

            var used = macros
                .Where(macro => macro.Value.Count > 0)
                .OrderBy(macro => macro.Key)
                .ToList();

            foreach (var (slot, actions) in used)
            {
                if (slot < 0 || slot >= MACRO_SLOTS)
                {
                    throw new ArgumentException($"BuildMacroPacket BAD SLOT: {slot}");
                }

                if (actions.Count > MACRO_MAX_ACTIONS)
                {
                    throw new ArgumentException($"BuildMacroPacket: slot {slot} has more than {MACRO_MAX_ACTIONS} actions");
                }
            }

            int length = tableSize + used.Sum(macro => headerSize + macro.Value.Count * 4);

            // matches every capture: enough packets for the data, plus one
            int packetCount = (length + PACKET_SIZE - 1) / PACKET_SIZE + 1;

            if (packetCount > MACRO_MAX_PACKETS)
            {
                throw new ArgumentException("BuildMacroPacket: macros are too large in total");
            }

            byte[] block = new byte[packetCount * PACKET_SIZE];
            int offset = tableSize;

            void Write(int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(at), value);

            foreach (var (slot, actions) in used)
            {
                Write(slot * 4, (uint)offset);
                Write(offset, (uint)actions.Count);
                offset += headerSize;

                foreach (MacroAction action in actions)
                {
                    Write(offset, action.Value);
                    offset += 4;
                }
            }

            block[^2] = 0xAA;
            block[^1] = 0x55;

            return block
                .Chunk(PACKET_SIZE)
                .Select(chunk => Convert.ToHexString(chunk).ToLower())
                .ToList();
        }

        public static string BuildMacroCommandPacket(int packetCount) => BuildTableCommandPacket(0x15, packetCount);

        // indexed just like leds
        public const int KEYBIND_SLOTS = 128;

        // appears to be fixed size
        private const int KEYBIND_PACKETS = 10;

        // whole keymap is 4 bytes per key, and zeroes for the unbound keys
        public static List<string> BuildKeybindPacket(
            IReadOnlyDictionary<int, Keybind> keybinds)
        {
            byte[] block = new byte[KEYBIND_PACKETS * PACKET_SIZE];

            foreach (var (slot, keybind) in keybinds)
            {
                if (slot < 0 || slot >= KEYBIND_SLOTS)
                {
                    throw new ArgumentException($"BuildKeybindPacket BAD SLOT: {slot}");
                }

                keybind.ToBytes().CopyTo(block, slot * 4);
            }

            block[^2] = 0xAA;
            block[^1] = 0x55;

            return block
                .Chunk(PACKET_SIZE)
                .Select(chunk => Convert.ToHexString(chunk).ToLower())
                .ToList();
        }

        public static string BuildKeybindCommandPacket(int packetCount) => BuildTableCommandPacket(0x11, packetCount);

        // tells how many data packets follow. same for macros and keybinds apart from the command
        private static string BuildTableCommandPacket(byte command, int packetCount)
        {
            byte[] packet = new byte[PACKET_SIZE];

            packet[0] = 0x04;
            packet[1] = command;
            packet[8] = checked((byte)packetCount);

            return Convert.ToHexString(packet).ToLower();
        }

        // constructs the repeating 80RRGGBB per-key hex
        public static List<string> BuildCustomFramePackets(
        JObject keymap,
        Dictionary<string, string> keyColors)
        {
            // in case there's no entry in the dictionary, don't light up the key (black)
            string fallbackRgb = "000000";

            List<byte[]> rows = Enumerable.Range(0, 9)
                .Select(_ => Enumerable.Repeat((byte)0x80, 1)
                    .Concat(new byte[3])
                    .ToArray())
                .Select(block =>
                {
                    byte[] row = new byte[64];

                    for (int i = 0; i < 16; i++)
                    {
                        Array.Copy(block, 0, row, i * 4, 4);
                    }

                    return row;
                })
                .ToList();

            byte[] PackFor(string keyName)
            {
                string rgb = ValidateRgb(
                    keyColors.TryGetValue(keyName, out var value)
                        ? value
                        : fallbackRgb
                );

                return Convert.FromHexString("80" + rgb);
            }

            JObject keys = (JObject)keymap["keys"]!;

            foreach (var key in keys)
            {
                string keyName = key.Key;
                JObject info = (JObject)key.Value!;

                List<JToken> blocks = new();

                if (info["capture"] != null)
                {
                    blocks.Add(info["capture"]!);
                }

                if (info["extra_dwords"] is JArray extras)
                {
                    blocks.AddRange(extras);
                }

                foreach (JObject block in blocks)
                {
                    int? line = block["line"]?.Value<int>();
                    int? dword = block["dword"]?.Value<int>();

                    if (line == null || dword == null)
                    {
                        continue;
                    }

                    int rowIndex = line.Value - 12;

                    if (rowIndex >= 0 && rowIndex < 8 &&
                        dword.Value >= 0 && dword.Value < 16)
                    {
                        byte[] packed = PackFor(keyName);

                        Array.Copy(
                            packed,
                            0,
                            rows[rowIndex],
                            dword.Value * 4,
                            4
                        );
                    }
                }
            }

            return rows.Select(row => Convert.ToHexString(row).ToLower()).ToList();
        }

        private static string ValidateRgb(string rgb)
        {
            if (string.IsNullOrWhiteSpace(rgb))
            {
                throw new ArgumentException("ValidateRgb EMPTY VALUE.");
            }

            rgb = rgb.Trim().TrimStart('#');

            if (rgb.Length != 6 || !System.Text.RegularExpressions.Regex.IsMatch(rgb, "^[0-9A-Fa-f]{6}$"))
            {
                throw new ArgumentException($"ValidateRgb BAD VALUE: {rgb}");
            }

            return rgb.ToUpper();
        }

        // sends but also returns the response, errors arent ignored
        public static byte[] SendCommand(HidStream stream, string payloadHex)
        {
            SendData(stream, payloadHex);
            Thread.Sleep(10);

            // strace output showed that hidsharp was asking for one byte less when applying macros and it was failing with an EOVERFLOW, hence the "+2" instead of "+1"
            byte[] response = new byte[PACKET_SIZE + 2];
            stream.GetFeature(response);

            return ParseReply(response, Convert.FromHexString(payloadHex));
        }

        // finds the reply in a GetFeature buffer and checks if keyboard acknowledged it
        public static byte[] ParseReply(byte[] response, byte[] sent)
        {
            // responses echo the command and change byte 3 to 1
            foreach (int start in new[] { 1, 2 })
            {
                byte[] reply = response.AsSpan(start, PACKET_SIZE).ToArray();

                if (reply[0] == sent[0] && reply[1] == sent[1] && reply[3] == 0x01)
                {
                    return reply;
                }
            }

            throw new IOException(
                $"keyboard rejected command {Convert.ToHexString(sent, 0, 2).ToLower()}, " +
                $"reply: {Convert.ToHexString(response, 0, 12).ToLower()}");
        }

        // sends a packet without asking for a reply
        public static void SendData(HidStream stream, string payloadHex)
        {
            byte[] payload = Convert.FromHexString(payloadHex);

            // 64 + 1
            byte[] buffer = new byte[payload.Length + 1];

            Array.Copy(payload, 0, buffer, 1, payload.Length);

            // Console.WriteLine(payloadHex);

            stream.SetFeature(buffer);
        }

        public static void SendPacket(HidStream stream, string payloadHex)
        {
            byte[] payload = Convert.FromHexString(payloadHex);

            // 64 + 1
            byte[] buffer = new byte[payload.Length + 1];

            buffer[0] = 0x00;
            Array.Copy(payload, 0, buffer, 1, payload.Length);

            // Console.WriteLine("max feature report len: " + stream.Device.GetMaxFeatureReportLength());
            // Console.WriteLine(payloadHex);
            // Console.WriteLine(buffer.Length);
            // Console.WriteLine();

            stream.SetFeature(buffer);

            try
            {
                byte[] response = new byte[65];
                stream.GetFeature(response);
            }
            catch
            {
            }
        }
    };
}