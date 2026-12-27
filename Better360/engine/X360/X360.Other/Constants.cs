using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.Other
{
	[DebuggerStepThrough]
	internal static class Constants
	{
		[CompilerGenerated]
		public const ushort FATX16End = ushort.MaxValue;

		[CompilerGenerated]
		public const uint STFSEnd = 16777215u;

		[CompilerGenerated]
		public const uint FATX32End = uint.MaxValue;

		[CompilerGenerated]
		public static readonly uint[] BlockLevel = new uint[2] { 170u, 28900u };

		[CompilerGenerated]
		public static readonly uint[] SVODBL = new uint[2] { 204u, 41412u };

		[CompilerGenerated]
		internal static readonly byte[] _1BLKey = new byte[16]
		{
			221, 136, 173, 12, 158, 214, 105, 231, 181, 103,
			148, 251, 104, 86, 62, 250
		};

		[CompilerGenerated]
		internal static readonly byte[] XEX1Key = new byte[16]
		{
			162, 108, 16, 247, 31, 217, 53, 233, 139, 153,
			146, 44, 233, 50, 21, 114
		};

		[CompilerGenerated]
		internal static readonly byte[] XEX2Key = new byte[16]
		{
			32, 177, 133, 165, 157, 40, 253, 195, 64, 88,
			63, 187, 8, 150, 191, 145
		};
	}
}
