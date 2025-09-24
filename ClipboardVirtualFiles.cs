using RemoteLink.Debug;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;



namespace RemoteLink.ClipboardVirtualFiles
{
    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("3D8B0590-F691-11d2-8EA9-006097DF5BD4")]

    public interface IAsyncOperation
    {
        void SetAsyncMode([MarshalAs(UnmanagedType.Bool)] bool fDoOpAsync);
        void GetAsyncMode([MarshalAs(UnmanagedType.Bool)] out bool pfIsOpAsync);
        void StartOperation(IBindCtx pbcReserved);
        void InOperation([MarshalAs(UnmanagedType.Bool)] out bool pfInAsyncOp);
        void EndOperation(int hResult, IBindCtx pbcReserved, uint dwEffects);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct FILEDESCRIPTORW
    {
        public uint dwFlags;
        public Guid clsid;
        public System.Drawing.Size sizel;
        public System.Drawing.Point pointl;
        public uint dwFileAttributes;
        public FILETIME ftCreationTime;
        public FILETIME ftLastAccessTime;
        public FILETIME ftLastWriteTime;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string cFileName;
    }

    public static class Ole
    {
        [DllImport("ole32.dll")]
        public static extern int OleSetClipboard(IDataObject pDataObj);

        [DllImport("ole32.dll")]
        public static extern int OleInitialize(IntPtr pvReserved);

        [DllImport("ole32.dll")]
        public static extern void OleUninitialize();

        [DllImport("ole32.dll")]
        public static extern int CreateStreamOnHGlobal(IntPtr hGlobal, bool fDeleteOnRelease, out IStream ppstm);
    }

    public static class FD
    {
        public const uint WRITESTIME = 0x00000020;
        public const uint FILENAME = 0x00000008;
        public const uint FILESIZE = 0x00000040;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FILETIME
    {
        public int dwLowDateTime;
        public int dwHighDateTime;
    }

    public class VirtualFileDataObject : IDataObject
    {
        // Implement your virtual file metadata structure here
        // For example:
        private readonly VirtualFile[] _virtualFiles;

        public VirtualFileDataObject(VirtualFile[] files)
        {
            _virtualFiles = files;
        }

        public object GetData(string format, bool autoConvert)
        {
            return GetData(format);
        }

        public object GetData(Type format)
        {
            return GetData(format.FullName);
        }

        public object GetData(string format)
        {
            if (format == NativeFormats.CFSTR_FILEDESCRIPTORW)
            {
                return BuildFileGroupDescriptor();
            }
            else if (format == NativeFormats.CFSTR_FILECONTENTS)
            {
                // This will be called for each file being requested
                return new VirtualFileContentsProvider(_virtualFiles);
            }
            return null;
        }

        public bool GetDataPresent(string format, bool autoConvert)
        {
            return GetDataPresent(format);
        }

        public bool GetDataPresent(Type format)
        {
            return GetDataPresent(format.FullName);
        }

        public bool GetDataPresent(string format)
        {
            return format == NativeFormats.CFSTR_FILEDESCRIPTORW ||
                   format == NativeFormats.CFSTR_FILECONTENTS;
        }

        public string[] GetFormats(bool autoConvert)
        {
            return GetFormats();
        }

        public string[] GetFormats()
        {
            return new string[] { NativeFormats.CFSTR_FILEDESCRIPTORW, NativeFormats.CFSTR_FILECONTENTS };
        }

        public void SetData(string format, bool autoConvert, object data)
        {
            // Not needed for virtual file send
        }

        public void SetData(Type format, object data)
        {
            // Not needed for virtual file send
        }

        public void SetData(string format, object data)
        {
            // Not needed for virtual file send
        }

        private MemoryStream BuildFileGroupDescriptor()
        {
            var ms = new MemoryStream();
            var writer = new BinaryWriter(ms);

            writer.Write((uint)_virtualFiles.Length); // cItems

            foreach (var file in _virtualFiles)
            {
                var descriptor = new FILEDESCRIPTORW();
                descriptor.dwFlags = FD.FILESIZE | FD.WRITESTIME | FD.FILENAME;
                descriptor.nFileSizeHigh = (uint)(file.Length >> 32);
                descriptor.nFileSizeLow = (uint)(file.Length & 0xFFFFFFFF);
                descriptor.ftLastWriteTime = DateTimeToFileTime(file.LastWriteTime);
                descriptor.cFileName = file.Name;

                WriteFileDescriptor(writer, descriptor);
            }

            ms.Position = 0;
            return ms;
        }

        public static FILETIME DateTimeToFileTime(DateTime time)
        {
            long fileTime = time.ToFileTimeUtc();
            FILETIME ft;
            ft.dwLowDateTime = (int)(fileTime & 0xFFFFFFFF);
            ft.dwHighDateTime = (int)(fileTime >> 32);
            return ft;
        }

        private void WriteFileDescriptor(BinaryWriter writer, FILEDESCRIPTORW descriptor)
        {
            writer.Write(descriptor.dwFlags);
            writer.Write(descriptor.clsid.ToByteArray());
            writer.Write(descriptor.sizel.Width);
            writer.Write(descriptor.sizel.Height);
            writer.Write(descriptor.pointl.X);
            writer.Write(descriptor.pointl.Y);
            writer.Write(descriptor.dwFileAttributes);
            writer.Write(descriptor.ftCreationTime.dwLowDateTime);
            writer.Write(descriptor.ftCreationTime.dwHighDateTime);
            writer.Write(descriptor.ftLastAccessTime.dwLowDateTime);
            writer.Write(descriptor.ftLastAccessTime.dwHighDateTime);
            writer.Write(descriptor.ftLastWriteTime.dwLowDateTime);
            writer.Write(descriptor.ftLastWriteTime.dwHighDateTime);
            writer.Write(descriptor.nFileSizeHigh);
            writer.Write(descriptor.nFileSizeLow);

            // Pad string to 260 wchar (520 bytes)
            var nameBytes = new byte[520];
            Encoding.Unicode.GetBytes(descriptor.cFileName, 0, descriptor.cFileName.Length, nameBytes, 0);
            writer.Write(nameBytes);
        }

        public void GetData(ref FORMATETC format, out STGMEDIUM medium)
        {
            medium = new STGMEDIUM();
          
            if (format.cfFormat == System.Windows.Forms.DataFormats.GetFormat(NativeFormats.CFSTR_FILECONTENTS).Id &&
                (format.tymed & TYMED.TYMED_ISTREAM) != 0 &&
                format.lindex >= 0 &&
                format.lindex < _virtualFiles.Length)
            {
                var file = _virtualFiles[format.lindex];

                try
                {
                    var stream = file.StreamProvider.Invoke();
                    var comStream = new ManagedToComStreamWrapper(stream);

                    medium.tymed = TYMED.TYMED_ISTREAM;
                    medium.unionmember = Marshal.GetComInterfaceForObject(comStream, typeof(IStream));
                    medium.pUnkForRelease = null;
                }
                catch (Exception ex)
                {
                    Logger.Log("Error returning file content: " + ex.Message);
                    throw;
                }
            }
            else
            {
                throw new NotImplementedException("Unsupported format or lindex.");
            }
        }

        public void GetDataHere(ref FORMATETC format, ref STGMEDIUM medium)
        {
            throw new NotImplementedException();
        }

        public int QueryGetData(ref FORMATETC format)
        {
            throw new NotImplementedException();
        }

        public int GetCanonicalFormatEtc(ref FORMATETC formatIn, out FORMATETC formatOut)
        {
            throw new NotImplementedException();
        }

        public void SetData(ref FORMATETC formatIn, ref STGMEDIUM medium, bool release)
        {
            throw new NotImplementedException();
        }

        public IEnumFORMATETC EnumFormatEtc(DATADIR direction)
        {
            throw new NotImplementedException();
        }

        public int DAdvise(ref FORMATETC pFormatetc, ADVF advf, IAdviseSink adviseSink, out int connection)
        {
            throw new NotImplementedException();
        }

        public void DUnadvise(int connection)
        {
            throw new NotImplementedException();
        }

        public int EnumDAdvise(out IEnumSTATDATA enumAdvise)
        {
            throw new NotImplementedException();
        }
    }

    [ComVisible(true)]
    public class ManagedToComStreamWrapper : IStream
    {
        private readonly Stream _stream;

        public ManagedToComStreamWrapper(Stream stream)
        {
            _stream = stream;
        }

        public void Read(byte[] pv, int cb, IntPtr pcbRead)
        {
            int bytesRead = _stream.Read(pv, 0, cb);
            if (pcbRead != IntPtr.Zero)
                Marshal.WriteInt32(pcbRead, bytesRead);
        }

        public void Write(byte[] pv, int cb, IntPtr pcbWritten)
        {
            _stream.Write(pv, 0, cb);
            if (pcbWritten != IntPtr.Zero)
                Marshal.WriteInt32(pcbWritten, cb);
        }

        public void Seek(long dlibMove, int dwOrigin, IntPtr plibNewPosition)
        {
            long pos = _stream.Seek(dlibMove, (SeekOrigin)dwOrigin);
            if (plibNewPosition != IntPtr.Zero)
                Marshal.WriteInt64(plibNewPosition, pos);
        }

        public void SetSize(long libNewSize) => _stream.SetLength(libNewSize);

        public void CopyTo(IStream pstm, long cb, IntPtr pcbRead, IntPtr pcbWritten)
        {
            const int bufferSize = 4096;
            byte[] buffer = new byte[bufferSize];
            long remaining = cb;
            long totalRead = 0;
            long totalWritten = 0;

            while (remaining > 0)
            {
                int toRead = (int)Math.Min(bufferSize, remaining);
                int read = _stream.Read(buffer, 0, toRead);
                if (read == 0) break;

                totalRead += read;
                remaining -= read;

                pstm.Write(buffer, read, IntPtr.Zero);
                totalWritten += read;
            }

            if (pcbRead != IntPtr.Zero) Marshal.WriteInt64(pcbRead, totalRead);
            if (pcbWritten != IntPtr.Zero) Marshal.WriteInt64(pcbWritten, totalWritten);
        }

        public void Commit(int grfCommitFlags) => _stream.Flush();

        public void Revert() => throw new NotSupportedException();

        public void LockRegion(long libOffset, long cb, int dwLockType) => throw new NotSupportedException();

        public void UnlockRegion(long libOffset, long cb, int dwLockType) => throw new NotSupportedException();

        public void Stat(out System.Runtime.InteropServices.ComTypes.STATSTG pstatstg, int grfStatFlag)
        {
            pstatstg = new System.Runtime.InteropServices.ComTypes.STATSTG
            {
                cbSize = _stream.Length,
                type = 2 // STGTY_STREAM
            };
        }

        public void Clone(out IStream ppstm) => throw new NotSupportedException();
    }

    public static class NativeFormats
    {
        public const string CFSTR_FILEDESCRIPTORW = "FileGroupDescriptorW";
        public const string CFSTR_FILECONTENTS = "FileContents";
    }

    public class VirtualFile
    {
        public string Name { get; set; } // e.g. FolderA/File.txt
        public Func<Stream> StreamProvider { get; set; } // Provides stream on demand
        public long Length { get; set; }
        public DateTime LastWriteTime { get; set; }
        public bool IsDirectory { get; set; }
    }

    public class VirtualFileContentsProvider : IAsyncOperation
    {
        private readonly VirtualFile[] _files;
        private bool _asyncMode = false;
        private bool _inOperation = false;

        public VirtualFileContentsProvider(VirtualFile[] files)
        {
            _files = files;
        }

        public void SetAsyncMode([MarshalAs(UnmanagedType.Bool)] bool fDoOpAsync)
        {
            _asyncMode = fDoOpAsync;
        }

        public void GetAsyncMode([MarshalAs(UnmanagedType.Bool)] out bool pfIsOpAsync)
        {
            pfIsOpAsync = _asyncMode;
        }

        public void StartOperation(IBindCtx pbcReserved)
        {
            _inOperation = true;

            // Optional: Notify logging / backend system that transfer is starting
            Logger.Log("Async file paste operation started.");
        }

        public void InOperation([MarshalAs(UnmanagedType.Bool)] out bool pfInAsyncOp)
        {
            pfInAsyncOp = _inOperation;
        }

        public void EndOperation(int hResult, IBindCtx pbcReserved, uint dwEffects)
        {
            _inOperation = false;

            // Clean up any temp resources or notify backend
            Logger.Log("Async file paste operation completed.");
        }

        // This class would need to implement IComDataObject and respond to CFSTR_FILECONTENTS requests
        // Windows will query by index (0-based index for each file)
        // TODO: Implement stream response logic here
    }
}
