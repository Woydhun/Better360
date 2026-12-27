using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.GDFX
{
	[DebuggerStepThrough]
	public static class GDFExceptions
	{
		[CompilerGenerated]
		private static readonly Exception xNotGDF = new Exception("Not a GDF Image");

		public static Exception NotGDF
		{
			get
			{
				return xNotGDF;
			}
		}
	}
}
