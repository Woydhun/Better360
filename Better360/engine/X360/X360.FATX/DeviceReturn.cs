using System.Diagnostics;
using System.Runtime.CompilerServices;
using X360.IO;

namespace X360.FATX
{
	[DebuggerStepThrough]
	public sealed class DeviceReturn
	{
		[CompilerGenerated]
		internal byte index;

		[CompilerGenerated]
		internal DeviceType type;

		public DeviceType Type
		{
			get
			{
				return type;
			}
		}

		public byte Index
		{
			get
			{
				return index;
			}
		}

		public string Name
		{
			get
			{
				return type.ToString() + index;
			}
		}

		internal DeviceReturn(byte xindex, DeviceType xtype)
		{
			index = xindex;
			type = xtype;
		}
	}
}
