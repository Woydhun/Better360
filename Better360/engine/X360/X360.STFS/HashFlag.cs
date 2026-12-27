namespace X360.STFS
{
	internal enum HashFlag : byte
	{
		Unallocated,
		AllocatedFree,
		AllocatedInUseOld,
		AllocatedInUseCurrent
	}
}
