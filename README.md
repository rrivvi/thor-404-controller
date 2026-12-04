# Genesis Thor 404 TKL LED RGB Controller for Linux
Control RGB lighting on the Genesis Thor 404 TKL`(0x331A:0x501C)` keyboard under Linux.<br>

---

Supports:
- Per-key mode (officially called the "Custom" preset)
- Select any RGB colour
- All official preset modes
- All official brightness & speed levels

### Screenshots
<img width="404" height="327" alt="image" src="https://github.com/user-attachments/assets/5430db18-53c0-454d-a311-0ac9db17316e" />
<br>
<img width="575" height="328" alt="image" src="https://github.com/user-attachments/assets/ebd96ea1-38c6-4401-bd0f-3e8f8a189c4e" />


---

### Usage

### ❗ Tested on the `NKG-2070 0x331A:0x501C` variant
**NKG-2070** is the **White, Gateron Yellow Pro, US** Layout.<br>
This software explicitly targets `0x331A:0x501C` and will refuse to run on any other VENDOR_ID:PRODUCT_ID configurations, due to me not having a `0x331A:0x501B` variant to test this on

Instructions:

1. Download the [latest release](https://github.com/rrivvi/thor-404-controller/releases/latest) (64-bit linux)

2. Unzip

3. Open the `Thor404Controller` program, and follow displayed instructions

</details>

---

### Building from Source

Build and run it like any other .NET 10 software:

1. Restore Packages
```
dotnet restore
```
2. Build & Run
```
dotnet run
```

---

### Notes

> [!tip]
> ### Resources
> Previous research (e.g: Original captured hex byte dumps, notes, older prototype versions) can all be found in the [`resources`](https://github.com/rrivvi/thor-404-controller/tree/resources) branch

---

Licensed under the [Unlicense](https://github.com/rrivvi/thor-404-controller/blob/main/LICENSE)<br>
Anyone is free to copy or make their own version of this software
