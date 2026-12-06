# Genesis Thor 404 TKL LED RGB Controller for Linux
Control RGB lighting on the Genesis Thor 404 TKL`(0x331A:0x501C)` keyboard under Linux.<br>

---

Supports:
- Coloring per-key (officially called the "Custom" preset)
- Selecting any RGB colour
- All official preset modes
- All official brightness & speed levels
- Disabling `Win`, `Alt+F4` and `Alt+Tab` (officially called "Game Mode")
- Creating multiple macros and binding them
- Assigning actions to keys (including disabling them)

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
<img width="916" height="624" alt="image" src="https://github.com/user-attachments/assets/a184f6d4-3772-4658-9b40-a3a2a183ee09" />
<img width="916" height="624" alt="image" src="https://github.com/user-attachments/assets/56bef292-d2ff-4bde-b9a3-c76b4aed153d" />
<img width="916" height="624" alt="image" src="https://github.com/user-attachments/assets/c9c9b3c9-bc82-4e25-bf11-698be361df3f" />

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

**To run tests:**
```
dotnet test Thor404Controller.Tests
```

---

### Notes

> [!tip]
> ### Resources
> Previous research (e.g: Original captured hex byte dumps, notes, older prototype versions) can all be found in the [`resources`](https://github.com/rrivvi/thor-404-controller/tree/resources) branch

---

Licensed under the [Unlicense](https://github.com/rrivvi/thor-404-controller/blob/main/LICENSE)<br>
Anyone is free to copy or make their own version of this software, or make their own based on this one
