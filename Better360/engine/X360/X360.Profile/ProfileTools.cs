using System;

namespace X360.Profile
{
	public static class ProfileTools
	{
		public static uint GPDNameToID(string GPDName)
		{
			try
			{
				GPDName = GPDName.Replace("\0", "");
				GPDName = GPDName.ToLower();
				GPDName = GPDName.Replace(".gpd", "");
				return Convert.ToUInt32(GPDName, 16);
			}
			catch
			{
				return 0u;
			}
		}
	}
}
