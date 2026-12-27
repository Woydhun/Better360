using System.Runtime.CompilerServices;

namespace X360.GDFX
{
	internal class CGDFFile : CGDFEntry
	{
		[CompilerGenerated]
		public string filelocale = "";

		public CGDFFile(string xgdfpath, string xfilelocale)
			: base(xgdfpath)
		{
			filelocale = xfilelocale;
		}
	}
}
