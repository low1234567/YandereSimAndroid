# YanSim Android Builder (`yansim-android-builder`)

An automated, open-source **"Bring Your Own Game" build pipeline** that converts an official Windows PC copy of *Yandere Simulator* into a native **ARM64 Android `.apk`** using AssetRipper, Unity Batchmode, and custom mobile input/shader payloads.

> **⚠️ LEGAL & COPYRIGHT DISCLAIMER**
> * **No Game Files Included:** This repository contains **zero** copyrighted game assets, decompiled source code, textures, audio, or pre-compiled `.apk` binaries.
> * **Bring Your Own Build:** You must legally download the official Windows PC release directly from the [official Yandere Simulator website](https://yanderesimulator.com) to use this tool.
> * **Unofficial Project:** This is an independent community tooling project and is not affiliated with, endorsed by, or connected to YandereDev.

---

## ✨ Features

* **Automated Decompilation Pipeline:** Wraps AssetRipper CLI to extract scenes, prefabs, and scripts into a temporary local workspace.
* **Headless Unity Build Automation:** Uses a custom Unity Editor batchmode script (`AutoPortBuilder.cs`) to configure Android player settings (`ARM64`, `IL2CPP`, `ASTC` texture compression, and `Vulkan`/`OpenGLES3`) without manual Editor clicking.
* **Desktop-to-Mobile Shader Swapper:** Automatically replaces incompatible DirectX11 desktop shaders with mobile-friendly shaders to prevent pink/broken materials on Adreno and Mali GPUs.
* **Drop-In Touch Control Wrapper:** Injects a virtual joystick, touch-drag camera look, and on-screen action buttons mapped to desktop keybinds.
* **Update-Friendly Architecture:** Designed so you can re-run the builder whenever a new official PC build releases.

---

## 📱 Target Device Compatibility

| Specification | Minimum | Recommended (Tested Target) |
| :--- | :--- | :--- |
| **OS** | Android 11 (API 30) | Android 12+ |
| **CPU Architecture** | `arm64-v8a` (64-bit only) | Snapdragon 870 / 8-series or equivalent |
| **GPU / Graphics API** | OpenGL ES 3.2 / Vulkan 1.1 | Adreno 650+ with Vulkan |
| **RAM** | 6 GB | 8 GB – 12 GB+ (for 80+ student AI routines) |
| **Free Storage** | 6 GB (for APK + unpacked cache) | 10 GB+ |

---

## 🛠️ Prerequisites (PC Build Environment)

Before running the builder on your Windows PC, install the following tools:

1. **Official PC Build:** Download and extract the latest Windows `.zip` from [yanderesimulator.com](https://yanderesimulator.com).
2. **Python 3.10+:** Ensure `python` is added to your system PATH.
3. **AssetRipper:** Download the latest Windows release from [AssetRipper Releases](https://github.com).
4. **Unity Hub & Matching Unity Editor:**
   * Right-click `YandereSimulator.exe` → **Properties** → **Details** → check **Product Version** to find the exact Unity version.
   * Install that exact Unity Editor version via **Unity Hub** with the **Android Build Support** module (including **Android SDK & NDK Tools** and **OpenJDK**) checked.

---

## 📂 Repository Structure

```text
yansim-android-builder/
├── README.md                  # Documentation and setup guide
├── .gitignore                 # Strictly blocks ripped assets, Library/, and .apk files
├── build_apk.py               # Main Python CLI orchestrator
├── config.example.json        # Template for local tool paths
├── patches/                   # Text-only unified diffs (.patch) for decompilation fixes
│   └── .gitkeep
└── unity_payload/             # 100% original files injected into the ripped project
    ├── Scripts/
    │   └── MobileInput.cs     # Virtual thumbstick, touch camera & action button wrapper
    ├── Shaders/
    │   └── MobileToon.shader  # Lightweight Vulkan/Adreno-safe cel-shaded mobile shader
    └── Editor/
        └── AutoPortBuilder.cs # Unity batchmode material fixer & Android APK compiler
```

---

## 🚀 Quick Start Guide

### 1. Clone the Repository
```bash
git clone https://github.com
cd yansim-android-builder
```

### 2. Configure Your Local Paths
Copy `config.example.json` to `config.json` (which is git-ignored) and set the paths to your local tools:

```json
{
  "game_dir": "C:/Games/YandereSimulator",
  "asset_ripper_exe": "C:/Tools/AssetRipper/AssetRipper.exe",
  "unity_editor_exe": "C:/Program Files/Unity/Hub/Editor/2021.3.XXf1/Editor/Unity.exe",
  "workspace_dir": "./workspace",
  "output_apk": "./Builds/YandereSimulator_Android.apk"
}
```

### 3. Run the Automated Builder
```bash
python build_apk.py --config config.json
```

### What `build_apk.py` Does Under the Hood:
1. **Extract:** Invokes AssetRipper to export the PC build into `./workspace`.
2. **Sanitize:** Removes Windows-only x86_64 native plugins (`XInputInterface.dll`, etc.) that break Android compilation.
3. **Patch & Inject:** Applies `.patch` diffs to fix common decompilation syntax errors and copies `unity_payload/` into `workspace/Assets/`.
4. **Compile:** Runs Unity in `-batchmode` to remap shaders to `MobileToon.shader`, apply `ASTC` texture compression, and compile an `ARM64` `.apk`.

### 4. Install on Your Android Device
1. Transfer `./Builds/YandereSimulator_Android.apk` to your Android phone via USB or ADB:
   ```bash
   adb install -r ./Builds/YandereSimulator_Android.apk
   ```
2. Enable **Install from Unknown Sources** if prompted, launch the app, and adjust in-game shadows/draw distance to **Low** on first boot.

---

## 🗺️ Project Roadmap

### Phase 1: Core Build & Compilation Pipeline (In Progress)
- [x] Define DMCA-safe "Bring Your Own Game" repository architecture and `.gitignore` rules.
- [ ] Implement `build_apk.py` CLI orchestrator for AssetRipper + Unity batchmode execution.
- [ ] Automate removal of incompatible Windows-only `.dll` plugins (`Plugins/x86_64`).
- [ ] Create automated text `.patch` rules for recurring IL2CPP/Mono decompilation errors.

### Phase 2: Graphics & Mobile GPU Compatibility
- [ ] Write `MobileToon.shader` compatible with Vulkan and OpenGL ES 3.2 (tested on Adreno 650).
- [ ] Build `AutoPortBuilder.cs` material scanner to eliminate pink/broken PC shaders automatically.
- [ ] Add automated `ASTC` texture compression overrides and max-resolution clamping (1024px/2048px) to prevent out-of-memory crashes.
- [ ] Strip heavy desktop post-processing stacks (SSAO, heavy bloom, high-res shadow cascades).

### Phase 3: Touch Controls & Mobile UI
- [ ] Implement `MobileInput.cs` drop-in replacement for `UnityEngine.Input`.
- [ ] Add responsive Canvas UI overlay:
  - [ ] Left floating thumbstick (`WASD` / movement + sprint threshold).
  - [ ] Right screen drag-zone (`Mouse X/Y` camera orbit).
  - [ ] Context-sensitive action buttons (`E` Interact, `Ctrl` Laugh/Crouch, `Space` Camera/Phone, `1–4` Weapon/Inventory slots).
- [ ] Add in-game HUD scale and button opacity slider for different screen aspect ratios (e.g., 20:9 displays).

### Phase 4: Performance & Quality-of-Life
- [ ] Add optional LOD / draw-distance preset injection for smoother 60 FPS school gameplay.
- [ ] Support custom keybind/layout JSON profiles for external Bluetooth controllers.
- [ ] Add CI workflow (GitHub Actions) to lint Python and C# payload scripts on every commit.

---

## 🤝 Contributing

Contributions to the **build scripts, mobile shaders, and touch UI payloads** are welcome!

1. Fork the repository.
2. Create a feature branch (`git checkout -b feature/touch-ui-scaling`).
3. **Verify before pushing:** Run `git status` to ensure **no** files from `workspace/`, `Builds/`, or ripped game folders are staged.
4. Open a Pull Request describing your changes and the device/GPU you tested on.

---

## 📜 License

The original automation scripts, shaders, and UI payloads in this repository are licensed under the **MIT License**. This license applies *only* to the original tooling code in this repository and does not grant any rights to *Yandere Simulator* or its assets.
