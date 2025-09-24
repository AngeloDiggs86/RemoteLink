using RemoteLink.Debug;
using RemoteLink.Events;
using RemoteLink.Network;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static RemoteLink.Debug.Logger;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ProgressBar;


namespace RemoteLink.helpers
{
    public class FilePackage
    {
        public string FileName { get; set; }
        public byte[] Content { get; set; }
    }
    public static class ClipboardMonitor
    {
        // Helper method to execute clipboard operations on the STA thread
        private static void ExecuteOnSTAThread(Action action)
        {
            // Check if the current thread is the UI thread (STA)
            if (Control.FromHandle(Process.GetCurrentProcess().MainWindowHandle).InvokeRequired)
            {
                // Marshal the operation to the UI thread
                Control.FromHandle(Process.GetCurrentProcess().MainWindowHandle).Invoke(action);
            }
            else
            {
                // If already on STA thread, run the action directly
                action.Invoke();
            }
        }

        public static void SetClipboard(byte[] clipboardData) 
        {
            int format = clipboardData[0];

            switch (format) 
            { 
                case 0:
                    SetText(clipboardData);
                    break;
                case 1:
                    SetImage(clipboardData);
                    break;
                case 2:
                    FileHandler.BeginFileTransfer();
                    //SetFilesDropList(clipboardData);
                    break;
            }
        }

        // Get clipboard text
        public static string GetText()
        {
            string clipboardText = string.Empty;
            ExecuteOnSTAThread(() =>
            {
                if (Clipboard.ContainsText())
                {
                    clipboardText = Clipboard.GetText(TextDataFormat.Text);
                    Logger.Log(clipboardText);
                }
            });
            return clipboardText;
        }

        // Set clipboard text
        private static void SetText(byte[] clipboardText)
        {
            string text = Encoding.UTF8.GetString(clipboardText, 1, clipboardText.Length - 1);
            ExecuteOnSTAThread(() =>
            {
                try
                {
                    Clipboard.SetText(text);
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error setting clipboard text: {ex.Message}");
                }
            });
        }

        // Get clipboard image
        public static Image GetImage()
        {
            Image clipboardImage = null;
            ExecuteOnSTAThread(() =>
            {
                if (Clipboard.ContainsImage())
                {
                    clipboardImage = Clipboard.GetImage();
                }
            });
            return clipboardImage;
        }

