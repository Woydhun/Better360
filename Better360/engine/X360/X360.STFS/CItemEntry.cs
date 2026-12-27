using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.STFS
{
	public class CItemEntry
	{
		[CompilerGenerated]
		internal CreateSTFS create;

		[CompilerGenerated]
		internal string xthispath;

		public string Path
		{
			get
			{
				return xthispath;
			}
		}

		public string Name
		{
			get
			{
				return xthispath.xExtractName();
			}
			set
			{
				value.IsValidXboxName();
				if (value.Length > 40)
				{
					value = value.Substring(0, 40);
				}
				int num = xthispath.LastIndexOf('/');
				if (num == -1)
				{
					xthispath = value;
				}
				else
				{
					xthispath = xthispath.Substring(0, num) + "/" + value;
				}
			}
		}

		internal string getparentpath()
		{
			int num = xthispath.LastIndexOf('/');
			if (num == -1)
			{
				return "";
			}
			return xthispath.Substring(0, num).ToLower();
		}

		internal CItemEntry(string path, ref CreateSTFS xCreate)
		{
			xthispath = path;
			create = xCreate;
		}
	}
}
