# Copy File Names

A lightweight Windows utility to quickly copy file and folder names to your clipboard via the right-click context menu.

![Version](https://img.shields.io/badge/version-1.0.2-blue.svg)
![Target](https://img.shields.io/badge/.NET-10.0-green.svg)
![License](https://img.shields.io/badge/license-MIT-lightgrey.svg)

## Features

- **Quick Copy**: Right-click any file or folder to copy its name.
- **Batch Input**: Accepts multiple file/folder arguments in one invocation. Explorer multi-selection delivery must be verified on the target Windows version; see below.
- **Copy Folder Tree**: Right-click a folder to copy its file and subfolder names as a tree. No Shift key required.
- **Choose Folder**: Open Copy File Names and use the Windows folder picker to copy a tree without the context menu.
- **Clipboard Resilience**: Automatic retries if the clipboard is locked by another application.
- **Command Line Support**: Can be used via CLI with `--recursive` or `-r` flags.

## Usage

1. **Install**: Run the installer (generated via Inno Setup).
2. **Copy a single name**: Right-click a file and choose **Copy File Name(s)**, or right-click a folder and choose **Copy Folder Name**. On Windows 11, choose **Show more options** first.
3. **Copy a whole folder tree**: Right-click the folder and choose **Copy Folder Tree**. On Windows 11, find it under **Show more options**. It copies names, not file contents:

   ```text
   [MyFolder]
   ├── [SubFolder]
   │   ├── file1.txt
   │   └── file2.txt
   └── document.pdf
   ```

You can also open **Copy File Names** from the Start menu and click **Choose Folder...**. Select a folder and confirm to copy its tree. The app shows the result below the button and stays open so you can choose another folder. Canceling leaves the clipboard unchanged.

### Traversal and partial results

Normal mode copies only selected names, preserving selection argument order. Recursive mode sorts each directory's children directory-first, then by name using the current culture. Directory reparse points (including junctions and directory symlinks) are listed but **not followed**, whether selected directly or encountered as children.

Each invocation is limited to **10,000 inspected entries** (selected roots and discovered children, including unreadable entries), **32 directory levels below each selected root**, and **1,000,000 UTF-16 characters** of clipboard text, including markers and line breaks. These conservative safety limits bound discovery, sorting and output, not elapsed time: a single filesystem operation, especially on an unavailable network share, can still block. Reaching a depth boundary emits a depth marker and continues other branches/roots; exhausting the entry or output budget stops further discovery/output and appends a global truncation marker. A boundary may be marked even if it happens to contain no further entries.

Expected filesystem/access errors leave path-free `[Unavailable item]` or `[Directory contents unavailable]` markers and preserve readable siblings and subsequent selected inputs where possible. Raw exception messages are not copied. The result message warns about unavailable items/listings and truncation; marker lines are not included in the copied-name count. If no names can be read, the clipboard is left unchanged. These limits also apply to large nonrecursive selections.

### Explorer multi-selection

The optional classic verbs deliberately use quoted `"%1"` and `MultiSelectModel=Single`, so they appear only for a single selected item. Recursive mode can still copy an entire selected directory tree. An isolated Windows Shell automation probe of the previous static `%*`/`Player` pattern launched once per selected file without delivering the paths; `Player` is not a batching implementation. Microsoft's selection model documentation also distinguishes legacy Player limits from COM handlers.

The installer also offers **Send To > Copy File Names**, but multi-selection delivery through that route requires end-to-end verification on the target Windows version. Select two files with spaces in their names, two folders with spaces, and a mixed file/folder selection. Invoke Send To, paste into a text editor, and check that every selected name appears exactly once in one result. If it launches once per item, clipboard writes can overwrite each other; use the explicit multi-argument CLI invocation below instead.

For classic-menu smoke checks (on Windows 11, **Show more options**), verify single-file and single-folder names with whitespace, that **Copy Folder Tree** appears without Shift on both fresh installs and upgrades, and that these verbs are absent for multi-selection. Also verify cancellation leaves the clipboard unchanged. The automation probe is not a substitute for these interactive Explorer checks. No COM handler is installed.

## Installation

The project includes an Inno Setup script (`CopyFileNamesSetup.iss`) to generate a Windows installer which:
- Adds the utility to the Windows context menu.
- Adds an entry to the "Send To" menu.
- Optionally adds a desktop icon.

The installer allows only `x64compatible` systems for the `win-x64` executable (x64 Windows, or systems capable of x64 emulation). This is separate from selecting 64-bit installation mode; it is not a native ARM64 or x86 build.

The existing installer defaults to administrative installation but creates the Send To shortcut in a per-user location. Inno Setup warns about this combination; when elevating with different credentials, verify that the intended user's Send To menu receives the shortcut.

## Development

### Prerequisites
- Windows and the .NET 10.0 SDK
- Inno Setup supporting `x64compatible` for installer compilation
- Windows SDK SignTool and a suitable signing certificate for signed distribution

### Build
Run from the repository root:
```powershell
dotnet build .\CopyFileNames\CopyFileNames.csproj -c Release
```

### Focused regression cases
The dependency-free console runner exercises the production collector with deterministic filesystem failures and budgets, plus a temporary real directory:
```powershell
dotnet run --project .\CopyFileNames.Tests\CopyFileNames.Tests.csproj -c Release
```
It exits nonzero on any failure. It does not exercise Explorer argument delivery, clipboard locking, notifications, actual reparse-point creation, or installer execution; those require Windows integration checks.

### Publish for Installer
```powershell
dotnet publish .\CopyFileNames\CopyFileNames.csproj -c Release -r win-x64 --self-contained true
```

The executable bundles its own .NET runtime. Installing a patched shared runtime on the user's machine does **not** patch this executable. Use a serviced .NET 10 SDK/runtime pack, publish again with restore enabled (do not reuse stale `--no-restore` assets), and check the resolved runtime versions in `CopyFileNames\obj\project.assets.json`. Record SDK/runtime versions with the distribution, rerun regression and Windows smoke checks, then rebuild and redistribute the installer.

For distribution, sign the published executable **before** compiling the installer, then sign and verify the resulting installer. With SignTool and ISCC available on PATH, replace the example certificate/timestamp values with your authorized signing configuration:
```powershell
$certificateThumbprint = "YOUR_CERTIFICATE_THUMBPRINT"
$timestampUrl = "https://YOUR_RFC3161_TIMESTAMP_SERVICE"
$exe = ".\CopyFileNames\bin\Release\publish\CopyFileNames.exe"
signtool sign /sha1 $certificateThumbprint /fd SHA256 /tr $timestampUrl /td SHA256 $exe
signtool verify /pa /all /v $exe
iscc .\CopyFileNames\CopyFileNamesSetup.iss
# Use the exact versioned filename produced by ISCC:
$installer = ".\CopyFileNames\Output\copyfilenames_setup_1.0.2.exe"
signtool sign /sha1 $certificateThumbprint /fd SHA256 /tr $timestampUrl /td SHA256 $installer
signtool verify /pa /all /v $installer
```
Stop on any signing, verification, or compilation failure; do not distribute unsigned or unverified replacements. If signing the generated uninstaller is required, configure Inno Setup's signing support separately. Finally, test install/uninstall and architecture rejection on disposable Windows systems, as well as clipboard, partial-result warnings, and the Explorer cases above. These instructions do not provision a certificate or publish a release.

### Run (CLI)
```powershell
dotnet run --project .\CopyFileNames\CopyFileNames.csproj -- "C:\Path\To\Your\Folder"
```
Or for recursive mode:
```powershell
dotnet run --project .\CopyFileNames\CopyFileNames.csproj -- --recursive "C:\Path\To\Your\Folder"
```
Multiple inputs are separate quoted arguments:
```powershell
dotnet run --project .\CopyFileNames\CopyFileNames.csproj -- "C:\A folder\one file.txt" "C:\A folder\two file.txt"
```
`-r`, `--recursive`, and `/r` are accepted case-insensitively. No arguments, or recursive flags without paths, opens the Help/About window with usage.

### References
- [Microsoft: verb selection models and legacy selection limits](https://learn.microsoft.com/en-us/windows/win32/shell/how-to-employ-the-verb-selection-model)
- [Microsoft: context-menu handlers](https://learn.microsoft.com/en-us/windows/win32/shell/context-menu-handlers)
- [Microsoft: enumeration depth](https://learn.microsoft.com/en-us/dotnet/api/system.io.enumerationoptions.maxrecursiondepth?view=net-10.0) and [attribute filtering](https://learn.microsoft.com/en-us/dotnet/api/system.io.enumerationoptions.attributestoskip?view=net-10.0) (this collector explicitly handles selected roots and uses bounded, manual traversal)
- [Microsoft: File.Exists error behavior](https://learn.microsoft.com/en-us/dotnet/api/system.io.file.exists?view=net-10.0) (attribute reads here distinguish unavailable inputs from readable items without duplicate existence probes)
- [Microsoft: self-contained runtime patch selection](https://learn.microsoft.com/en-us/dotnet/core/deploying/runtime-patch-selection)
- [Microsoft: SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool)
- [Inno Setup: ArchitecturesAllowed](https://jrsoftware.org/ishelp/topic_setup_architecturesallowed.htm)

## License

MIT License — see [LICENSE](LICENSE) for details.

Created by [gavc](https://github.com/gavc).
