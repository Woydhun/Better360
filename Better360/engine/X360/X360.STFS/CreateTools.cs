using System.IO;

namespace X360.STFS
{
	internal static class CreateTools
	{
		public static uint BlockCount(string file)
		{
			if (!File.Exists(file))
			{
				return 16777215u;
			}
			long length = new FileInfo(file).Length;
			return (uint)((length - 1) / 4096 + 1);
		}
	}
}
