using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.STFS
{
	[DebuggerStepThrough]
	public sealed class STFSExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xParseError = new Exception("Unknown package parse error");

		[CompilerGenerated]
		private static readonly Exception xWriteError = new Exception("Unkown IO writing error");

		[CompilerGenerated]
		private static readonly Exception xIOAccess = new Exception("Error when accessing stream");

		[CompilerGenerated]
		private static readonly Exception xGeneral = new Exception("Unknown error occurred");

		[CompilerGenerated]
		private static readonly Exception xNotStrong = new Exception("Input type not of strong signed");

		[CompilerGenerated]
		private static readonly Exception xEntryCount = new Exception("Invalid Entry Count");

		[CompilerGenerated]
		private static readonly Exception xType = new Exception("Invalid STFS format");

		[CompilerGenerated]
		private static readonly Exception xUnsuccess = new Exception("Package was not parsed correctly");

		[CompilerGenerated]
		private static readonly Exception xInUse = new Exception("This package is currently in use");

		[CompilerGenerated]
		private static readonly Exception xGame = new Exception("This is an installed game, can't parse");

		[CompilerGenerated]
		private static readonly Exception xTheme = new Exception("Cannot add required files for a Themeamatic Skin package");

		[CompilerGenerated]
		private static readonly Exception xChars = new Exception("Contains invalid characters");

		[CompilerGenerated]
		private static readonly Exception xBlock = new Exception("Invalid Block Pointer");

		[CompilerGenerated]
		private static readonly Exception xMaxOver = new Exception("Max block count invalid");

		public static Exception ParseError
		{
			get
			{
				return xParseError;
			}
		}

		public static Exception WriteError
		{
			get
			{
				return xWriteError;
			}
		}

		public static Exception IOAccess
		{
			get
			{
				return xIOAccess;
			}
		}

		public static Exception General
		{
			get
			{
				return xGeneral;
			}
		}

		public static Exception NotStrong
		{
			get
			{
				return xNotStrong;
			}
		}

		public static Exception EntryCount
		{
			get
			{
				return xEntryCount;
			}
		}

		public static Exception Type
		{
			get
			{
				return xType;
			}
		}

		public static Exception Unsuccessful
		{
			get
			{
				return xUnsuccess;
			}
		}

		public static Exception InUse
		{
			get
			{
				return xInUse;
			}
		}

		public static Exception Game
		{
			get
			{
				return xGame;
			}
		}

		public static Exception ThemeError
		{
			get
			{
				return xTheme;
			}
		}

		public static Exception InvalChars
		{
			get
			{
				return xChars;
			}
		}

		public static Exception InvalBlock
		{
			get
			{
				return xBlock;
			}
		}

		public static Exception MaxOver
		{
			get
			{
				return xMaxOver;
			}
		}
	}
}
