# Copy File Names

A lightweight Windows utility to quickly copy file and folder names to your clipboard via the right-click context menu.

![Version](https://img.shields.io/badge/version-1.0.2-blue.svg)
![Target](https://img.shields.io/badge/.NET-10.0-green.svg)
![License](https://img.shields.io/badge/license-MIT-lightgrey.svg)

## Features

- **Quick Copy**: Right-click any file or folder to copy its name.
- **Batch Processing**: Select multiple files or folders to copy all their names at once.
- **Recursive Tree View (Shift + Right-Click)**: Hold `Shift` while opening the folder context menu, then select the recursive command to copy a tree structure of the folder hierarchy.
- **Clipboard Resilience**: Automatic retries if the clipboard is locked by another application.
- **Command Line Support**: Can be used via CLI with `--recursive` or `-r` flags.

## Usage

1. **Install**: Run the installer (generated via Inno Setup).
2. **Standard Use**: Right-click a file/folder and select **"Copy File Name(s)"**.
3. **Recursive Mode**: Hold **Shift** while right-clicking a folder, then select **"Copy File Name(s) Recursively"** to get a tree structure:

![Copy File Names context menu](Images/rightclickmenu.png)

   ```text
   [MyFolder]
   ├── [SubFolder]
   │   ├── file1.txt
   │   └── file2.txt
   └── document.pdf
   ```

## Installation

The project includes an Inno Setup script (`CopyFileNamesSetup.iss`) to generate a Windows installer which:
- Adds the utility to the Windows context menu.
- Adds an entry to the "Send To" menu.
- Optionally adds a desktop icon.

## Development

### Prerequisites
- .NET 10.0 SDK

### Build
```bash
dotnet build
```

### Publish for Installer
```bash
dotnet publish CopyFileNames/CopyFileNames.csproj -c Release
```

### Run (CLI)
```bash
dotnet run --project CopyFileNames/CopyFileNames.csproj -- "C:\Path\To\Your\Folder"
```
Or for recursive mode:
```bash
dotnet run --project CopyFileNames/CopyFileNames.csproj -- --recursive "C:\Path\To\Your\Folder"
```

## License

MIT License — see [LICENSE](LICENSE) for details.

Created by [gavc](https://github.com/gavc).
