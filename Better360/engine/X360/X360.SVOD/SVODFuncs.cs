namespace X360.SVOD
{
	internal static class SVODFuncs
	{
		public static string formatstring(uint i)
		{
			if (i < 10)
			{
				return "/Data000" + i;
			}
			if (i < 100)
			{
				return "/Data00" + i;
			}
			if (i < 1000)
			{
				return "/Data0" + i;
			}
			return "/Data" + i;
		}

		public static long GenerateDataOffset(uint xBlock)
		{
			long num = 8192L;
			uint num2 = xBlock % 41412;
			if (num2 == 0)
			{
				return num;
			}
			num += 4096 * num2;
			return num + 4096 * (num2 / 204);
		}

		public static long GenerateHashOffset(uint xBlock, byte xTree)
		{
			long num = 0L;
			uint num2 = xBlock % 41412;
			switch (xTree)
			{
			case 0:
				num += 4096;
				num += 839680 * (num2 / 204);
				return num + 20 * (num2 % 204);
			case 1:
				return num + 20 * (num2 / 204);
			default:
				return long.MaxValue;
			}
		}
	}
}