        // Set clipboard image
        private static void SetImage(byte[] clipboardImage)
        {
            ExecuteOnSTAThread(() =>
            {
                try
                {
                    // Skip the first byte (or bytes) that represent the unwanted header or character
                    byte[] trimmedImageData = clipboardImage.Skip(1).ToArray(); // Skips the first byte
                    // Load the image from the trimmed byte array
                    using (MemoryStream ms = new MemoryStream(trimmedImageData))
                    {
                        Image image = Image.FromStream(ms);
                        Bitmap bitmap = new Bitmap(image);  // Temporary
                        Clipboard.SetImage(bitmap);
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error setting clipboard image: {ex.Message}");
                }
            });
        }


        // Get clipboard files
        public static List<string> GetFileDropList() // Depricated
        {
            List<string> filePaths = new List<string>();
            ExecuteOnSTAThread(() =>
            {
                var fileDropList = Clipboard.GetFileDropList();
                foreach (string file in fileDropList)
                {
                    filePaths.Add(file);
                }
            });
            return filePaths;
        }

        private static void SetFilesDropList(byte[] filePackageBytes) // Depricated 
        {
            ExecuteOnSTAThread(() =>
            {
                try
                {
                    byte[] trimmedFilePackageBytes = filePackageBytes.Skip(1).ToArray();
                    List<FilePackage> filePackages = FileHandler.DeserializeFolderStructure(trimmedFilePackageBytes);
                    Logger.Log("Hello");

                    int dirCount = 0;

                    if (filePackages.Count > 0)
                    {
                        string tempRoot = Path.Combine(Path.GetTempPath(), "RemoteLinkExtract");

                        Logger.Log($"Processing: {filePackages.Count}");

                        if (Directory.Exists(tempRoot))
                            Directory.Delete(tempRoot, true);

                        Directory.CreateDirectory(tempRoot);

                        var fileDropList = new System.Collections.Specialized.StringCollection();

                        foreach (var package in filePackages)
                        {
                            Logger.Log($"Processing: {package.FileName}");
                            string relativePath = package.FileName.TrimStart('/', '\\');
                            Logger.Log($"Relative Path: {relativePath}");
                            string fullPath = Path.Combine(tempRoot, relativePath);
                            Logger.Log($"Full Path: {fullPath}");
                            bool isDirectory = package.Content == null || package.Content.Length == 0;

                            if (isDirectory)
                            {
                                Directory.CreateDirectory(fullPath);
                                Logger.Log($"Created: {fullPath}");
                                // Optional dummy to make it non-empty
                                File.WriteAllText(Path.Combine(fullPath, ".placeholder"), "dummy");
                            }
                            else
                            {
                                string parentDir = Path.GetDirectoryName(fullPath);
                                if (!Directory.Exists(parentDir))
                                    Directory.CreateDirectory(parentDir);

                                File.WriteAllBytes(fullPath, package.Content);
                            }
                        }

                        // Add only the top-level folder to clipboard drop list
                        string rootFolderName = filePackages[0].FileName.Split('/')[0];
                        string fullRootPath = Path.Combine(tempRoot, rootFolderName);
                        if (Directory.Exists(fullRootPath))
                        {
                            fileDropList.Add(fullRootPath);
                            Clipboard.SetFileDropList(fileDropList);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error setting clipboard files: {ex.Message}");
                }
            });
        }

        // Check if clipboard contains text
        public static bool ContainsText()
        {
            bool containsText = false;
            ExecuteOnSTAThread(() =>
            {
                containsText = Clipboard.ContainsText();
            });
            return containsText;
        }

        public static bool ContainsImage()
        {
            bool containsImage = false;
            ExecuteOnSTAThread(() =>
            {
                containsImage = Clipboard.ContainsImage();
            });
            return containsImage;
        }

        public static bool ContainsFileDropList()
        {
            bool containsFileDropList = false;
            ExecuteOnSTAThread(() =>
            {
                containsFileDropList = Clipboard.ContainsFileDropList();
            });
            return containsFileDropList;
        }
    }

    public static class RLPClient
    {
        public static void UseFTP()
        {

        }

        public static void UseTCP() 
        { 
        
        }

        public static void UseUDP()
        {

        }
    }

    public static class FileHandler 
    {
        private static string tempRoot;
        public enum TransferStatus
        {
            Idle,
            InProgress,
            Completed,
            Failed
        }

        public static TransferStatus Status { get; private set; }

        public static void BeginFileTransfer() // Depricated 
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "RemoteLinkExtract");

            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, true);
            Directory.CreateDirectory(tempRoot);
        }

