# WimAnalyzer

Advanced WIM (Windows Imaging) file analyzer in C# that displays detailed information about Windows images with multilingual support.

## Features

- ✅ **Specific image analysis** (numeric index) with complete details
- ✅ **Global analysis** of all images (asterisk *) 
- ✅ **Debug mode** with complete property exploration (--debug)
### Prerequisites
- .NET 6.0 SDK or higher
- Windows (for ManagedWimLib library)

```powershell
.\build.ps1
```

### Manual compilation
```bash
# Restore packages
dotnet restore

# Build
dotnet build --configuration Release

# Publish self-contained executable
dotnet publish --configuration Release --runtime win-x64 --self-contained true --output .\bin\publish
```

## Usage

```bash
# Analyze specific image (20 detailed properties)
WimAnalyzer.exe <wim_file_path> <image_index>

# Analyze ALL images 
WimGetInfo.exe <wim_file_path> <image_index>

# Debug mode with complete property exploration
WimGetInfo.exe <wim_file_path> "*"
```

WimGetInfo.exe <wim_file_path> <image_index> --debug

```bash
# Analyze image 1 from install.wim file (20 properties)
WimAnalyzer.exe "C:\Windows\install.wim" 1

# Analyze image 2 with extended properties
WimGetInfo.exe "C:\Windows\install.wim" 1

# Analyze ALL images
WimGetInfo.exe "D:\ISO\install.wim" 2

# Debug mode: complete metadata exploration
WimGetInfo.exe "D:\ISO\install.wim" "*"
```

WimGetInfo.exe "C:\Windows\install.wim" 1 --debug

1. **wim_file_path** : Complete path to WIM file to analyze (.wim or .esd)
2. **image_index** : Image number (1, 2, 3, etc.) or "*" for all images
3. **--debug** : (Optional) Debug mode with complete property exploration

## Displayed Information (20 properties per image)

### Essential properties
- **Index** : Image number in the WIM
- **Name** : Windows image name
- **Description** : Detailed description
- **Size** : Size in MB and bytes
- **WIM Bootable** : Bootable image (Yes/No)
- **Architecture** : x64, x86, ARM64
- **Hal** : Hardware Abstraction Layer
- **Version** : Windows version (e.g., 10.0.19045)
- **ServicePack Build** : Service Pack build number
- **ServicePack Level** : Service Pack level (0 = none)

### System properties
- **Installation** : Installation type (Client/Server)
- **ProductType** : Windows product type
- **ProductSuite** : Product suite
- **System Root** : System directory (WINDOWS)
- **Edition** : Windows edition (Home, Pro, Enterprise, etc.)

### Statistics and dates
- **Directories** : Number of folders
- **Files** : Number of files
- **Created** : Creation date (dd/MM/yyyy HH:mm:ss format)
- **Modified** : Modification date (dd/MM/yyyy HH:mm:ss format)
- **Languages** : Supported languages with (Default)

## Project structure

```
DemoWim/
├── Program.cs              # Main source code
├── WimAnalyzer.csproj      # .NET project file
├── build.ps1               # Build script
├── README.md               # French documentation
├── README-EN.md            # English documentation
├── DOCUMENTATION.md        # French technical docs
├── DOCUMENTATION-EN.md     # English technical docs
└── bin/
    └── publish/            # Compiled executable folder
        ├── WimAnalyzer.exe
        └── libwim-15.dll
```

## Dependencies

- **ManagedWimLib 1.4.1** : .NET library for WIM file manipulation
- **libwim-15.dll** : Native library (included in package)

## Optimizations and Security

### Performance
- **Property cache** : Avoids repeated calls to same properties
- **Early validation** : Parameter verification before processing
- **Memory management** : Using statements for automatic cleanup

### Security  
- **Path validation** : Normalization with Path.GetFullPath()
- **Extension verification** : Support for .wim and .esd only
- **Exception handling** : Targeted capture by error type
- **Date validation** : Reasonable year ranges (1990-2050)
- **Overflow protection** : Hexadecimal length validation

## Notes

- Application requires administrator rights to access certain system WIM files
- Windows only compatibility (wimlib dependency)
- Published executable is self-contained and doesn't require .NET installation on target machine
- Multilingual interface with automatic error message translation
- Optimized for x64 platforms only

## Sample Output

```
Index : 1
Name : Windows 10 Education
Description : Windows 10 Education
Size : 16104 MB (16.885.813.408 bytes)
WIM Bootable : No
Architecture : x64
Hal : Not specified
Version : 10.0.19045
ServicePack Build : 6216
ServicePack Level : 0
Installation : Client
ProductType : WinNT
ProductSuite : Terminal Server
System Root : WINDOWS
Edition : Education
Directories : 29773
Files : 106405
Created : 09/08/2025 00:45:13
Modified : 09/08/2025 01:00:15
Languages : en-US (Default)
```
