using System;

namespace X360.IO.STFSExtensions
{
	public static class Extensions
	{
		public static uint BlockCountSTFS(this DJsIO y)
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
				return (uint)((y.Length - 1) / 4096 + 1);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public static int BlockRemainderSTFS(this DJsIO y)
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
				if (y.Length > uint.MaxValue)
				{
					return 0;
				}
				return (int)(y.Length % 4096);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}
	}
}
