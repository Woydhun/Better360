using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using X360.IO;
using X360.Other;
using X360.Security.Cryptography;
using X360.Security.Cryptography.Kerberos;

namespace X360.Profile
{
	public sealed class UserAccount
	{
		[CompilerGenerated]
		private bool xSuccess;

		[CompilerGenerated]
		internal DJsIO IO;

		[CompilerGenerated]
		private DJsIO xBackup;

		[CompilerGenerated]
		private byte[] xHVKey;

		[CompilerGenerated]
		private ulong xXUID;

		[CompilerGenerated]
		private bool xIsLive;

		[CompilerGenerated]
		private AccountType at;

		[CompilerGenerated]
		private RC4 xRC4;

		[CompilerGenerated]
		private HMACSHA1 xHS;

		public ulong XUID
		{
			get
			{
				return xXUID;
			}
		}

		public bool IsLiveEnabled
		{
			get
			{
				return xIsLive;
			}
		}

		public bool Success
		{
			get
			{
				return xSuccess;
			}
		}

		public AccountType ThisType
		{
			get
			{
				return at;
			}
			set
			{
				if (IO != null && Enum.IsDefined(typeof(AccountType), value))
				{
					at = value;
					if (value == AccountType.Stock)
					{
						xHVKey = new byte[16]
						{
							225, 188, 21, 156, 115, 177, 234, 233, 171, 49,
							112, 243, 173, 71, 235, 243
						};
					}
					else
					{
						xHVKey = new byte[16]
						{
							218, 182, 154, 217, 142, 40, 118, 79, 151, 126,
							226, 72, 126, 79, 63, 104
						};
					}
					xHS.Key = xHVKey;
				}
			}
		}

		public UserAccount(DJsIO xAcc, AccountType xType, bool CreateBackup)
		{
			if (xAcc.Length != 404 || !Enum.IsDefined(typeof(AccountType), xType))
			{
				return;
			}
			IO = xAcc;
			xHS = new HMACSHA1();
			ThisType = xType;
			DJsIO PayLoad;
			if (xDecrypt(out PayLoad))
			{
				if (CreateBackup)
				{
					xBackup = new DJsIO(true);
					xBackup.Position = 0L;
					xBackup.Write(IO.ReadStream());
				}
				PayLoad.Position = 0L;
				if (((PayLoad.ReadByte() >> 5) & 1) == 1)
				{
					xIsLive = true;
					PayLoad.Position = 40L;
					xXUID = PayLoad.ReadUInt64();
				}
				xSuccess = true;
			}
		}

		private byte[] xComputeHeaderKey(byte[] xConfounder, byte[] xPayload)
		{
			List<byte> list = new List<byte>();
			list.AddRange(xConfounder);
			list.AddRange(xPayload);
			byte[] sourceArray = xHS.ComputeHash(list.ToArray());
			byte[] array = new byte[16];
			Array.Copy(sourceArray, array, 16);
			return array;
		}

		private byte[] xComputeRC4Key(byte[] xHeaderKey)
		{
			byte[] sourceArray = xHS.ComputeHash(xHeaderKey);
			byte[] array = new byte[16];
			Array.Copy(sourceArray, array, 16);
			return array;
		}

		private bool xDecrypt(out DJsIO PayLoad)
		{
			PayLoad = null;
			try
			{
				IO.Position = 0L;
				byte[] array = IO.ReadBytes(16);
				xRC4 = new RC4(xComputeRC4Key(array));
				byte[] xData = IO.ReadBytes(388);
				byte[] xConfounder;
				byte[] xPayload;
				if (!xRC4.KerberosDecrypt(xData, out xConfounder, 8, out xPayload))
				{
					return false;
				}
				bool flag = xComputeHeaderKey(xConfounder, xPayload).HexString() == array.HexString();
				if (flag)
				{
					PayLoad = new DJsIO(xPayload, true);
				}
				return flag;
			}
			catch
			{
				return false;
			}
		}

		private DJsIO GetDecrypt()
		{
			if (!xSuccess)
			{
				return null;
			}
			DJsIO PayLoad;
			xDecrypt(out PayLoad);
			return PayLoad;
		}

		public byte[] GetDecryptedData()
		{
			DJsIO decrypt = GetDecrypt();
			return decrypt.ReadStream();
		}

