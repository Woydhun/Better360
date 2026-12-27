using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.Profile
{
	[DebuggerStepThrough]
	public static class GPDExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xHasID = new Exception("This GPD Contains this ID already.");

		[CompilerGenerated]
		private static readonly Exception xIsntXDBF = new Exception("Not a valid XDBF file.");

		[CompilerGenerated]
		private static readonly Exception xNameError = new Exception("GPD does not contain a name");

		[CompilerGenerated]
		private static readonly Exception xInUse = new Exception("Current file is in use");

		public static Exception HasID
		{
			get
			{
				return xHasID;
			}
		}

		public static Exception IsntXDBF
		{
			get
			{
				return xIsntXDBF;
			}
		}

		public static Exception NameError
		{
			get
			{
				return xNameError;
			}
		}

		public static Exception InUse
		{
			get
			{
				return xInUse;
			}
		}
	}
}
