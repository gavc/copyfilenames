# Copy File Names

A lightweight Windows utility to quickly copy file and folder names to your clipboard via the right-click context menu.

![Version](https://img.shields.io/badge/version-1.0.1-blue.svg)
![Target](https://img.shields.io/badge/.NET-10.0-green.svg)

## Features

- **Quick Copy**: Right-click any file or folder to copy its name.
- **Batch Processing**: Select multiple files to copy all their names at once.
- **Folder Contents**: Right-clicking a folder copies the names of all files and subfolders within it.
- **Recursive Tree View (Shift + Click)**: Hold `Shift` while clicking the context menu item to generate a beautiful recursive tree structure of a folder's entire hierarchy.
- **Clipboard Resilience**: Automatic retries if the clipboard is locked by another application.
- **Command Line Support**: Can be used via CLI with `--recursive` or `-r` flags.

## Usage

1. **Install**: Run the installer (generated via Inno Setup).
2. **Standard Use**: Right-click a file/folder and select **"Copy File Name(s)"**.
3. **Recursive Mode**: Hold **Shift** and click **"Copy File Name(s)"** on a folder to get a tree structure:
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

### Run (CLI)
```bash
dotnet run --project CopyFileNames/CopyFileNames.csproj -- "C:\Path\To\Your\Folder"
```
Or for recursive mode:
```bash
dotnet run --project CopyFileNames/CopyFileNames.csproj -- --recursive "C:\Path\To\Your\Folder"
```

## License
Created by [gavc](https://github.com/gavc).
