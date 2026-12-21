using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: the process's own address space read from the system, allocation by allocation
/// (<c>docs/mechanics/logs.md</c>, section 7). On Windows every region is asked for in turn (<c>VirtualQuery</c>) and
/// gathered by the reservation it belongs to; on Linux the process's own map is read (<see cref="CSmaps"/>); nothing
/// anywhere else. It reads and changes nothing, and it is not exact where other threads allocate meanwhile.
/// </summary>
public static class CMemoryMapReader
{
	/// <summary>The allocations, in the order of their addresses; none where the system gives no such list.</summary>
	public static IReadOnlyList<CMemoryRegion> Read()
	{
		try
		{
			if (OperatingSystem.IsWindows())
			{
				return ReadWindows();
			}
			if (OperatingSystem.IsLinux())
			{
				return CSmaps.Parse(File.ReadLines("/proc/self/smaps"));
			}
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or EntryPointNotFoundException
			or DllNotFoundException)
		{
			// No list is no report's end: its other parts stand.
		}
		return Array.Empty<CMemoryRegion>();
	}

	private const uint Commit = 0x1000, Free = 0x10000;
	private const uint TypeImage = 0x1000000, TypeMapped = 0x40000;

	/// <summary>The highest address a program has on 64-bit Windows.</summary>
	private const ulong Top = 0x7FFF_FFFE_FFFF;

	private static List<CMemoryRegion> ReadWindows()
	{
		var allocations = new List<CMemoryRegion>();
		IntPtr process = GetCurrentProcess();
		var name = new char[1024];
		ulong address = 0;
		ulong allocation = ulong.MaxValue;
		long reserved = 0, committed = 0;
		uint type = 0;
		void Close()
		{
			if (allocation == ulong.MaxValue)
			{
				return;
			}
			EMemoryKind kind = type == TypeImage ? EMemoryKind.Image : type == TypeMapped ? EMemoryKind.Mapped : EMemoryKind.Private;
			string file = "";
			if (kind != EMemoryKind.Private)
			{
				uint length = GetMappedFileNameW(process, (nuint)allocation, name, (uint)name.Length);
				// The name alone: its folders may hold the player's own.
				file = length > 0 ? Path.GetFileName(new string(name, 0, (int)length)) : "";
			}
			allocations.Add(new CMemoryRegion(reserved, committed, kind, file));
			allocation = ulong.MaxValue;
		}
		nuint size = (nuint)Marshal.SizeOf<MemoryBasicInformation>();
		while (address < Top && VirtualQuery((nuint)address, out MemoryBasicInformation region, size) != 0)
		{
			if (region.State == Free)
			{
				Close();
			}
			else
			{
				if (region.AllocationBase != allocation)
				{
					Close();
					allocation = region.AllocationBase;
					reserved = 0;
					committed = 0;
					type = region.Type;
				}
				reserved += (long)region.RegionSize;
				if (region.State == Commit)
				{
					committed += (long)region.RegionSize;
				}
			}
			ulong next = region.BaseAddress + region.RegionSize;
			if (next <= address)
			{
				break;
			}
			address = next;
		}
		Close();
		return allocations;
	}

	/// <summary>The system's answer about one region, as 64-bit Windows lays it out.</summary>
	[StructLayout(LayoutKind.Sequential)]
	private struct MemoryBasicInformation
	{
		public nuint BaseAddress;
		public nuint AllocationBase;
		public uint AllocationProtect;
		public ushort PartitionId;
		public nuint RegionSize;
		public uint State;
		public uint Protect;
		public uint Type;
	}

	[DllImport("kernel32.dll")]
	private static extern nuint VirtualQuery(nuint address, out MemoryBasicInformation region, nuint length);

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetCurrentProcess();

	[DllImport("psapi.dll", CharSet = CharSet.Unicode)]
	private static extern uint GetMappedFileNameW(IntPtr process, nuint address, [Out] char[] name, uint size);
}
