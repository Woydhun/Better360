using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.Other
{
	[DebuggerStepThrough]
	public static class VariousExcepts
	{
		[CompilerGenerated]
		private static readonly Exception xByteInput = new Exception("Invalid input");

		public static Exception ByteInput
		{
			get
			{
				return xByteInput;
			}
		}
	}
}