        public static void FileStreamRoutine(ClipboardEvent clipboardEvent) // Depricated
        {
            if (clipboardEvent.Formats != ClipboardFormats.FileDropList || clipboardEvent.FilePaths == null || clipboardEvent.FilePaths.Count == 0)
            {
                Logger.Log("Invalid clipboard event or no file paths provided.", LogLevel.ERROR);
                return;
            }

            Thread FStreamThread = new Thread(() =>
            {
                try
                {
                    Logger.Log("Starting file transfer...", LogLevel.INFO);

                    foreach (var chunk in SerializeFolderStructure(clipboardEvent.FilePaths))
                    {
                        //RLNetwork.client.SendEvent(chunk); // Replace with actual network send method
                        //Thread.Sleep(1); // Optional: slight delay between sends if needed
                    }

                    Logger.Log("File transfer completed.", LogLevel.INFO);
                }
                catch (Exception ex)
                {
                    Logger.Log("FileStreamRoutine failed: " + ex.Message, LogLevel.ERROR);
                }
            });

            FStreamThread.IsBackground = true;
            FStreamThread.Start();
        }

       
        public static IEnumerable<byte[]> SerializeFolderStructure(List<string> paths, int chunkSize = 1024 * 1024) // Depricated
        {
            int count = 0;
            List<FilePackage> packages = new List<FilePackage>();
            MakeFilePackage(ref packages, paths);

            foreach (var filePackage in packages)
            {
                // Step 1: Filename packet: [0x07][0x02][length][filename]
                byte[] fileNameBytes = Encoding.UTF8.GetBytes(filePackage.FileName);
                byte[] fileNamePacket = new byte[2 + 4 + fileNameBytes.Length];
                fileNamePacket[0] = 0x07;
                fileNamePacket[1] = 0x02;
                Array.Copy(BitConverter.GetBytes(fileNameBytes.Length), 0, fileNamePacket, 2, 4);
                Array.Copy(fileNameBytes, 0, fileNamePacket, 6, fileNameBytes.Length);
                yield return fileNamePacket;
                
                if (filePackage.Content.Length == 0)
                {
                    Logger.Log("Detected directory, skipping chunk data.");
                    continue;
                }

                // Step 2: Split file content into chunks
                List<byte[]> chunks = GetFileChunks(filePackage.Content, chunkSize);
                int numberOfChunks = chunks.Count;
                Logger.Log(numberOfChunks);
                // Step 3: Send number of chunks: [0x07][0x02][4-byte chunk count]
                byte[] chunkCountPacket = new byte[2 + 4];
                chunkCountPacket[0] = 0x07;
                chunkCountPacket[1] = 0x02;
                Array.Copy(BitConverter.GetBytes(numberOfChunks), 0, chunkCountPacket, 2, 4);
                yield return chunkCountPacket;

                // Step 4: Send each chunk: [0x07][0x02][length][chunkData]
                foreach (var chunk in chunks)
                {
                    //Logger.Log("Count: " + count++);
                    byte[] chunkPacket = new byte[2 + 4 + chunk.Length];
                    chunkPacket[0] = 0x07;
                    chunkPacket[1] = 0x02;
                    Array.Copy(BitConverter.GetBytes(chunk.Length), 0, chunkPacket, 2, 4);
                    Array.Copy(chunk, 0, chunkPacket, 6, chunk.Length);

                    yield return chunkPacket;
                }
            }
        }

        private static List<byte[]> GetFileChunks(byte[] fileContent, int chunkSize) // Depricated
        {
            List<byte[]> chunks = new List<byte[]>();

            int totalChunks = (int)Math.Ceiling((double)fileContent.Length / chunkSize);

            for (int i = 0; i < totalChunks; i++)
            {
                byte[] chunk = fileContent.Skip(i * chunkSize).Take(chunkSize).ToArray();
                chunks.Add(chunk);
            }

            return chunks;
        }

        public static List<FilePackage> DeserializeFolderStructure(byte[] data) // Depricated
        {
            List<FilePackage> filePackages = new List<FilePackage>();

            using (MemoryStream ms = new MemoryStream(data))
            using (BinaryReader reader = new BinaryReader(ms))
            {
                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    // [length][filename]
                    int fileNameLength = reader.ReadInt32();
                    byte[] fileNameBytes = reader.ReadBytes(fileNameLength);
                    string fileName = Encoding.UTF8.GetString(fileNameBytes);

                    // Detect if this is a directory (ends with slash)
                    if (fileName.EndsWith("/") || fileName.EndsWith("\\"))
                    {
                        Logger.Log("Detected directory, skipping chunk read.");
                        filePackages.Add(new FilePackage
                        {
                            FileName = fileName,
                            Content = null // Or Array.Empty<byte>() if preferred
                        });

                        continue;
                    }

                    // Otherwise it's a file, so read its chunk data
                    int numberOfChunks = reader.ReadInt32();
                    Logger.Log("Chunk count: " + numberOfChunks);
                    List<byte> fileContent = new List<byte>();

                    for (int i = 0; i < numberOfChunks; i++)
                    {
                        int chunkLength = reader.ReadInt32();
                        byte[] chunkData = reader.ReadBytes(chunkLength);
                        fileContent.AddRange(chunkData);
                    }

                    filePackages.Add(new FilePackage
                    {
                        FileName = fileName,
                        Content = fileContent.ToArray()
                    });
                }
            }

            return filePackages;
        }



