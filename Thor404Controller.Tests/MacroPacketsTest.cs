using NUnit.Framework;

namespace Thor404Controller.Tests
{
    [TestFixture]
    public class MacroPacketsTest
    {
        private static string Zeros(int count) => new('0', count);

        // zero padded 64 byte packet
        private static string Pad(string hex) => hex.PadRight(128, '0');

        private static readonly string EndPacket = Zeros(124) + "aa55";

        private static List<string> BuildSingle(int slot, params MacroAction[] actions) => Packet.BuildMacroPacket(new Dictionary<int, IReadOnlyList<MacroAction>> { [slot] = actions });

        private static MacroAction[] Delays(int count) => Enumerable.Repeat(MacroAction.Delay(1), count).ToArray();

        [Test]
        public void KeyPressMacro()
        {
            var packets = BuildSingle(0,
                MacroAction.Key(0x04, true),
                MacroAction.Delay(50),
                MacroAction.Key(0x04, false));

            Assert.That(packets, Has.Count.EqualTo(8));
            Assert.That(packets, Has.All.Length.EqualTo(128));
            Assert.That(packets[0], Is.EqualTo(Pad("90010000")));
            Assert.That(packets[6], Is.EqualTo(Pad(Zeros(32) + "0300000000000000" + "000004b0" + "32000050" + "00000430")));
            Assert.That(packets[7], Is.EqualTo(EndPacket));
        }

        // large delays
        [Test]
        public void LargeDelaysInSecondSlot()
        {
            var packets = BuildSingle(1,
                MacroAction.Delay(65535),
                MacroAction.Delay(65536),
                MacroAction.Delay(131072),
                MacroAction.Delay(131073));

            Assert.That(packets, Has.Count.EqualTo(8));
            Assert.That(packets[0], Is.EqualTo(Pad("0000000090010000")));
            Assert.That(packets[6], Is.EqualTo(Pad(Zeros(32) + "0400000000000000" + "ffff0050" + "00000150" + "00000250" + "01000250")));
        }

        [Test]
        public void MultipleMacrosArePackedInSlotOrder()
        {
            var packets = Packet.BuildMacroPacket(new Dictionary<int, IReadOnlyList<MacroAction>>
            {
                // specially out of order
                [3] = [MacroAction.Mouse(MacroAction.MouseButtonEnum.Key4, false), MacroAction.Delay(4444)],
                [0] = [MacroAction.Mouse(MacroAction.MouseButtonEnum.Left, true), MacroAction.Delay(20)],
                [2] = [MacroAction.Mouse(MacroAction.MouseButtonEnum.Middle, true), MacroAction.Delay(8888)],
                [1] = [MacroAction.Mouse(MacroAction.MouseButtonEnum.Right, false), MacroAction.Delay(99999999)],
            });

            Assert.That(packets, Has.Count.EqualTo(9));
            Assert.That(packets[0], Is.EqualTo(Pad("90010000a0010000b0010000c0010000")));
            Assert.That(packets[6], Is.EqualTo(Pad(Zeros(32)
                + "0200000000000000" + "00000190" + "14000050"
                + "0200000000000000" + "00000210" + "ffe0f555"
                + "0200000000000000" + "00000490" + "b8220050")));
            Assert.That(packets[7], Is.EqualTo(Pad("0200000000000000" + "00000810" + "5c110050")));
            Assert.That(packets[8], Is.EqualTo(EndPacket));
        }

        [Test]
        public void WheelDirections()
        {
            Assert.That(MacroAction.Wheel(MacroAction.WheelEnum.Up).Value, Is.EqualTo(0x20010000u));
            Assert.That(MacroAction.Wheel(MacroAction.WheelEnum.Down).Value, Is.EqualTo(0x20FF0000u));
        }

        [Test]
        public void NoMacrosGivesAnEmptyTable()
        {
            var packets = Packet.BuildMacroPacket(new Dictionary<int, IReadOnlyList<MacroAction>>());

            Assert.That(packets, Is.EqualTo(Enumerable.Repeat(Zeros(128), 7).Append(EndPacket)));
        }

        [TestCase(10, 8)] // 448 bytes
        [TestCase(11, 9)] // 452 bytes
        [TestCase(1000, 70)]
        public void PacketCount(int actions, int expected)
        {
            Assert.That(BuildSingle(0, Delays(actions)), Has.Count.EqualTo(expected));
        }

        [TestCase(-1)]
        [TestCase(100)]
        public void BadSlotThrows(int slot)
        {
            Assert.Throws<ArgumentException>(() => BuildSingle(slot, Delays(1)));
        }

        [Test]
        public void TooManyActionsThrows()
        {
            Assert.Throws<ArgumentException>(() => BuildSingle(0, Delays(1001)));
        }

        [Test]
        public void TooLargeInTotalThrows()
        {
            var macros = Enumerable.Range(0, 5)
                .ToDictionary(slot => slot, _ => (IReadOnlyList<MacroAction>)Delays(1000));

            Assert.Throws<ArgumentException>(() => Packet.BuildMacroPacket(macros));
        }

        [TestCase(-1)]
        [TestCase(MacroAction.MAX_DELAY_MS + 1)]
        public void DelayOutOfRangeThrows(int milliseconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MacroAction.Delay(milliseconds));
        }

        [TestCase(8, "08")]
        [TestCase(48, "30")]
        public void CommandPacket(int count, string countHex)
        {
            Assert.That(Packet.BuildMacroCommandPacket(count), Is.EqualTo(Pad("0415000000000000" + countHex)));
        }
    }
}