# HoI2Editor (Modernized for Darkest Hour)

Modernized fork of **Alternative HoI2 Editor** (`nkodama/HoI2Editor`) updated to **.NET 8**, **PerMonitorV2 High-DPI**, modern **Segoe UI** / flicker-free WinForms styling, and **Darkest Hour 1.05+** compatibility.

## Running on Windows 11 (Smart App Control friendly)

If Windows Smart App Control blocks unsigned `.exe` files, run the editor through Microsoft's signed `dotnet.exe`:

1. Install the **.NET 8 Desktop Runtime** (or .NET 8 SDK) on Windows.
2. Download the **`HoI2Editor-portable-win-x64`** artifact from GitHub Actions, extract it (e.g. inside your Darkest Hour or mod folder), and double-click **`Run-HoI2Editor.bat`** (or run `dotnet HoI2Editor.dll`).

### Running directly from source
```powershell
git clone https://github.com/ArturoHDZG/HoI2Editor.git
cd HoI2Editor
.\Run-HoI2Editor.bat
```
