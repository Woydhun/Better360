using System;
using System.Collections.Generic;
using System.Text;

namespace X360.IO.SearchExtensions
{
	public static class Extensions
	{
		public static long[] SearchBinary(this DJsIO y, byte[] xData, bool xStopWhenFound)
		{
			try
			{
				List<long> list = new List<long>();
				for (long num = y.Position; num < y.Length && num + xData.Length <= y.Length; num++)
				{
					y.Position = num;
					byte[] array = y.ReadBytes(xData.Length);
					if (BitConverter.ToString(xData) == BitConverter.ToString(array))
					{
						list.Add(num);
						if (xStopWhenFound)
						{
							break;
						}
					}
				}
				return list.ToArray();
			}
			catch (Exception ex)
			{
				throw ex;
			}
		}

		public static long[] SearchASCII(this DJsIO y, string xData, bool xStopWhenFound)
		{
			byte[] bytes = Encoding.ASCII.GetBytes(xData);
			return y.SearchBinary(bytes, xStopWhenFound);
		}

		public static long[] SearchUnicode(this DJsIO y, string xData, bool xStopWhenFound)
		{
			byte[] xData2 = ((!y.IsBigEndian) ? Encoding.Unicode.GetBytes(xData) : Encoding.BigEndianUnicode.GetBytes(xData));
			return y.SearchBinary(xData2, xStopWhenFound);
		}
	}
}
