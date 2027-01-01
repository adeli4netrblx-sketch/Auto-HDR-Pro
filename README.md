<img width="1882" height="982" alt="Screenshot 2027-01-01 193153" src="https://github.com/user-attachments/assets/57c29556-b725-404f-847c-90709712c030" />
Auto HDR Pro

A lightweight, real-time DirectX 11 Inverse Tone Mapping (iTMO) overlay for Windows that brings authentic HDR luminance expansion, deep OLED contrast, and soft optical bloom to any SDR game—with zero game file modification and minimal FPS impact.

Features

• True Linear Inverse Tone Mapping (iTMO): Converts SDR frames to linear light, smoothly expands bright specular highlights (sky, headlights, neon, sunlight), and applies a soft filmic shoulder so bright details never clip to flat white.
• Anti-Cheat Safe Overlay: Uses Windows Desktop Duplication (IDXGIOutputDuplication) on a click-through, capture-excluded DirectX 11 layer—no DLL injection or game file hooking required.
• Ultra-Low FPS Impact: Zero per-frame CPU memory allocations and automatic idle skipping when screen frames are static.
• Live Before / After Split-Screen Compare: Built-in split-line slider to compare raw SDR vs. Auto HDR side-by-side in real time.
• 6 Calibrated Profiles: Instant presets including Real Life, Auto HDR, OLED Contrast, Cinematic, Vivid Pop, and Off / SDR.
• Auto-Save Config & System Tray: Automatically remembers your last profile and slider tweaks (%AppData%\AutoHDRPro\settings.json) and minimizes cleanly to the Windows System Tray.

Hotkeys


Key	Action
F10
	Toggle Auto HDR On / Off in-game
Insert
	Hide or show the Control Panel menu


Quick Start (Users)

1. Download AutoHDRPro.exe from the **Releases** page.
2. Set your game to Borderless Windowed mode (recommended for desktop overlay compatibility).
3. Run AutoHDRPro.exe, pick a profile (such as Real Life or Auto HDR), and press Insert to hide the menu while playing.

Building from Source (Developers)


Requirements

• Windows 10 (2004+) or Windows 11
• Visual Studio 2022 with the .NET desktop development workload (.NET 8.0)
• NuGet Packages:
	• Vortice.Direct3D11
	• Vortice.D3DCompiler

Steps

1. Clone this repository and open the .sln file in Visual Studio 2022.
2. Restore NuGet packages (Project > Manage NuGet Packages -> restore Vortice.Direct3D11 and Vortice.D3DCompiler).
3. Press F5 to run in Debug mode, or use Build > Publish (Self-contained, win-x64, Produce single file) to compile a standalone .exe.

Disclaimer

This tool is a post-processing screen overlay and does not modify game memory, shaders, or binaries. Always check individual game terms of service before using third-party overlays in competitive online titles.
