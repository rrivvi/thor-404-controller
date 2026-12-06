Welcome to the resources branch!<br>
Here, I try to add some useful info about the keyboard for public knowledge.

You can switch to the [main branch](https://github.com/rrivvi/thor-404-controller) if you are looking for the actual LED software for Linux.

---

## Device Info

Device Info reported by UsbView (usbview.exe from Windows SDK Debugging Tools): https://github.com/rrivvi/thor-404-controller/blob/resources/USB%20Device%20Info.md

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
 - Custom key bindings
 - Macros (excluding macro names)

What the device doesn't store onboard:
- Macro names
- Profiles
- URL / Filepath of a "Run Program" custom bind

## Capturing Packets

### Captured Data

- Captured fragment data for each preset: https://github.com/rrivvi/thor-404-controller/tree/resources/effects_txt

- Captured fragment data for groups of keys: https://github.com/rrivvi/thor-404-controller/tree/resources/custom_txt

- Captured fragment data for each singular key (the "custom" preset): https://github.com/rrivvi/thor-404-controller/tree/resources/custom_each_key_txt/keys_txt

- Captured fragment data for different macro scenarios and quantities (with small notes): https://github.com/rrivvi/thor-404-controller/tree/resources/macro_txt

### How-to

- How to capture Thor 404 TKL packets with Wireshark + VirtualBox: https://github.com/rrivvi/thor-404-controller/blob/resources/Wireshark%20Capture%20How-to.md
