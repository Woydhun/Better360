using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace X360.Properties
{
	[CompilerGenerated]
	[GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "2.0.0.0")]
	[DebuggerNonUserCode]
	internal class Resources
	{
		private static ResourceManager resourceMan;

		private static CultureInfo resourceCulture;

		[EditorBrowsable(EditorBrowsableState.Advanced)]
		internal static ResourceManager ResourceManager
		{
			get
			{
				if (object.ReferenceEquals(resourceMan, null))
				{
					ResourceManager resourceManager = new ResourceManager("X360.Properties.Resources", typeof(Resources).Assembly);
					resourceMan = resourceManager;
				}
				return resourceMan;
			}
		}

		[EditorBrowsable(EditorBrowsableState.Advanced)]
		internal static CultureInfo Culture
		{
			get
			{
				return resourceCulture;
			}
			set
			{
				resourceCulture = value;
			}
		}

		internal static Bitmap Dash
		{
			get
			{
				object obj = ResourceManager.GetObject("Dash", resourceCulture);
				return (Bitmap)obj;
			}
		}

		internal static string GPL30
		{
			get
			{
				return ResourceManager.GetString("GPL30", resourceCulture);
			}
		}

		internal static Bitmap Locked
		{
			get
			{
				object obj = ResourceManager.GetObject("Locked", resourceCulture);
				return (Bitmap)obj;
			}
		}

		internal static Bitmap NoImg
		{
			get
			{
				object obj = ResourceManager.GetObject("NoImg", resourceCulture);
				return (Bitmap)obj;
			}
		}

		internal static Icon paw
		{
			get
			{
				object obj = ResourceManager.GetObject("paw", resourceCulture);
				return (Icon)obj;
			}
		}

		internal static byte[] XK0
		{
			get
			{
				object obj = ResourceManager.GetObject("XK0", resourceCulture);
				return (byte[])obj;
			}
		}

		internal static byte[] XK1
		{
			get
			{
				object obj = ResourceManager.GetObject("XK1", resourceCulture);
				return (byte[])obj;
			}
		}

		internal static byte[] XK2
		{
			get
			{
				object obj = ResourceManager.GetObject("XK2", resourceCulture);
				return (byte[])obj;
			}
		}

		internal static byte[] XK3
		{
			get
			{
				object obj = ResourceManager.GetObject("XK3", resourceCulture);
				return (byte[])obj;
			}
		}

		internal static byte[] XK4
		{
			get
			{
				object obj = ResourceManager.GetObject("XK4", resourceCulture);
				return (byte[])obj;
			}
		}

		internal static byte[] XK5
		{
			get
			{
				object obj = ResourceManager.GetObject("XK5", resourceCulture);
				return (byte[])obj;
			}
		}

		internal static byte[] XK6
		{
			get
			{
				object obj = ResourceManager.GetObject("XK6", resourceCulture);
				return (byte[])obj;
			}
		}

		internal Resources()
		{
		}
	}
}
