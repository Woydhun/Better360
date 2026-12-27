using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace X360.IO
{
	[DebuggerStepThrough]
	public sealed class Drive
	{
		[Flags]
		public enum FlagsAndAttributes : uint
		{
			ReadOnly = 1u,
			Hidden = 2u,
			System = 4u,
			Directory = 0x10u,
			Archive = 0x20u,
			Device = 0x40u,
			Normal = 0x80u,
			Temporary = 0x100u,
			SparseFile = 0x200u,
			ReparsePoint = 0x400u,
			Compressed = 0x800u,
			Offline = 0x1000u,
			NotContentIndexed = 0x2000u,
			Encrypted = 0x4000u,
			Write_Through = 0x80000000u,
			Overlapped = 0x40000000u,
			NoBuffering = 0x20000000u,
			RandomAccess = 0x10000000u,
			SequentialScan = 0x8000000u,
			DeleteOnClose = 0x4000000u,
			BackupSemantics = 0x2000000u,
			PosixSemantics = 0x1000000u,
			OpenReparsePoint = 0x200000u,
			OpenNoRecall = 0x100000u,
			FirstPipeInstance = 0x80000u
		}

		[CompilerGenerated]
		private SafeFileHandle xSFH;

		[CompilerGenerated]
		private byte xIndex;

		[CompilerGenerated]
		private DiskGeometry xGeom;

		[CompilerGenerated]
		private DeviceType xType;

		private byte IndexOrLetter
		{
			get
			{
				return xIndex;
			}
		}

		internal SafeFileHandle Handle
		{
			get
			{
				return xSFH;
			}
		}

		public bool Accessed
		{
			get
			{
				if (xSFH != null)
				{
					return !xSFH.IsInvalid;
				}
				return false;
			}
		}

		public DiskGeometry Geometry
		{
			get
			{
				return xGeom;
			}
		}

		public DeviceType Type
		{
			get
			{
				return xType;
			}
		}

		public string DeviceName
		{
			get
			{
				if (xType == DeviceType.PhysicalDrive)
				{
					return xType.ToString() + xIndex;
				}
				char c = (char)xIndex;
				return c + ":";
			}
		}

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern SafeFileHandle CreateFile(string lpFileName, FileAccess dwDesiredAccess, FileShare dwShareMode, IntPtr lpSecurityAttributes, FileMode dwCreationDisposition, FlagsAndAttributes dwFlagsAndAttributes, IntPtr hTemplateFile);

		[DllImport("kernel32.dll")]
		private static extern bool DeviceIoControl(SafeHandle hDevice, uint dwIoControlCode, IntPtr lpInBuffer, uint nInBufferSize, ref DiskGeometry lpOutBuffer, uint nOutBufferSize, out uint lpBytesReturned, IntPtr lpOverlapped);

		public Drive(byte index)
		{
			xIndex = index;
			xType = DeviceType.PhysicalDrive;
			MakeHandle();
			GetGeom();
		}

		public Drive(char Letter)
		{
			xIndex = (byte)Letter;
			xType = DeviceType.LogicalDrive;
			MakeHandle();
			GetGeom();
		}

		public Drive(byte index, DeviceType xtype)
		{
			xIndex = index;
			xType = xtype;
			MakeHandle();
			GetGeom();
		}

		internal void GetGeom()
		{
			xGeom = default(DiskGeometry);
			uint lpBytesReturned;
			DeviceIoControl(xSFH, 458752u, IntPtr.Zero, 0u, ref xGeom, (uint)Marshal.SizeOf(typeof(DiskGeometry)), out lpBytesReturned, IntPtr.Zero);
		}

		internal void MakeHandle()
		{
			try
			{
				xSFH.Close();
			}
			catch
			{
			}
			xSFH = CreateFile("\\\\.\\" + DeviceName.ToUpper(), FileAccess.ReadWrite, FileShare.ReadWrite, IntPtr.Zero, FileMode.Open, FlagsAndAttributes.Device | FlagsAndAttributes.Write_Through | FlagsAndAttributes.NoBuffering, IntPtr.Zero);
		}
	}
}
