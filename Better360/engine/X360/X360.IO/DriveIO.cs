using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.IO
{
	[DebuggerStepThrough]
	public sealed class DriveIO : DJsIO
	{
		[CompilerGenerated]
		internal Drive xDrive;

		public override long Length
		{
			get
			{
				return xDrive.Geometry.DiskSize;
			}
		}

		private void driveset(ref Drive xIn, bool BigEndian)
		{
			try
			{
				IsBigEndian = BigEndian;
				xIn.MakeHandle();
				xStream = new FileStream(xIn.Handle, FileAccess.ReadWrite);
				xThisData = DataType.Drive;
				xDrive = xIn;
			}
			catch (Exception ex)
			{
				xStream = null;
				throw ex;
			}
		}

		public DriveIO(Drive xIn, bool BigEndian)
		{
			driveset(ref xIn, BigEndian);
		}

		public DriveIO(ref Drive xIn, bool BigEndian)
		{
			driveset(ref xIn, BigEndian);
		}

		public override void Write(byte[] xIn)
		{
			long position = xStream.Position;
			int num = (int)(position % xDrive.Geometry.BytesPerSector);
			if (num != 0)
			{
				Position = position - num;
			}
			int num2 = xIn.Length + num;
			int num3 = (int)((num2 - 1) / xDrive.Geometry.BytesPerSector + 1);
			if (num3 == 1)
			{
				num3++;
			}
			num2 = (int)(num3 * xDrive.Geometry.BytesPerSector);
			byte[] array = new byte[num2];
			xStream.Read(array, 0, num2);
			Array.Copy(xIn, 0, array, num, xIn.Length);
			Position = position - num;
			xStream.Write(array, 0, array.Length);
			xStream.Position = position + xIn.Length;
		}

		public override byte[] ReadBytes(int xSize)
		{
			long position = xStream.Position;
			int num = (int)(position % xDrive.Geometry.BytesPerSector);
			if (num != 0)
			{
				Position = position - num;
			}
			int num2 = (int)(((xSize + num - 1) / xDrive.Geometry.BytesPerSector + 1) * xDrive.Geometry.BytesPerSector);
			byte[] array = new byte[num2];
			xStream.Read(array, 0, num2);
			xStream.Position = position + xSize;
			return array.BytePiece(num, xSize);
		}

		public override void Flush()
		{
		}

		public override bool OpenAgain()
		{
			xDrive.MakeHandle();
			driveset(ref xDrive, IsBigEndian);
			return xDrive.Accessed;
		}

		public override bool Close()
		{
			xDrive.Handle.Close();
			return xDrive.Handle.IsClosed;
		}

		public override byte[] ReadStream()
		{
			return null;
		}

		public override bool SetLength(long xLen)
		{
			return false;
		}
	}
}
