using System;
using System.Diagnostics;

namespace X360.Other
{
	[DebuggerStepThrough]
	public static class TimeStamps
	{
		public static DateTime DateTimeZero
		{
			get
			{
				return new DateTime(0L);
			}
		}

		public static DateTime LongToDateTime(long xInput)
		{
			try
			{
				return DateTime.FromFileTime(xInput);
			}
			catch
			{
				return DateTime.Now;
			}
		}

		public static long DateTimeToLong(DateTime xInput)
		{
			try
			{
				return xInput.ToFileTime();
			}
			catch
			{
				return DateTime.Now.ToFileTime();
			}
		}

		public static DateTime FatTimeDT(int xDateTime)
		{
			short num = (short)(xDateTime >> 16);
			short num2 = (short)(xDateTime & 0xFFFF);
			if (num == 0 && num2 == 0)
			{
				return DateTime.Now;
			}
			return new DateTime(((num & 0xFE00) >> 9) + 1980, (num & 0x1E0) >> 5, num & 0x1F, (num2 & 0xF800) >> 11, (num2 & 0x7E0) >> 5, (num2 & 0x1F) * 2);
		}

		public static int FatTimeInt(DateTime xDateTime)
		{
			if (xDateTime.Year < 1980)
			{
				xDateTime = new DateTime(1980, xDateTime.Month, xDateTime.Day, xDateTime.Hour, xDateTime.Minute, xDateTime.Second);
			}
			int num = (xDateTime.Hour << 11) | (xDateTime.Minute << 5) | (xDateTime.Second >> 1);
			int num2 = (xDateTime.Year - 1980 << 9) | (xDateTime.Month << 5) | xDateTime.Day;
			return (num2 << 16) | num;
		}
	}
}
