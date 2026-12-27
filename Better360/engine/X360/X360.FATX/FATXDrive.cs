using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;
using X360.IO;

namespace X360.FATX
{
	[DebuggerStepThrough]
	public sealed class FATXDrive
	{
		[CompilerGenerated]
		private Drive xDrive;

		[CompilerGenerated]
		private List<FATXPartition> xPartitions;

		[CompilerGenerated]
		private DriveTypes xType;

		[CompilerGenerated]
		internal DJsIO xIO;

		[CompilerGenerated]
		private bool xactive;

		internal bool xActive
		{
			get
			{
				return xactive;
			}
			set
			{
				xactive = value;
				if (!value && IsDriveIO && xType != DriveTypes.USBFlashDrive)
				{
					xIO.Close();
				}
			}
		}

		public DriveTypes Type
		{
			get
			{
				if (!Success)
				{
					throw FATXExcepts.ValidExcept;
				}
				return xType;
			}
		}

		public bool IsDriveIO
		{
			get
			{
				return xDrive != null;
			}
		}

		public FATXPartition[] Partitions
		{
			get
			{
				return xPartitions.ToArray();
			}
		}

		public bool Success
		{
			get
			{
				if (xIO == null)
				{
					if (xDrive != null)
					{
						return xDrive.Accessed;
					}
					return false;
				}
				return xIO.Accessed;
			}
		}

		public uint SectorSize
		{
			get
			{
				if (IsDriveIO)
				{
					return xDrive.Geometry.BytesPerSector;
				}
				return 512u;
			}
		}

		public long DriveSize
		{
			get
			{
				return xIO.Length;
			}
		}

		public string DriveSizeFriendly
		{
			get
			{
				return xIO.LengthFriendly;
			}
		}

		public string DriveName
		{
			get
			{
				if (xDrive == null)
				{
					return xIO.FileNameShort;
				}
				return xDrive.DeviceName;
			}
		}

		internal bool ActiveCheck()
		{
			if (xActive)
			{
				return true;
			}
			bool flag = (xActive = true);
			return !flag;
		}

		internal FATXReadContents xReadToFolder(string Path, out FATXFolderEntry xFolderOut)
		{
			xFolderOut = null;
			if (Path == null || Path == "")
			{
				return null;
			}
			Path = Path.Replace("\\", "/");
			if (Path[0] == '/')
			{
				Path = Path.Substring(1, Path.Length - 1);
			}
			if (Path[Path.Length - 1] == '/')
			{
				Path = Path.Substring(0, Path.Length - 1);
			}
			string[] array = Path.Split('/');
			sbyte b = -1;
			for (int i = 0; i < xPartitions.Count; i++)
			{
				if (!(xPartitions[i].PartitionName.ToLower() != array[0].ToLower()))
				{
					b = (sbyte)i;
					break;
				}
			}
			if (b == -1)
			{
				return null;
			}
			if (array.Length == 1)
			{
				FATXReadContents fATXReadContents = new FATXReadContents();
				fATXReadContents.xfiles = new List<FATXFileEntry>();
				fATXReadContents.xfolds = new List<FATXFolderEntry>();
				FATXFolderEntry[] folders = Partitions[b].Folders;
				foreach (FATXFolderEntry item in folders)
				{
					fATXReadContents.xfolds.Add(item);
				}
				FATXPartition[] subPartitions = Partitions[b].SubPartitions;
				foreach (FATXPartition item2 in subPartitions)
				{
					fATXReadContents.xsubparts.Add(item2);
				}
				return fATXReadContents;
			}
			FATXPartition fATXPartition = xPartitions[b];
			int num = 1;
			for (int l = 0; l < fATXPartition.SubPartitions.Length; l++)
			{
				if (!(fATXPartition.SubPartitions[l].PartitionName.ToLower() != array[1].ToLower()))
				{
					fATXPartition = fATXPartition.SubPartitions[l];
					num++;
					if (array.Length != 2)
					{
						break;
					}
					FATXReadContents fATXReadContents2 = new FATXReadContents();
					fATXReadContents2.xfiles = new List<FATXFileEntry>();
					fATXReadContents2.xfolds = new List<FATXFolderEntry>();
					FATXFolderEntry[] folders2 = fATXPartition.Folders;
					foreach (FATXFolderEntry item3 in folders2)
					{
						fATXReadContents2.xfolds.Add(item3);
					}
					return fATXReadContents2;
				}
			}
			FATXFolderEntry fATXFolderEntry = null;
			FATXFolderEntry[] folders3 = fATXPartition.Folders;
			foreach (FATXFolderEntry fATXFolderEntry2 in folders3)
			{
				if (!(fATXFolderEntry2.Name.ToLower() != array[num].ToLower()))
				{
					fATXFolderEntry = fATXFolderEntry2;
					break;
				}
			}
			if (fATXFolderEntry == null)
			{
				return null;
			}
			num++;
			for (int num2 = num; num2 < array.Length; num2++)
			{
				bool flag = false;
				FATXReadContents fATXReadContents3 = fATXFolderEntry.xRead();
				FATXFolderEntry[] folders4 = fATXReadContents3.Folders;
				foreach (FATXFolderEntry fATXFolderEntry3 in folders4)
				{
					if (!(fATXFolderEntry3.Name.ToLower() != array[num2].ToLower()))
					{
						flag = true;
						fATXFolderEntry = fATXFolderEntry3;
						break;
					}
				}
				if (!flag)
				{
					return null;
				}
			}
			xFolderOut = fATXFolderEntry;
			return fATXFolderEntry.xRead();
		}

