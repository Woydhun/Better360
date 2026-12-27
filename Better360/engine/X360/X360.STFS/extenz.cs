using System.Collections.Generic;

namespace X360.STFS
{
	internal static class extenz
	{
		public static uint[] Reverse(this uint[] xIn)
		{
			List<uint> list = new List<uint>(xIn);
			list.Reverse();
			xIn = list.ToArray();
			return xIn;
		}

		public static string LastValue(this string[] xIn)
		{
			if (xIn.Length == 0)
			{
				return null;
			}
			return xIn[xIn.Length - 1];
		}

		public static bool ContainsBlock(this List<BlockRecord> x, BlockRecord y)
		{
			foreach (BlockRecord item in x)
			{
				if (item.ThisBlock == y.ThisBlock)
				{
					return true;
				}
			}
			return false;
		}
	}
}
