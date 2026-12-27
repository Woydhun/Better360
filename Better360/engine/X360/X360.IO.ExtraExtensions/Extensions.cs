using System;
using System.Drawing;

namespace X360.IO.ExtraExtensions
{
	public static class Extensions
	{
		public static Image ImageFromStream(this DJsIO y)
		{
			try
			{
				return Image.FromStream(y.xStream);
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public static bool InsertBlankData(this DJsIO y, long xLocation, int xAddSize)
		{
			if (y.IOType == DataType.Drive)
			{
				return false;
			}
			try
			{
				long length = y.Length;
				long num = length - xLocation;
				for (int i = 0; i < num; i++)
				{
					y.Position = length - i - 1;
					byte xIn = y.ReadByte();
					y.Position = num - i + xLocation + xAddSize;
					y.Write(xIn);
				}
				y.Position = xLocation;
				for (int j = 0; j < xAddSize; j++)
				{
					y.Write((byte)0);
				}
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
}
