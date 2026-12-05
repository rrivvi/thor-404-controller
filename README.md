# Genesis Thor 404 TKL LED RGB Controller for Linux
Control RGB lighting on the Genesis Thor 404 TKL`(0x331A:0x501C)` keyboard under Linux.<br>

---

Supports:
- Coloring per-key (officially called the "Custom" preset)
- Select any RGB colour
- All official preset modes
- All official brightness & speed levels
- Disabling `Win`, `Alt+F4` and `Alt+Tab` (officially called "Game Mode")

---

### Usage

### ❗Tested on **NKG-2070**.
It is the **White, Gateron Yellow Pro, US** Layout.<br>
This software explicitly targets `0x331A:0x501C` and will refuse to run on any other VENDOR_ID:PRODUCT_ID configurations, due to me not having a `0x331A:0x501B` variant to test this on

Instructions:

1. Download the [latest release](https://github.com/rrivvi/thor-404-controller/releases/latest) (64-bit linux)

2. Unzip

3. Open the `Thor404Controller` program, and follow displayed instructions

---

### Screenshots
<img width="646" height="543" alt="Screenshot From 2026-12-05 01-37-44" src="https://github.com/user-attachments/assets/d2b34e60-9efa-44e0-8b60-bf2689821fc9" />
<img width="646" height="543" alt="Screenshot From 2026-12-05 01-37-52" src="https://github.com/user-attachments/assets/21292624-305f-4043-9542-44f2e0fc0b23" />
<img width="920" height="528" alt="Screenshot From 2026-12-05 01-39-56" src="https://github.com/user-attachments/assets/4740ea53-3b6a-4c30-a97a-c89d71f65ac0" />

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
Anyone is free to copy or make their own version of this software, or make their own based on this one