		public FATXReadContents ReadToFolder(string Path, out FATXFolderEntry xFolderOut)
		{
			if (ActiveCheck())
			{
				xFolderOut = null;
				return null;
			}
			FATXReadContents result = xReadToFolder(Path, out xFolderOut);
			xactive = false;
			return result;
		}

		private bool LoadPartitions()
		{
			if (!Success)
			{
				return false;
			}
			xPartitions = new List<FATXPartition>();
			GetIO();
			if (xType == DriveTypes.HardDrive)
			{
				FATXPartition fATXPartition = new FATXPartition(4713021440L, 134217728L, this, "System");
				if (fATXPartition.IsValid)
				{
					xPartitions.Add(fATXPartition);
				}
				fATXPartition = new FATXPartition(4847239168L, 268435456L, this, "Compatability");
				if (fATXPartition.IsValid)
				{
					xPartitions.Add(fATXPartition);
				}
				fATXPartition = new FATXPartition(5115674624L, xIO.Length - 5115674624L, this, "Content");
				if (fATXPartition.IsValid)
				{
					xPartitions.Add(fATXPartition);
				}
			}
			else if (xType == DriveTypes.MemoryUnit)
			{
				FATXPartition fATXPartition2 = new FATXPartition(0L, 8384512L, this, "Cache");
				if (fATXPartition2.IsValid)
				{
					xPartitions.Add(fATXPartition2);
				}
				fATXPartition2 = new FATXPartition(8384512L, xIO.Length - 8384512, this, "Content");
				if (fATXPartition2.IsValid)
				{
					xPartitions.Add(fATXPartition2);
				}
			}
			else if (xType == DriveTypes.USBFlashDrive)
			{
				FATXPartition fATXPartition3 = new FATXPartition(134218752L, 75493376L, this, "Cache");
				if (fATXPartition3.IsValid)
				{
					xPartitions.Add(fATXPartition3);
				}
				fATXPartition3 = new FATXPartition(536870912L, xIO.Length - 536870912, this, "Content");
				if (fATXPartition3.IsValid)
				{
					xPartitions.Add(fATXPartition3);
				}
			}
			else
			{
				for (int i = 0; i < 3; i++)
				{
					xIO.Position = 8 + i * 8;
					uint num = xIO.ReadUInt32();
					uint num2 = xIO.ReadUInt32();
					if (num == 0 || num2 == 0)
					{
						break;
					}
					string text = "Partition" + i;
					switch (i)
					{
					case 0:
						text = "System";
						break;
					case 2:
						text = "Compatability";
						break;
					default:
						text = "Content";
						break;
					}
					FATXPartition fATXPartition4 = new FATXPartition(num * SectorSize, num2 * SectorSize, this, text);
					if (fATXPartition4.IsValid)
					{
						xPartitions.Add(fATXPartition4);
					}
				}
			}
			bool flag = (xActive = false);
			return !flag;
		}

		public void Close()
		{
			xIO.Dispose();
			FATXPartition[] partitions = Partitions;
			foreach (FATXPartition fATXPartition in partitions)
			{
				fATXPartition.xTable.xAllocTable.Dispose(true);
			}
		}

