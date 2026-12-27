using System;
using System.Runtime.CompilerServices;

namespace X360.SVOD
{
	public static class SVODExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xSize = new Exception("Bad file size");

		[CompilerGenerated]
		private static readonly Exception xUnknown = new Exception("Unknown error occured");

		[CompilerGenerated]
		private static readonly Exception xCount = new Exception("Bad file count");

		[CompilerGenerated]
		private static readonly Exception xAccess = new Exception("Could not access all files");

		public static Exception Size
		{
			get
			{
				return xSize;
			}
		}

		public static Exception Unknown
		{
			get
			{
				return xUnknown;
			}
		}

		public static Exception Count
		{
			get
			{
				return xCount;
			}
		}

		public static Exception Access
		{
			get
			{
				return xAccess;
			}
		}
	}
}
