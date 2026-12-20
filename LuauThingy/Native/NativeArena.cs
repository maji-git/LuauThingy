using System.Runtime.InteropServices;
using System.Text;

namespace LuauThingy.Native;

internal sealed unsafe class NativeArena : IDisposable
{
	private readonly List<nint> _allocations = [];

	public byte* String(string? value) => value is null ? null : String(value, out _);

	public byte* String(string value, out nuint length)
	{
		int count = Encoding.UTF8.GetByteCount(value);
		byte* result = (byte*)Allocate((nuint)count + 1);
		Encoding.UTF8.GetBytes(value, new Span<byte>(result, count));
		result[count] = 0;
		length = (nuint)count;
		return result;
	}

	public byte** StringArray(IReadOnlyCollection<string>? values)
	{
		if (values is null || values.Count == 0)
			return null;

		byte** result = (byte**)Allocate((nuint)(values.Count + 1) * (nuint)sizeof(byte*));
		int index = 0;

		foreach (string value in values)
			result[index++] = String(value);

		result[index] = null;
		return result;
	}

	public void Dispose()
	{
		foreach (nint allocation in _allocations)
			NativeMemory.Free((void*)allocation);

		_allocations.Clear();
	}

	private void* Allocate(nuint size)
	{
		void* result = NativeMemory.Alloc(size);
		_allocations.Add((nint)result);
		return result;
	}
}
