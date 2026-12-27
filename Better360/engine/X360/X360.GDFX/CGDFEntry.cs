using System.Runtime.CompilerServices;
using X360.Other;

namespace X360.GDFX
{
	internal class CGDFEntry
	{
		[CompilerGenerated]
		public string gdfpath = "";

		public string parent
		{
			get
			{
				int num = gdfpath.LastIndexOf('/');
				if (num == -1)
				{
					return "";
				}
				return gdfpath.Substring(0, num);
			}
		}

		public string name
		{
			get
			{
				return gdfpath.xExtractName();
			}
		}

		public CGDFEntry(string xgdfpath)
		{
			gdfpath = xgdfpath;
		}
	}
}
