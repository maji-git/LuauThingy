namespace LuauThingy;

/// <summary>
/// A Luau error that has propagated into managed code.
/// </summary>
/// <remarks>
/// The C API reports errors by unwinding the native stack up to the next protected environment. Managed frames cannot be unwound that
/// way, so the bindings catch the error natively and throw this exception instead. When the exception leaves a <see cref="LuaFunction"/>
/// it is turned back into a Luau error carrying the original error object.
/// </remarks>
public sealed class LuaException : Exception
{
	/// <summary>
	/// Creates an error that, when thrown out of a <see cref="LuaFunction"/>, is raised in Luau with <paramref name="message"/> as the
	/// error object.
	/// </summary>
	/// <param name="message">Error message.</param>
	public LuaException(string message)
		: this(LuaStatus.ErrRun, message, 0)
	{
	}

	internal LuaException(LuaStatus status, string message, long id)
		: base(message)
	{
		Status = status;
		Id = id;
	}

	/// <summary>
	/// The status describing the kind of the error, see <see cref="LuaState.Status"/>.
	/// </summary>
	public LuaStatus Status { get; }

	internal long Id { get; }
}
