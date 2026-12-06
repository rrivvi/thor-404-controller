namespace Thor404Controller.Tests
{
    [TestFixture]
    public class KeybindsTest
    {
        private static byte[] Table(IReadOnlyDictionary<int, Keybind> keybinds) => Convert.FromHexString(string.Concat(Packet.BuildKeybindPacket(keybinds)));

        private static byte[] TableEntry(string key, KeybindSpec spec, MacroLibrary? library = null)
        {
            var set = new KeybindSet();
            set.Set(key, spec);

            var keybinds = set.ToDictionary(library ?? new MacroLibrary());
            return Table(keybinds).AsSpan(KeybindSet.KeyIndex(key) * 4, 4).ToArray();
        }

        // Bind A to Right Click, Mid Click, Key 4, Key 5
        [TestCase(1, new byte[] { 0x01, 0x01, 0x02, 0x00 })]
        [TestCase(2, new byte[] { 0x01, 0x01, 0x04, 0x00 })]
        [TestCase(4, new byte[] { 0x01, 0x01, 0x10, 0x00 })]
        public void MouseButtons(int index, byte[] expected) => Assert.That(TableEntry("a", KeybindSpec.MouseFunctions[index]), Is.EqualTo(expected));

        [Test]
        public void LeftClick() => Assert.That(TableEntry("a", KeybindSpec.MouseFunctions[0]), Is.EqualTo(new byte[] { 0x01, 0x01, 0x01, 0x00 }));

        // Bind P to Scroll Up, then Scroll Down
        [Test]
        public void Wheel()
        {
            Assert.That(TableEntry("p", KeybindSpec.MouseFunctions[5]), Is.EqualTo(new byte[] { 0x01, 0x03, 0x01, 0x00 }));
            Assert.That(TableEntry("p", KeybindSpec.MouseFunctions[6]), Is.EqualTo(new byte[] { 0x01, 0x03, 0xFF, 0x00 }));
        }

        // Bind A to Mute, Play/Pause,, Previous, Next, Stop, Homepage, This PC
        [TestCase(2, new byte[] { 0x03, 0xE2, 0x00, 0x00 })]
        [TestCase(3, new byte[] { 0x03, 0xCD, 0x00, 0x00 })]
        [TestCase(4, new byte[] { 0x03, 0xB6, 0x00, 0x00 })]
        [TestCase(5, new byte[] { 0x03, 0xB5, 0x00, 0x00 })]
        [TestCase(6, new byte[] { 0x03, 0xB7, 0x00, 0x00 })]
        [TestCase(7, new byte[] { 0x03, 0x23, 0x02, 0x00 })]
        [TestCase(8, new byte[] { 0x03, 0x94, 0x01, 0x00 })]
        public void MultimediaKeys(int index, byte[] expected) => Assert.That(TableEntry("a", KeybindSpec.Multimedia[index]), Is.EqualTo(expected));

        // Bind A to Switch Application, Shut Down Application, Cut, Copy, Paste
        [TestCase(3, new byte[] { 0x02, 0x04, 0x2B, 0x00 })]
        [TestCase(4, new byte[] { 0x02, 0x04, 0x3D, 0x00 })]
        [TestCase(5, new byte[] { 0x02, 0x01, 0x1B, 0x00 })]
        [TestCase(6, new byte[] { 0x02, 0x01, 0x06, 0x00 })]
        [TestCase(7, new byte[] { 0x02, 0x01, 0x19, 0x00 })]
        public void WindowsHotkeys(int index, byte[] expected) => Assert.That(TableEntry("a", KeybindSpec.WindowsHotkeys[index]), Is.EqualTo(expected));

        // Bind K to Left Shift
        [Test]
        public void ModifierAsKeyKeyboard() => Assert.That(TableEntry("k", KeybindSpec.Keyboard("Left Shift", 0xE1)), Is.EqualTo(new byte[] { 0x02, 0x02, 0x00, 0x00 }));

        // Bind L to LCtrl+V, unused keys should be zero
        [Test]
        public void ComboKeyWithTwoEntries() => Assert.That(
            TableEntry("l", KeybindSpec.Combo([("Left Ctrl", 0xE0), ("V", 0x19)])),
            Is.EqualTo(new byte[] { 0x07, 0xE0, 0x19, 0x00 }));

        [Test]
        public void SecondMacroOnA()
        {
            var library = new MacroLibrary();
            library.Add("macro1");
            MacroItem macro2 = library.Add("macro2");

            Assert.That(TableEntry("a", KeybindSpec.Macro(macro2, Keybind.MacroModeEnum.Once, 0), library), Is.EqualTo(new byte[] { 0x06, 0x01, 0x00, 0x00 }));
        }

        [Test]
        public void DisablingKeys()
        {
            var set = new KeybindSet();
            set.Set("a", KeybindSpec.Off());
            set.Set("s", KeybindSpec.Off());

            byte[] table = Table(set.ToDictionary(new MacroLibrary()));

            Assert.That(table.AsSpan(224, 8).ToArray(), Is.EqualTo(new byte[] { 5, 3, 0, 0, 5, 3, 0, 0 }));
        }

        [Test]
        public void EmptyTableIsOnlyTheEndMarker()
        {
            byte[] table = Table(new Dictionary<int, Keybind>());

            Assert.That(table, Has.Length.EqualTo(640));
            Assert.That(table.Take(638), Is.All.EqualTo((byte)0));
            Assert.That(table[^2..], Is.EqualTo(new byte[] { 0xAA, 0x55 }));
        }

        [Test]
        public void CommandPacket()
        {
            Assert.That(Packet.BuildKeybindCommandPacket(10), Is.EqualTo("04110000000000000a".PadRight(128, '0')));
        }

        [TestCase("j", 62)]
        [TestCase("end", 120)]
        public void KeyIndices(string key, int index)
        {
            Assert.That(KeybindSet.KeyIndex(key), Is.EqualTo(index));
        }

        [Test]
        public void KeyIndicesAreUniqueAndFitTheTable()
        {
            var indices = new[] { "escape", "tab", "enter", "space", "page down", "right arrow", "9", "backspace" }.Select(KeybindSet.KeyIndex).ToList();

            Assert.That(indices, Is.Unique);
            Assert.That(indices, Is.All.InRange(0, Packet.KEYBIND_SLOTS - 1));
        }

        [Test]
        public void UnknownKeyThrows()
        {
            Assert.Throws<ArgumentException>(() => new KeybindSet().Set("nope", KeybindSpec.Off()));
        }

        // Bind B to C
        [Test]
        public void Keyboard() => Assert.That(TableEntry("b", KeybindSpec.Keyboard("C", 0x06)), Is.EqualTo(new byte[] { 0x02, 0x00, 0x06, 0x00 }));

        // Bind C to Key 4
        [Test]
        public void MouseKey4() => Assert.That(TableEntry("c", KeybindSpec.MouseFunctions[3]), Is.EqualTo(new byte[] { 0x01, 0x01, 0x08, 0x00 }));

        // Bind G to Vol-, Bind G to Vol+
        [Test]
        public void Multimedia()
        {
            Assert.That(TableEntry("g", KeybindSpec.Multimedia[0]), Is.EqualTo(new byte[] { 0x03, 0xEA, 0x00, 0x00 }));
            Assert.That(TableEntry("g", KeybindSpec.Multimedia[1]), Is.EqualTo(new byte[] { 0x03, 0xE9, 0x00, 0x00 }));
        }

        // Bind H to Start Task Manager
        [Test]
        public void TaskManager() => Assert.That(TableEntry("h", KeybindSpec.WindowsHotkeys[0]), Is.EqualTo(new byte[] { 0x02, 0x03, 0x29, 0x00 }));

        // Bind E to Win+Shift+S
        [Test]
        public void Combo() => Assert.That(
            TableEntry("e", KeybindSpec.Combo([("Left Win", 0xE3), ("Left Shift", 0xE1), ("S", 0x16)])),
            Is.EqualTo(new byte[] { 0x07, 0xE3, 0xE1, 0x16 }));

        // Bind J to Off
        [Test]
        public void Off() => Assert.That(TableEntry("j", KeybindSpec.Off()), Is.EqualTo(new byte[] { 0x05, 0x03, 0x00, 0x00 }));

        // Bind D to a macro: Play once, 7 times, click to stop"
        [Test]
        public void Macros()
        {
            var library = new MacroLibrary();
            MacroItem macro = library.Add("macro1");

            Assert.That(TableEntry("d", KeybindSpec.Macro(macro, Keybind.MacroModeEnum.Once, 0), library), Is.EqualTo(new byte[] { 0x06, 0x00, 0x00, 0x00 }));
            Assert.That(TableEntry("d", KeybindSpec.Macro(macro, Keybind.MacroModeEnum.Multiple, 7), library), Is.EqualTo(new byte[] { 0x06, 0x00, 0x01, 0x07 }));
            Assert.That(TableEntry("d", KeybindSpec.Macro(macro, Keybind.MacroModeEnum.ClickToStop, 0), library), Is.EqualTo(new byte[] { 0x06, 0x00, 0x02, 0x00 }));
        }

        [Test]
        public void MacroKeybindFollowsTheMacrosSlot()
        {
            var library = new MacroLibrary();
            library.Add("first");
            MacroItem second = library.Add("second");

            Assert.That(TableEntry("d", KeybindSpec.Macro(second, Keybind.MacroModeEnum.Once, 0), library)[1], Is.EqualTo(1));
        }

        [Test]
        public void RenamedMacroIsShownWithItsNewName()
        {
            var library = new MacroLibrary();
            MacroItem macro = library.Add("old");
            KeybindSpec spec = KeybindSpec.Macro(macro, Keybind.MacroModeEnum.Once, 0);

            library.Rename(macro, "new");

            Assert.That(spec.Label, Is.EqualTo("Macro: new"));
        }

        [Test]
        public void DeletedMacroResetsItsKeys()
        {
            var library = new MacroLibrary();
            MacroItem macro = library.Add("macro1");

            var set = new KeybindSet();
            set.Set("d", KeybindSpec.Macro(macro, Keybind.MacroModeEnum.Once, 0));
            set.Set("a", KeybindSpec.Off());

            library.Remove(macro);

            Assert.Throws<InvalidOperationException>(() => set.ToDictionary(library));
            Assert.That(set.RemoveMissingMacros(library), Is.EqualTo(new[] { "d" }));
            Assert.That(set.Binds.Keys, Is.EqualTo(new[] { "a" }));
        }

        // official software limits it to "0~255"
        [TestCase(0)]
        [TestCase(256)]
        public void BadRepeatCountThrows(int repeats)
        {
            MacroItem macro = new MacroLibrary().Add("macro1");

            Assert.Throws<ArgumentOutOfRangeException>(() => KeybindSpec.Macro(macro, Keybind.MacroModeEnum.Multiple, repeats));
        }

        [Test]
        public void ComboNeedsOneToThreeKeys()
        {
            Assert.Throws<ArgumentException>(() => KeybindSpec.Combo([]));
            Assert.Throws<ArgumentException>(() => KeybindSpec.Combo([("A", 4), ("B", 5), ("C", 6), ("D", 7)]));
        }

        [Test]
        public void LibraryRaisesChanged()
        {
            var library = new MacroLibrary();
            int raised = 0;
            library.Changed += () => raised++;

            MacroItem macro = library.Add("a");
            library.Rename(macro, "b");
            library.Remove(macro);
            library.Remove(macro); // should now be gone

            Assert.That(raised, Is.EqualTo(3));
        }
    }
}
