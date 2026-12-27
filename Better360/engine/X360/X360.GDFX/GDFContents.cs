using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace X360.GDFX
{
	public class GDFContents
	{
		[CompilerGenerated]
		internal List<GDFFile> xFiles = new List<GDFFile>();

		[CompilerGenerated]
		internal List<GDFFolder> xFolders = new List<GDFFolder>();

		public GDFFile[] Files
		{
			get
			{
				return xFiles.ToArray();
			}
		}

		public GDFFolder[] Folders
		{
			get
			{
				return xFolders.ToArray();
			}
		}

		internal GDFContents()
		{
		}
	}
}