        /*public static List<FilePackage> DeserializeFolderStructure(byte[] data)
        {
            List<FilePackage> filePackages = new List<FilePackage>();

            using (MemoryStream ms = new MemoryStream(data))
            using (BinaryReader reader = new BinaryReader(ms))
            {
                // Start reading the stream from the correct position
                reader.BaseStream.Seek(1, SeekOrigin.Begin);

                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    // Read the file name length
                    int fileNameLength = reader.ReadInt32();
                    byte[] fileNameBytes = reader.ReadBytes(fileNameLength);
                    string fileName = Encoding.UTF8.GetString(fileNameBytes);

                    // Read the number of chunks
                    int numberOfChunks = reader.ReadInt32();

                    // Collect all the chunks for this file
                    List<byte> fileContent = new List<byte>();

                    for (int i = 0; i < numberOfChunks; i++)
                    {
                        // Read the chunk length
                        int chunkLength = reader.ReadInt32();

                        // Read the chunk data
                        byte[] chunkData = reader.ReadBytes(chunkLength);

                        // Add the chunk data to the full file content
                        fileContent.AddRange(chunkData);
                    }

                    // Add the deserialized file package (after all chunks are collected)
                    filePackages.Add(new FilePackage
                    {
                        FileName = fileName,
                        Content = fileContent.ToArray()
                    });
                }
            }

            return filePackages;
        }*/

        /*public static List<FilePackage> DeserializeFolderStructure(byte[] data)
        {
            List<FilePackage> filePackages = new List<FilePackage>();

            using (MemoryStream ms = new MemoryStream(data))
            using (BinaryReader reader = new BinaryReader(ms))
            {
                reader.BaseStream.Seek(1, SeekOrigin.Begin);
                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    int fileNameLength = reader.ReadInt32();
                    byte[] fileNameBytes = reader.ReadBytes(fileNameLength);
                    string fileName = Encoding.UTF8.GetString(fileNameBytes);

                    int fileContentLength = reader.ReadInt32();
                    byte[] fileContentBytes = reader.ReadBytes(fileContentLength);

                    filePackages.Add(new FilePackage
                    {
                        FileName = fileName,
                        Content = fileContentBytes
                    });
                }
            }

            return filePackages;
        }*/

        public static void MakeFilePackage(ref List<FilePackage> packages, List<string> paths) // Depricated
        {
            foreach (var rootPath in paths)
            {
                string rootFolderName = new DirectoryInfo(rootPath).Name;

                if (Directory.Exists(rootPath))
                {
                    // Step 1: Add the root directory itself
                    packages.Add(new FilePackage
                    {
                        FileName = rootFolderName + '/',
                        Content = new byte[0]
                    });

                    // Step 2: Add all directories (including empty ones)
                    foreach (var dir in Directory.GetDirectories(rootPath, "*", SearchOption.AllDirectories))
                    {
                        string relativeDir = Path.Combine(
                            rootFolderName,
                            GetRelativePath(rootPath, dir)
                        ).Replace("\\", "/");

                        packages.Add(new FilePackage
                        {
                            FileName = relativeDir + '/', // Mark folder
                            Content = new byte[0]
                        });
                    }

                    // Step 3: Add all files
                    foreach (var file in Directory.GetFiles(rootPath, "*", SearchOption.AllDirectories))
                    {
                        string relativeFilePath = Path.Combine(
                            rootFolderName,
                            GetRelativePath(rootPath, file)
                        ).Replace("\\", "/");

                        byte[] content = File.ReadAllBytes(file);

                        packages.Add(new FilePackage
                        {
                            FileName = relativeFilePath,
                            Content = content
                        });
                    }
                }
                else if (File.Exists(rootPath))
                {
                    string relativeFilePath = rootFolderName;
                    byte[] content = File.ReadAllBytes(rootPath);

                    packages.Add(new FilePackage
                    {
                        FileName = relativeFilePath,
                        Content = content
                    });
                }
            }
        }

        private static string GetRelativePath(string rootPath, string fullPath) // Depricated
        {
            // Normalize paths to use forward slashes
            rootPath = rootPath.Replace("\\", "/");
            fullPath = fullPath.Replace("\\", "/");

            Uri rootUri = new Uri(rootPath.EndsWith("/") ? rootPath : rootPath + "/");
            Uri fullUri = new Uri(fullPath);

            Uri relativeUri = rootUri.MakeRelativeUri(fullUri);

            // Return the relative path with forward slashes
            return Uri.UnescapeDataString(relativeUri.ToString());
        }
    }
}