		public FATXDrive(ref Drive InDrive)
		{
			if (!InDrive.Accessed)
			{
				throw new Exception("Invalid input");
			}
			if (!FATXManagement.IsFATX(ref InDrive, out xType))
			{
				throw new Exception("Drive is not FATX");
			}
			xactive = true;
			xDrive = InDrive;
			LoadPartitions();
		}

		public FATXDrive(DeviceReturn DeviceIn)
		{
			Drive drive = new Drive(DeviceIn.index, DeviceIn.type);
			if (!drive.Accessed)
			{
				throw new Exception("Invalid input");
			}
			if (!FATXManagement.IsFATX(ref drive, out xType))
			{
				throw new Exception("Drive is not FATX");
			}
			xactive = true;
			xDrive = drive;
			LoadPartitions();
		}

		public FATXDrive(string FileLocale)
		{
			DJsIO dJsIO = new DJsIO(FileLocale, DJFileMode.Open, true);
			if (dJsIO != null && dJsIO.Accessed)
			{
				if (!FATXManagement.IsFATX(ref dJsIO, out xType))
				{
					throw new Exception("Drive is not FATX");
				}
				xactive = true;
				xIO = dJsIO;
				LoadPartitions();
			}
		}

		internal FATXDrive(DJsIO xImage)
		{
			if (xImage != null && xImage.Accessed)
			{
				if (!FATXManagement.IsFATX(ref xImage, out xType))
				{
					throw new Exception("Drive is not FATX");
				}
				xIO = xImage;
				LoadPartitions();
			}
		}

		// Copies the whole drive to an image or an image to the drive. Replaces the original threads, where an error ended the program.
		public void CopyImage(string file, bool restore, Action<double> progress)
		{
			GetIO();
			long length = xIO.Length;
			if (restore)
			{
				DriveTypes type;
				DJsIO check = new DJsIO(file, DJFileMode.Open, true);
				bool fits = FATXManagement.IsFATX(ref check, out type) && check.Length <= length && (type == xType || xType == DriveTypes.USBFlashDrive);
				length = check.Length;
				check.Close();
				if (!fits)
				{
					throw new System.IO.InvalidDataException("This image belongs to another kind of drive, or it is larger than this one.");
				}
			}
			using (var image = new System.IO.FileStream(file, restore ? System.IO.FileMode.Open : System.IO.FileMode.Create, restore ? System.IO.FileAccess.Read : System.IO.FileAccess.Write))
			{
				const int step = 1 << 20;
				for (long at = 0; at < length; at += step)
				{
					int count = (int)Math.Min(step, length - at);
					progress((double)at / length);
					xIO.Position = at;
					if (restore)
					{
						byte[] data = new byte[count];
						for (int have = 0; have < count; )
						{
							int n = image.Read(data, have, count - have);
							if (n <= 0)
							{
								throw new System.IO.EndOfStreamException("The image ends too early.");
							}
							have += n;
						}
						xIO.Write(data);
					}
					else
					{
						image.Write(xIO.ReadBytes(count), 0, count);
					}
				}
			}
			if (restore)
			{
				xIO.Flush();
				ReloadDrive();
			}
		}

		public bool ReloadDrive()
		{
			if (ActiveCheck())
			{
				return false;
			}
			try
			{
				foreach (FATXPartition partition in Partitions)
				{
					partition.xTable.xAllocTable.Dispose(true);
				}
				return LoadPartitions();
			}
			finally
			{
				xactive = false;
			}
		}

		internal void GetIO()
		{
			if (IsDriveIO && xType != DriveTypes.USBFlashDrive)
			{
				if (xIO != null)
				{
					xIO.Close();
					xIO.OpenAgain();
				}
				else
				{
					xIO = new DriveIO(ref xDrive, true);
				}
			}
			else
			{
				if ((xType != DriveTypes.USBFlashDrive || xIO != null) && xIO.Accessed)
				{
					return;
				}
				List<string> list = new List<string>();
				for (int i = 0; i <= 9999; i++)
				{
					string text = xDrive.DeviceName + "\\Xbox360\\Data" + i.ToString("000#");
					if (!File.Exists(text))
					{
						break;
					}
					list.Add(text);
				}
				xIO = new MultiFileIO(list.ToArray(), true);
			}
		}

		~FATXDrive()
		{
			Close();
			xDrive = null;
		}
	}
}
