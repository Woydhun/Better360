using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace X360.FATX
{
	public sealed class FATXReadContents
	{
		[CompilerGenerated]
		internal List<FATXFolderEntry> xfolds;

		[CompilerGenerated]
		internal List<FATXFileEntry> xfiles;

		[CompilerGenerated]
		internal List<FATXPartition> xsubparts = new List<FATXPartition>();

		public FATXFileEntry[] Files
		{
			get
			{
				return xfiles.ToArray();
			}
		}

		public FATXFolderEntry[] Folders
		{
			get
			{
				return xfolds.ToArray();
			}
		}

		public FATXPartition[] SubPartitions
		{
			get
			{
				return xsubparts.ToArray();
			}
		}

		internal FATXReadContents()
		{
		}
	}
}
