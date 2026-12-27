using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace X360.STFS
{
	[DebuggerStepThrough]
	public sealed class Verified
	{
		[CompilerGenerated]
		private bool xValid;

		[CompilerGenerated]
		private long xInputLocale;

		[CompilerGenerated]
		private long xVerifyLocale;

		[CompilerGenerated]
		private ItemType xThisType;

		public long InputLocale
		{
			get
			{
				return xInputLocale;
			}
		}

		public long VerifyLocale
		{
			get
			{
				return xVerifyLocale;
			}
		}

		public ItemType ThisType
		{
			get
			{
				return xThisType;
			}
		}

		public bool IsValid
		{
			get
			{
				return xValid;
			}
		}

		internal Verified(ItemType xType, bool xCheck, long xInLoc, long xVerifLoc)
		{
			xValid = xCheck;
			xInputLocale = xInLoc;
			xVerifyLocale = xVerifLoc;
			xThisType = xType;
		}

		internal Verified(ItemType xType)
		{
			xThisType = xType;
		}
	}
}
