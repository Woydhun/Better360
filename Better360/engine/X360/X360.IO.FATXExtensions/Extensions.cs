using System;
using X360.FATX;

namespace X360.IO.FATXExtensions
{
	public static class Extensions
	{
		public static int BlockRemainderFATX(this DJsIO y, FATXPartition xPartition)
		{
			try
			{
				if (y.IOType == DataType.Drive)
				{
					return 0;
				}
				if (y.Length == 0)
				{
					return 0;
				}
				return (int)((y.Length - 1) % xPartition.xBlockSize + 1);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public static uint BlockCountFATX(this DJsIO y, FATXPartition xPartition)
		{
			try
			{
				if (y.IOType == DataType.Drive)
				{
					return 0u;
				}
				if (y.Length == 0)
				{
					return 0u;
				}
				return (uint)((y.Length - 1) / xPartition.xBlockSize + 1);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}
	}
}
