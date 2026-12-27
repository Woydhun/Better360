using System.Diagnostics;

namespace X360.GDFX
{
	[DebuggerStepThrough]
	public static class GDFMagic
	{
		public static readonly byte[] XMedia = new byte[20]
		{
			77, 73, 67, 82, 79, 83, 79, 70, 84, 42,
			88, 66, 79, 88, 42, 77, 69, 68, 73, 65
		};

		public static readonly byte[] XDVDLayout = new byte[24]
		{
			88, 66, 79, 88, 95, 68, 86, 68, 95, 76,
			65, 89, 79, 85, 84, 95, 84, 79, 79, 76,
			95, 83, 73, 71
		};
	}
}
