using System;

namespace X360.GDFX
{
	[Flags]
	public enum GDFAttributes
	{
		None = 0,
		ReadOnly = 1,
		Hidden = 2,
		System = 4,
		Directory = 0x10,
		Archived = 0x20,
		Normal = 0x80
	}
}
