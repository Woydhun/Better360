using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AvatarGallery
{
    // Chooses a folder in the normal Windows Explorer window. .NET Framework only offers the old small tree.
    public static class FolderPicker
    {
        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        class OpenDialog { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, IntPtr types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetResult(out IShellItem item);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr context, ref Guid handler, ref Guid type, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid type, out IShellItem item);

        // Returns null when the person cancels.
        public static string Show(Window owner, string title, string start)
        {
            const uint PickFolders = 0x20, OnlyRealFolders = 0x40, FileSystemPath = 0x80058000;
            var dialog = (IFileDialog)new OpenDialog();
            try
            {
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | PickFolders | OnlyRealFolders);
                dialog.SetTitle(title);
                dialog.SetOkButtonLabel("Choose this folder");
                if (!string.IsNullOrEmpty(start) && Directory.Exists(start))
                {
                    IShellItem folder;
                    Guid type = typeof(IShellItem).GUID;
                    try { SHCreateItemFromParsingName(Path.GetFullPath(start), IntPtr.Zero, ref type, out folder); dialog.SetFolder(folder); }
                    catch (Exception e) { if (!(e is COMException || e is IOException || e is UnauthorizedAccessException)) throw; }     // then it opens where it was last time
                }
                int result = dialog.Show(owner == null ? IntPtr.Zero : new WindowInteropHelper(owner).Handle);
                if (result == unchecked((int)0x800704C7)) return null;      // cancelled
                Marshal.ThrowExceptionForHR(result);
                IShellItem chosen;
                string path;
                dialog.GetResult(out chosen);
                chosen.GetDisplayName(FileSystemPath, out path);
                return path;
            }
            finally { Marshal.ReleaseComObject(dialog); }
        }
    }
}