		private bool xEncrypt(ref DJsIO xNewPayload)
		{
			try
			{
				if (!xSuccess)
				{
					return false;
				}
				if (xIsLive)
				{
					byte[] xIn = ((ThisType != AccountType.Stock) ? new byte[4] { 80, 65, 83, 84 } : new byte[4] { 80, 82, 79, 68 });
					xNewPayload.Position = 52L;
					xNewPayload.Write(xIn);
					xNewPayload.Flush();
				}
				List<byte> list = new List<byte>();
				byte[] xConfounder = xRC4.NewConfounder(8L);
				byte[] xPayload = xNewPayload.ReadStream();
				xNewPayload.Dispose();
				byte[] array = xComputeHeaderKey(xConfounder, xPayload);
				xRC4.KeyBinary = xComputeRC4Key(array);
				list.AddRange(array);
				list.AddRange(xRC4.KerberosEncrypt(ref xConfounder, ref xPayload));
				IO.Position = 0L;
				IO.Write(list.ToArray());
				IO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool RestoreBackup()
		{
			if (xBackup == null)
			{
				return false;
			}
			try
			{
				IO.Position = 0L;
				IO.Write(xBackup.ReadStream());
				IO.Flush();
				return true;
			}
			catch
			{
				return false;
			}
		}

		public string GetGamertag()
		{
			DJsIO decrypt = GetDecrypt();
			if (decrypt == null)
			{
				return "";
			}
			decrypt.Position = 8L;
			decrypt.IsBigEndian = true;
			return decrypt.ReadString(StringForm.Unicode, 15);
		}

		public bool SaveGamertag(string xNewTag)
		{
			if (!xSuccess)
			{
				return false;
			}
			DJsIO PayLoad;
			if (!xDecrypt(out PayLoad))
			{
				return false;
			}
			PayLoad.Position = 8L;
			PayLoad.Write(xNewTag, StringForm.Unicode, 15, PadLocale.Right, '\0');
			return xEncrypt(ref PayLoad);
		}

		public PassCode[] GetPassCode()
		{
			DJsIO xNewPayload = GetDecrypt();
			if (xNewPayload == null)
			{
				return new PassCode[0];
			}
			xNewPayload.Position = 0L;
			if (((xNewPayload.ReadByte() >> 4) & 1) == 1)
			{
				List<PassCode> list = new List<PassCode>();
				for (int i = 0; i < 4; i++)
				{
					list.Add((PassCode)xNewPayload.ReadByte());
				}
				if (!list.Contains(PassCode.Null))
				{
					return list.ToArray();
				}
			}
			xNewPayload.Position = 0L;
			xNewPayload.Write((byte)((xIsLive ? 1 : 0) << 5));
			xNewPayload.Position = 56L;
			xNewPayload.Write(new byte[4]);
			xEncrypt(ref xNewPayload);
			return new PassCode[0];
		}

		public bool SetPassCode(PassCode[] xPass)
		{
			if (xPass == null || xPass.Length != 4 || xPass.Contains(PassCode.Null))
			{
				return false;
			}
			DJsIO xNewPayload = GetDecrypt();
			if (xNewPayload == null)
			{
				return false;
			}
			xNewPayload.Position = 56L;
			for (int i = 0; i < 4; i++)
			{
				xNewPayload.Write((byte)xPass[i]);
			}
			return xEncrypt(ref xNewPayload);
		}

		public Membership GetMembership()
		{
			DJsIO decrypt = GetDecrypt();
			if (decrypt == null)
			{
				return Membership.None;
			}
			decrypt.Position = 49L;
			return (Membership)decrypt.ReadByte();
		}

		public bool SaveMembership(Membership xMemberType)
		{
			DJsIO xNewPayload = GetDecrypt();
			if (xNewPayload == null)
			{
				return false;
			}
			xNewPayload.Position = 49L;
			xNewPayload.Write((byte)xMemberType);
			return xEncrypt(ref xNewPayload);
		}

		public bool ForceIntoHDDAccount()
		{
			DJsIO xNewPayload = GetDecrypt();
			if (xNewPayload == null)
			{
				return false;
			}
			xNewPayload.Position = 0L;
			xNewPayload.Write(new byte[9]);
			xNewPayload.Position = 38L;
			xNewPayload.Write(new byte[(int)xNewPayload.Length - 38]);
			return xEncrypt(ref xNewPayload);
		}
	}
}
