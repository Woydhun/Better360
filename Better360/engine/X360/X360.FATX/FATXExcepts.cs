using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.FATX
{
	[DebuggerStepThrough]
	public static class FATXExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xPartitionExcept = new Exception("Partition error");

		[CompilerGenerated]
		private static readonly Exception xDriveExcept = new Exception("Not a FATX Drive");

		[CompilerGenerated]
		private static readonly Exception xSizeExcept = new Exception("Out device has not enough memory");

		[CompilerGenerated]
		private static readonly Exception xValidExcept = new Exception("Not a valid instance");

		[CompilerGenerated]
		private static readonly Exception xTypeConflict = new Exception("Not a folder");

		[CompilerGenerated]
		private static readonly Exception xFolderContents = new Exception("Folder has contents");

		public static Exception PartitionExcept
		{
			get
			{
				return xPartitionExcept;
			}
		}

		public static Exception DriveExcept
		{
			get
			{
				return xDriveExcept;
			}
		}

		public static Exception SizeExcept
		{
			get
			{
				return xSizeExcept;
			}
		}

		public static Exception ValidExcept
		{
			get
			{
				return xValidExcept;
			}
		}

		public static Exception TypeConflict
		{
			get
			{
				return xTypeConflict;
			}
		}

		public static Exception FolderContents
		{
			get
			{
				return xFolderContents;
			}
		}
	}
}
