Welcome to the resources branch!<br>
Here, I try to add some useful info about the keyboard for public knowledge.

You can switch to the [main branch](https://github.com/rrivvi/thor-404-controller) if you are looking for the actual LED software for Linux.

---

## Device Info

Device Info reported by UsbView (usbview.exe from Windows SDK Debugging Tools): https://github.com/rrivvi/thor-404-controller/blob/resources/USB%20Device%20Info.md

**MCU**-related info can be found in the extracted firmware updater resources folders: 
- v1.09: https://github.com/rrivvi/thor-404-controller/tree/resources/extracted_firmware_updater_1.09
- v1.07: https://github.com/rrivvi/thor-404-controller/tree/resources/extracted_firmware_updater_1.07

Known VENDOR_ID:PRODUCT_ID variants:
- 0x331A:0x501C
- 0x331A:0x501B

Known product IDs:
- NKG-2069 - Black, Gateron Yellow Pro, US
- NKG-2070 - White, Gateron Yellow Pro, US
- NKG-2071 - Black, Kailh Box Brown V2, US
- NKG-2072 - White, Kailh Box Brown V2, US
- NKG-2183 - Black, Gateron Yellow Pro, German
- NKG-2184 - Black, Kailh Box Brown V2, German

What the device stores onboard:
 - LED configuration
 - Game Mode configuration
 - Custom key bindings
 - Macros (excluding macro names)

What the device doesn't store onboard:
- Macro names (stored in an SQLite 3 local database in the official program's directory)
- Profiles (stored in an SQLite 3 local database in the official program's directory)
- URL / Filepath of a "Run Program" custom bind (Thor disables the key. The "Run Program" bind only works when the official software is running in the background.)

The software never fetches macros or led config from the device, meaning that any changes made on one system won't be displayed on the other.

## Capturing Packets

### Captured Data

- Captured fragment data for each preset: https://github.com/rrivvi/thor-404-controller/tree/resources/effects_txt

- Captured fragment data for groups of keys: https://github.com/rrivvi/thor-404-controller/tree/resources/custom_txt

- Captured fragment data for each singular key (the "custom" preset): https://github.com/rrivvi/thor-404-controller/tree/resources/custom_each_key_txt/keys_txt

- Captured fragment data for different macro scenarios and quantities (with small notes): https://github.com/rrivvi/thor-404-controller/tree/resources/macro_txt

- Captured fragment data for different keybind scenarios: https://github.com/rrivvi/thor-404-controller/tree/resources/keys_settings_txt

- Default ("Recovery") configuration + Example SQLite 3 DB config files: https://github.com/rrivvi/thor-404-controller/tree/resources/config_databases

### How-to

- How to capture Thor 404 TKL packets with Wireshark + VirtualBox: https://github.com/rrivvi/thor-404-controller/blob/resources/Wireshark%20Capture%20How-to.md
