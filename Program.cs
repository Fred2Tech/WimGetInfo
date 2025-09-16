#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
using ManagedWimLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WimGetInfo
{
    // WIM GetInfo optimized for x64 platforms only
    class Program
    {
        static void Main(string[] args)
        {
            // Check x64 platform
            if (!Environment.Is64BitProcess)
            {
                Console.WriteLine("❌ Error: This application requires x64 platform.");
                Console.WriteLine("   You are currently using a 32-bit platform.");
                return;
            }

            // Check parameters
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: WimGetInfo.exe <wim_file_path> <image_index>");
                Console.WriteLine("Example: WimGetInfo.exe C:\\Windows\\install.wim 1");
                Console.WriteLine("         WimGetInfo.exe C:\\Windows\\install.wim * (for all images)");
                Console.WriteLine("         WimGetInfo.exe C:\\Windows\\install.wim 1 --debug (show all properties)");
                Console.WriteLine("Note: Application optimized for x64 platform only");
                return;
            }

            string wimPath = args[0];
            bool analyzeAllImages = false;
            bool debugMode = args.Length > 2 && args[2] == "--debug";
            int imageIndex = 0;
            
            // File path validation (security)
            if (string.IsNullOrWhiteSpace(wimPath))
            {
                Console.WriteLine("Error: WIM file path cannot be empty.");
                return;
            }

            // Path normalization and security verification
            try
            {
                wimPath = Path.GetFullPath(wimPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: Invalid file path - {ex.Message}");
                return;
            }

            if (args[1] == "*")
            {
                analyzeAllImages = true;
            }
            else if (!int.TryParse(args[1], out imageIndex) || imageIndex <= 0)
            {
                Console.WriteLine("Error: Image index must be a positive integer or '*' for all images.");
                return;
            }

            // Direct ManagedWimLib x64 initialization
            try
            {
                string baseDir = AppContext.BaseDirectory;
                string libPath = Path.Combine(baseDir, "libwim-15.dll"); // DLL next to exe
                string fallbackPath = Path.Combine(baseDir, "x64", "libwim-15.dll"); // Fallback in x64/
                
                if (File.Exists(libPath))
                {
                    Wim.GlobalInit(libPath);
                }
                else if (File.Exists(fallbackPath))
                {
                    Wim.GlobalInit(fallbackPath);
                }
                else
                {
                    Console.WriteLine($"❌ Error: libwim-15.dll missing");
                    Console.WriteLine($"   Searched in: {libPath}");
                    Console.WriteLine($"   And in: {fallbackPath}");
                    return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ManagedWimLib initialization error: {ex.Message}");
                return;
            }

            // File existence verification (security)
            if (!File.Exists(wimPath))
            {
                Console.WriteLine($"Error: WIM file '{wimPath}' does not exist.");
                return;
            }

            // File extension verification (security)
            string extension = Path.GetExtension(wimPath).ToLowerInvariant();
            if (extension != ".wim" && extension != ".esd")
            {
                Console.WriteLine($"Warning: File '{Path.GetFileName(wimPath)}' does not have expected .wim or .esd extension.");
            }

            try
            {
                var wimAnalyzer = new WimInfoReader();
                if (analyzeAllImages)
                {
                    wimAnalyzer.GetCompleteWimInfo(wimPath, -1, debugMode); // -1 for all images
                }
                else
                {
                    wimAnalyzer.GetCompleteWimInfo(wimPath, imageIndex, debugMode);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during WIM file analysis: {ex.Message}");
                Console.WriteLine($"Details: {ex}");
            }
            finally
            {
                try { Wim.GlobalCleanup(); } catch { }
        }
    }
}    public class WimInfoReader
    {
        // Cache to avoid repeated calls to same properties
        private readonly Dictionary<string, string?> _propertyCache = new Dictionary<string, string?>();
        public void GetCompleteWimInfo(string wimPath, int targetImageIndex = 0, bool debugMode = false)
        {
            // Clear cache at the beginning of each analysis
            _propertyCache.Clear();
            try
            {
                using (var wim = Wim.OpenWim(wimPath, OpenFlags.DEFAULT))
                {
                    var wimInfo = wim.GetWimInfo();
                    
                    // Analyze all images if targetImageIndex == -1
                    if (targetImageIndex == -1)
                    {
                        Console.WriteLine("\n=== ANALYSIS OF ALL IMAGES ===");
                        
                        for (int i = 1; i <= (int)wimInfo.ImageCount; i++)
                        {
                            Console.WriteLine($"\n--- IMAGE {i} ---");
                            DisplayDetailedImageInfo(wim, i, debugMode);
                        }
                    }
                    // If a specific index is requested
                    else if (targetImageIndex > 0)
                    {
                        if (targetImageIndex > (int)wimInfo.ImageCount)
                        {
                            Console.WriteLine($"Error: Index {targetImageIndex} does not exist. The WIM file contains only {wimInfo.ImageCount} image(s).");
                            return;
                        }
                        
                        // Display only the requested image details
                        DisplayDetailedImageInfo(wim, targetImageIndex, debugMode);
                    }
                    else
                    {
                        // Display all images (default mode)
                        for (int i = 1; i <= (int)wimInfo.ImageCount; i++)
                        {
                            if (i > 1) Console.WriteLine(); // Separator between images
                            DisplayDetailedImageInfo(wim, i, debugMode);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                throw;
            }
        }

        private void DisplayDetailedImageInfo(Wim wim, int imageIndex, bool debugMode = false)
        {
            try
            {
                // Basic information
                string imageName = GetSafeImageProperty(wim, imageIndex, "NAME") ?? 
                                 wim.GetImageName(imageIndex) ?? "Not specified";
                string imageDesc = GetSafeImageProperty(wim, imageIndex, "DESCRIPTION") ?? 
                                 wim.GetImageDescription(imageIndex) ?? "Not specified";
                
                Console.WriteLine($"Index : {imageIndex}");
                Console.WriteLine($"Name : {imageName}");
                Console.WriteLine($"Description : {imageDesc}");

                // Original size
                string totalBytesStr = GetSafeImageProperty(wim, imageIndex, "TOTALBYTES");
                if (totalBytesStr != null && long.TryParse(totalBytesStr, out long totalBytes))
                {
                    Console.WriteLine($"Size : {ConvertToMB(totalBytes):F0} MB ({totalBytes:N0} bytes)");
                }
                else
                {
                    Console.WriteLine($"Size : Not available");
                }

                // Check if image is bootable
                string isBootable = "No";
                try
                {
                    var wimInfo = wim.GetWimInfo();
                    if (wimInfo.BootIndex == imageIndex)
                    {
                        isBootable = "Yes";
                    }
                    else
                    {
                        string bootInfo = GetSafeImageProperty(wim, imageIndex, "WINDOWS/BOOTABLE") ?? 
                                        GetSafeImageProperty(wim, imageIndex, "BOOTABLE") ??
                                        GetSafeImageProperty(wim, imageIndex, "WIM_BOOTABLE");
                        if (!string.IsNullOrEmpty(bootInfo) && (bootInfo.ToLower() == "true" || bootInfo == "1"))
                        {
                            isBootable = "Yes";
                        }
                    }
                }
                catch
                {
                    isBootable = "No";
                }
                Console.WriteLine($"WIM Bootable : {isBootable}");

                // Architecture - use extended Windows paths
                string architecture = GetSafeImageProperty(wim, imageIndex, "WINDOWS/ARCH") ?? 
                                    GetSafeImageProperty(wim, imageIndex, "ARCHITECTURE") ??
                                    GetSafeImageProperty(wim, imageIndex, "PROCESSORARCHITECTURE");
                Console.WriteLine($"Architecture : {GetArchitectureString(architecture)}");

                // HAL - use extended Windows path
                string hal = GetSafeImageProperty(wim, imageIndex, "WINDOWS/HAL") ?? 
                           GetSafeImageProperty(wim, imageIndex, "HAL") ?? 
                           GetSafeImageProperty(wim, imageIndex, "HALSYSTEM");
                Console.WriteLine($"Hal : {hal ?? "Not specified"}");

                // Version - use extended Windows paths with all variants
                string version = GetSafeImageProperty(wim, imageIndex, "WINDOWS/VERSION") ?? 
                               GetSafeImageProperty(wim, imageIndex, "WINDOWS/PRODUCTVERSION") ??
                               GetSafeImageProperty(wim, imageIndex, "WINDOWS/DISPLAYVERSION") ??
                               GetSafeImageProperty(wim, imageIndex, "VERSION") ??
                               GetSafeImageProperty(wim, imageIndex, "DISPLAYVERSION") ??
                               GetSafeImageProperty(wim, imageIndex, "PRODUCTVERSION");
                
                // Try to build version from components
                if (string.IsNullOrEmpty(version))
                {
                    string major = GetSafeImageProperty(wim, imageIndex, "WINDOWS/VERSION/MAJOR");
                    string minor = GetSafeImageProperty(wim, imageIndex, "WINDOWS/VERSION/MINOR");
                    string build = GetSafeImageProperty(wim, imageIndex, "WINDOWS/VERSION/BUILD");
                    
                    if (!string.IsNullOrEmpty(major) && !string.IsNullOrEmpty(minor))
                    {
                        version = $"{major}.{minor}";
                        if (!string.IsNullOrEmpty(build))
                        {
                            version += $".{build}";
                        }
                    }
                }
                Console.WriteLine($"Version : {version ?? "Not specified"}");

                // ServicePack Build - use new paths
                string spBuild = GetSafeImageProperty(wim, imageIndex, "WINDOWS/SERVICEPACK/BUILD") ?? 
                               GetSafeImageProperty(wim, imageIndex, "WINDOWS/VERSION/SPBUILD") ??
                               GetSafeImageProperty(wim, imageIndex, "SERVICEBUILD") ?? 
                               GetSafeImageProperty(wim, imageIndex, "SERVICEPACKBUILD") ?? 
                               GetSafeImageProperty(wim, imageIndex, "BUILD");
                Console.WriteLine($"ServicePack Build : {spBuild ?? "Not specified"}");

                // ServicePack Level - use new paths
                string spLevel = GetSafeImageProperty(wim, imageIndex, "WINDOWS/SERVICEPACK/LEVEL") ?? 
                               GetSafeImageProperty(wim, imageIndex, "WINDOWS/VERSION/SERVICPACK") ??
                               GetSafeImageProperty(wim, imageIndex, "SERVICELEVEL") ?? 
                               GetSafeImageProperty(wim, imageIndex, "SERVICEPACKLEVEL") ?? 
                               GetSafeImageProperty(wim, imageIndex, "SP");
                // If not found, it's 0 (no Service Pack)
                Console.WriteLine($"ServicePack Level : {spLevel ?? "0"}");

                // Installation - use extended paths
                string installation = GetSafeImageProperty(wim, imageIndex, "WINDOWS/INSTALLATIONTYPE") ??
                                    GetSafeImageProperty(wim, imageIndex, "INSTALLATIONTYPE") ?? 
                                    GetSafeImageProperty(wim, imageIndex, "INSTALLATION") ?? 
                                    GetSafeImageProperty(wim, imageIndex, "IMAGETYPE");
                Console.WriteLine($"Installation : {installation ?? "Not specified"}");

                // ProductType
                string productType = GetSafeImageProperty(wim, imageIndex, "WINDOWS/PRODUCTTYPE") ??
                                   GetSafeImageProperty(wim, imageIndex, "PRODUCTTYPE") ?? 
                                   GetSafeImageProperty(wim, imageIndex, "PRODUCT_TYPE");
                Console.WriteLine($"ProductType : {productType ?? "Not specified"}");

                // ProductSuite
                string productSuite = GetSafeImageProperty(wim, imageIndex, "WINDOWS/PRODUCTSUITE") ??
                                    GetSafeImageProperty(wim, imageIndex, "PRODUCTSUITE") ?? 
                                    GetSafeImageProperty(wim, imageIndex, "PRODUCT_SUITE");
                Console.WriteLine($"ProductSuite : {productSuite ?? "Not specified"}");

                // System Root
                string systemRoot = GetSafeImageProperty(wim, imageIndex, "WINDOWS/SYSTEMROOT") ??
                                  GetSafeImageProperty(wim, imageIndex, "SYSTEMROOT") ?? 
                                  GetSafeImageProperty(wim, imageIndex, "WINDOWS") ?? 
                                  GetSafeImageProperty(wim, imageIndex, "WINDIR");
                Console.WriteLine($"System Root : {systemRoot ?? "Not specified"}");
                
                // Edition - use all extended variants
                string edition = GetSafeImageProperty(wim, imageIndex, "WINDOWS/EDITION") ??
                               GetSafeImageProperty(wim, imageIndex, "WINDOWS/EDITIONID") ??
                               GetSafeImageProperty(wim, imageIndex, "WINDOWS/DISPLAYNAME") ??
                               GetSafeImageProperty(wim, imageIndex, "EDITION") ?? 
                               GetSafeImageProperty(wim, imageIndex, "EDITIONID") ?? 
                               GetSafeImageProperty(wim, imageIndex, "PRODUCTNAME") ??
                               GetSafeImageProperty(wim, imageIndex, "FLAGS") ?? imageName;
                Console.WriteLine($"Edition : {edition}");

                // Directories and Files
                string dirCountStr = GetSafeImageProperty(wim, imageIndex, "DIRCOUNT");
                Console.WriteLine($"Directories : {(dirCountStr != null && int.TryParse(dirCountStr, out int dirs) ? dirs.ToString() : "Not available")}");

                string fileCountStr = GetSafeImageProperty(wim, imageIndex, "FILECOUNT");
                Console.WriteLine($"Files : {(fileCountStr != null && int.TryParse(fileCountStr, out int files) ? files.ToString() : "Not available")}");

                // Created - use all extended variants
                string created = GetSafeImageProperty(wim, imageIndex, "CREATIONTIME") ?? 
                               GetSafeImageProperty(wim, imageIndex, "CREATED");
                
                // Try to retrieve high and low parts separately
                if (string.IsNullOrEmpty(created))
                {
                    string highPart = GetSafeImageProperty(wim, imageIndex, "CREATIONTIME/HIGHPART");
                    string lowPart = GetSafeImageProperty(wim, imageIndex, "CREATIONTIME/LOWPART");
                    if (!string.IsNullOrEmpty(highPart) && !string.IsNullOrEmpty(lowPart))
                    {
                        created = $"{highPart}:{lowPart}";
                    }
                }
                Console.WriteLine($"Created : {FormatDateTime(created)}");

                // Modified - use all extended variants
                string modified = GetSafeImageProperty(wim, imageIndex, "LASTMODIFICATIONTIME") ?? 
                                GetSafeImageProperty(wim, imageIndex, "MODIFIED");
                
                // Try to retrieve high and low parts separately
                if (string.IsNullOrEmpty(modified))
                {
                    string highPart = GetSafeImageProperty(wim, imageIndex, "LASTMODIFICATIONTIME/HIGHPART");
                    string lowPart = GetSafeImageProperty(wim, imageIndex, "LASTMODIFICATIONTIME/LOWPART");
                    if (!string.IsNullOrEmpty(highPart) && !string.IsNullOrEmpty(lowPart))
                    {
                        modified = $"{highPart}:{lowPart}";
                    }
                }
                Console.WriteLine($"Modified : {FormatDateTime(modified)}");

                // Languages - use all extended variants
                string languages = GetSafeImageProperty(wim, imageIndex, "WINDOWS/LANGUAGES") ??
                                 GetSafeImageProperty(wim, imageIndex, "WINDOWS/LANGUAGES/DEFAULT") ??
                                 GetSafeImageProperty(wim, imageIndex, "WINDOWS/LANGUAGES/FALLBACK") ??
                                 GetSafeImageProperty(wim, imageIndex, "LANGUAGES") ?? 
                                 GetSafeImageProperty(wim, imageIndex, "DEFAULT_LANGUAGE") ?? 
                                 GetSafeImageProperty(wim, imageIndex, "FALLBACK_LANGUAGE") ??
                                 GetSafeImageProperty(wim, imageIndex, "LANGUAGE");
                
                // Add "(Default)" if a language is found
                string languagesDisplay = string.IsNullOrEmpty(languages) ? "Not specified" : $"{languages} (Default)";
                Console.WriteLine($"Languages : {languagesDisplay}");

                // Enhanced debug mode
                if (debugMode)
                {
                    Console.WriteLine("\n--- COMPLETE EXPLORATION WITH YOUR LIST ---");
                    ExploreAllWimProperties(wim, imageIndex);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during extraction of image {imageIndex} details: {ex.Message}");
            }
        }

        private void ExploreAllWimProperties(Wim wim, int imageIndex)
        {
            Console.WriteLine($"=== COMPLETE METADATA EXPLORATION - IMAGE {imageIndex} ===");
            Console.WriteLine();
            
            // Complete list of properties from your class
            string[] WIM_PROPERTIES = {
                // Basic properties
                "NAME", "DESCRIPTION", "INDEX", "TOTALBYTES", "HARDLINKBYTES",
                "CREATIONTIME", "LASTMODIFICATIONTIME", "DIRCOUNT", "FILECOUNT", "VERSION",
                
                // General Windows properties
                "WINDOWS", "WINDOWS/ARCH", "WINDOWS/HAL", "WINDOWS/PRODUCTNAME", "WINDOWS/EDITIONID",
                "WINDOWS/INSTALLATIONTYPE", "WINDOWS/PRODUCTTYPE", "WINDOWS/PRODUCTSUITE",
                "WINDOWS/LANGUAGES", "WINDOWS/LANGUAGES/DEFAULT", "WINDOWS/LANGUAGES/FALLBACK", "WINDOWS/SYSTEMROOT",
                
                // Version information
                "WINDOWS/VERSION", "WINDOWS/VERSION/MAJOR", "WINDOWS/VERSION/MINOR", "WINDOWS/VERSION/BUILD",
                "WINDOWS/VERSION/SPBUILD", "WINDOWS/VERSION/SERVICPACK",
                
                // Service Pack
                "WINDOWS/SERVICEPACK", "WINDOWS/SERVICEPACK/BUILD", "WINDOWS/SERVICEPACK/LEVEL",
                
                // Edition properties
                "WINDOWS/EDITION", "WINDOWS/EDITIONID", "WINDOWS/PRODUCTVERSION", "WINDOWS/DISPLAYNAME", "WINDOWS/DISPLAYVERSION",
                
                // System properties
                "ARCHITECTURE", "BOOTABLE", "PRODUCTTYPE", "PRODUCTSUITE", "INSTALLATIONTYPE", "HAL", "SYSTEMROOT",
                
                // Dates and timestamps
                "CREATIONTIME/HIGHPART", "CREATIONTIME/LOWPART", "LASTMODIFICATIONTIME/HIGHPART", "LASTMODIFICATIONTIME/LOWPART",
                
                // Languages
                "LANGUAGES", "DEFAULT_LANGUAGE", "FALLBACK_LANGUAGE",
                
                // Additional information
                "FLAGS", "WIMBOOT", "WIM_BOOTABLE", "COMPRESSION_TYPE", "CHUNK_SIZE"
            };
            
            // Test all known properties
            Console.WriteLine("--- KNOWN PROPERTIES FROM YOUR LIST ---");
            int foundKnown = 0;
            foreach (string property in WIM_PROPERTIES)
            {
                string value = GetSafeImageProperty(wim, imageIndex, property);
                if (!string.IsNullOrEmpty(value))
                {
                    Console.WriteLine($"{property,-40} : {value}");
                    foundKnown++;
                }
            }
            Console.WriteLine($"--- {foundKnown} known properties found ---");
            
            Console.WriteLine();
            Console.WriteLine("--- DYNAMIC EXPLORATION ATTEMPT ---");
            
            // Try common variants
            string[] commonPrefixes = { "WINDOWS/", "", "SYSTEM/", "OS/", "IMAGE/" };
            string[] commonSuffixes = { 
                "VERSION", "BUILD", "MAJOR", "MINOR", "NAME", "TYPE", 
                "ARCH", "ARCHITECTURE", "HAL", "LANGUAGE", "EDITION",
                "PRODUCT", "SERVICE", "PACK", "LEVEL", "ROOT", "PATH",
                "DATE", "TIME", "CREATED", "MODIFIED", "INSTALL", "DEFAULT"
            };
            
            var additionalFound = new HashSet<string>();
            
            foreach (string prefix in commonPrefixes)
            {
                foreach (string suffix in commonSuffixes)
                {
                    string property = prefix + suffix;
                    if (!WIM_PROPERTIES.Contains(property))
                    {
                        string value = GetSafeImageProperty(wim, imageIndex, property);
                        if (!string.IsNullOrEmpty(value) && !additionalFound.Contains(property))
                        {
                            Console.WriteLine($"{property,-40} : {value}");
                            additionalFound.Add(property);
                        }
                    }
                }
            }
            
            Console.WriteLine($"--- {additionalFound.Count} additional properties found ---");
            Console.WriteLine($"--- Total: {foundKnown + additionalFound.Count} properties ---");
        }

        // Helper method to safely retrieve properties with cache
        private string? GetSafeImageProperty(Wim wim, int imageIndex, string propertyName)
        {
            if (string.IsNullOrWhiteSpace(propertyName))
                return null;

            // Create unique key for cache
            string cacheKey = $"{imageIndex}:{propertyName}";
            
            // Check cache first
            if (_propertyCache.TryGetValue(cacheKey, out string? cachedValue))
                return cachedValue;

            try
            {
                string? value = wim.GetImageProperty(imageIndex, propertyName);
                
                // Cache the result (even if null)
                _propertyCache[cacheKey] = value;
                return value;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                // Log only unexpected errors (not normal missing properties)
                _propertyCache[cacheKey] = null;
                return null;
            }
        }

        private static readonly Dictionary<string, string> ArchitectureMap = new Dictionary<string, string>
        {
            {"0", "x86"},
            {"9", "x64"},
            {"12", "ARM64"}
        };

        private static string GetArchitectureString(string? archStr)
        {
            if (string.IsNullOrWhiteSpace(archStr))
                return "Not specified";

            return ArchitectureMap.TryGetValue(archStr, out string? architecture) ? architecture : archStr;
        }

        private static string FormatDateTime(string? dateTimeStr)
        {
            if (string.IsNullOrWhiteSpace(dateTimeStr) || dateTimeStr == "Not specified")
                return "Not specified";

            // If it's a Windows FILETIME format with high and low parts (e.g., 0x01DC08B6:0x1A436C39)
            if (dateTimeStr.Contains(":") && dateTimeStr.Contains("0x"))
            {
                try
                {
                    var parts = dateTimeStr.Split(':');
                    if (parts.Length == 2)
                    {
                        // Extract and validate hexadecimal parts
                        string highPartStr = parts[0].Replace("0x", "").Trim();
                        string lowPartStr = parts[1].Replace("0x", "").Trim();
                        
                        // Length validation to avoid overflows
                        if (highPartStr.Length <= 8 && lowPartStr.Length <= 8 &&
                            uint.TryParse(highPartStr, System.Globalization.NumberStyles.HexNumber, null, out uint highPart) &&
                            uint.TryParse(lowPartStr, System.Globalization.NumberStyles.HexNumber, null, out uint lowPart))
                        {
                            // Reconstruct FILETIME (64-bit)
                            long fileTimeValue = ((long)highPart << 32) | lowPart;
                            
                            // FILETIME range validation (between 1601 and 3000)
                            if (fileTimeValue > 0 && fileTimeValue < 0x7FFFFFFFFFFFFFFF)
                            {
                                DateTime convertedDateTime = DateTime.FromFileTime(fileTimeValue);
                                // Year validation to avoid aberrant dates
                                if (convertedDateTime.Year >= 1990 && convertedDateTime.Year <= 2050)
                                {
                                    return convertedDateTime.ToString("dd/MM/yyyy HH:mm:ss");
                                }
                            }
                        }
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    return "Invalid date";
                }
                catch (Exception)
                {
                    return dateTimeStr;
                }
            }

            // Try to parse different date formats with validation
            if (DateTime.TryParse(dateTimeStr, out DateTime parsedDateTime))
            {
                // Year validation
                if (parsedDateTime.Year >= 1990 && parsedDateTime.Year <= 2050)
                {
                    return parsedDateTime.ToString("dd/MM/yyyy HH:mm:ss");
                }
            }

            // If it's a Windows timestamp (FILETIME) with validation
            if (long.TryParse(dateTimeStr, out long fileTime) && fileTime > 0 && fileTime < 0x7FFFFFFFFFFFFFFF)
            {
                try
                {
                    DateTime dt = DateTime.FromFileTime(fileTime);
                    if (dt.Year >= 1990 && dt.Year <= 2050)
                    {
                        return dt.ToString("dd/MM/yyyy HH:mm:ss");
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    return "Invalid date";
                }
                catch (Exception)
                {
                    return dateTimeStr;
                }
            }

            return dateTimeStr;
        }

        // Unit conversion method
        private static double ConvertToMB(long bytes) => bytes / (1024.0 * 1024.0);
    }
}
