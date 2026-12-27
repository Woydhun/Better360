using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.IO
{
	[DebuggerStepThrough]
	public static class IOExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xAccessError = new Exception("Underlining source not accessed");

		[CompilerGenerated]
		private static readonly Exception xDirectoryErr = new Exception("Invalid Directory index");

		[CompilerGenerated]
		private static readonly Exception xPosition = new Exception("Cannot move position past file size");

		[CompilerGenerated]
		private static readonly Exception xIndex = new Exception("Out of bounds indexer");

		[CompilerGenerated]
		private static readonly Exception xNoExist = new Exception("Path does not exist");

		[CompilerGenerated]
		private static readonly Exception xCreateError = new Exception("Unable to create path or file");

		[CompilerGenerated]
		private static readonly Exception xMultiAccessError = new Exception("Unable to access a file");

		public static Exception AccessError
		{
			get
			{
				return xAccessError;
			}
		}

		public static Exception DirectError
		{
			get
			{
				return xDirectoryErr;
			}
		}

		public static Exception PositionError
		{
			get
			{
				return xPosition;
			}
		}

		public static Exception Index
		{
			get
			{
				return xIndex;
			}
		}

		public static Exception DoesntExist
		{
			get
			{
				return xNoExist;
			}
		}

		public static Exception CreateError
		{
			get
			{
				return xCreateError;
			}
		}

		public static Exception MultiAccessError
		{
			get
			{
				return xMultiAccessError;
			}
		}
	}
}
