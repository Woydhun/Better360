using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using X360.IO;

namespace X360.FATX
{
	[DebuggerStepThrough]
	public static class FATXManagement
	{
		public static DeviceReturn[] GetDrives(byte PassCount)
		{
			List<DeviceReturn> list = new List<DeviceReturn>();
			for (byte b = 0; b < PassCount; b++)
			{
				Drive drive = new Drive(b, DeviceType.PhysicalDrive);
				if (drive.Accessed)
				{
					list.Add(new DeviceReturn(b, DeviceType.PhysicalDrive));
				}
			}
			DriveInfo[] drives = DriveInfo.GetDrives();
			DriveInfo[] array = drives;
			foreach (DriveInfo driveInfo in array)
			{
				Drive drive2 = new Drive(driveInfo.Name[0]);
				if (drive2.Accessed)
				{
					list.Add(new DeviceReturn((byte)driveInfo.Name[0], DeviceType.LogicalDrive));
				}
			}
			return list.ToArray();
		}

		public static bool IsFATX(ref Drive xDrive, out DriveTypes xType)
		{
			xType = DriveTypes.Unknown;
			if (xDrive == null)
			{
				return false;
			}
			xDrive.MakeHandle();
			DJsIO xIO = new DriveIO(xDrive, true);
			return IsFATX(ref xIO, out xType);
		}

		public static bool IsFATX(ref DJsIO xIO, out DriveTypes xType)
		{
			xType = DriveTypes.Unknown;
			try
			{
				xIO.Position = 8384512L;
				if (xIO.ReadUInt32() == 1481916742)
				{
					xType = DriveTypes.MemoryUnit;
					return true;
				}
			}
			catch
			{
			}
			try
			{
				if (xIO.IOType != DataType.Drive || ((DriveIO)xIO).xDrive.Type != DeviceType.LogicalDrive)
				{
					throw new Exception();
				}
				string text = ((DriveIO)xIO).xDrive.DeviceName + "\\Xbox360\\Data0000";
				if (!File.Exists(text))
				{
					throw new Exception();
				}
				DJsIO dJsIO = new DJsIO(text, DJFileMode.Open, true);
				if (!dJsIO.Accessed)
				{
					throw new Exception();
				}
				dJsIO.Position = 134218752L;
				try
				{
					if (dJsIO.ReadUInt32() == 1481916742)
					{
						xType = DriveTypes.USBFlashDrive;
						dJsIO.Dispose();
						return true;
					}
				}
				catch
				{
				}
				dJsIO.Dispose();
			}
			catch
			{
			}
			try
			{
				xIO.Position = 5115674624L;
				if (xIO.ReadUInt32() == 1481916742)
				{
					xType = DriveTypes.HardDrive;
					return true;
				}
			}
			catch
			{
			}
			try
			{
				xIO.Position = 8L;
				xIO.Position = xIO.ReadUInt32() * 512;
				if (xIO.ReadUInt32() == 1481916742)
				{
					xType = DriveTypes.DevHardDrive;
					return true;
				}
			}
			catch
			{
			}
			return false;
		}

		public static bool IsFATX(DeviceReturn Device, out DriveTypes xType)
		{
			Drive xDrive = new Drive(Device.index, Device.type);
			return IsFATX(ref xDrive, out xType);
		}

		public static DeviceReturn[] GetFATXDrives(DeviceReturn[] Drives)
		{
			List<DeviceReturn> list = new List<DeviceReturn>();
			for (int i = 0; i < Drives.Length; i++)
			{
				Drive xDrive = new Drive(Drives[i].index, Drives[i].type);
				DriveTypes xType = DriveTypes.Unknown;
				if (IsFATX(ref xDrive, out xType))
				{
					list.Add(Drives[i]);
				}
			}
			return list.ToArray();
		}

		public static DeviceReturn[] GetFATXDrives(byte PassCount)
		{
			DeviceReturn[] drives = GetDrives(PassCount);
			return GetFATXDrives(drives);
		}
	}
}
