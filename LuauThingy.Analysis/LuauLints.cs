namespace LuauThingy.Analysis;

/// <summary>
/// The checks performed by the linter, see <see href="https://luau.org/lint"/>.
/// </summary>
/// <remarks>
/// The name of each member is the <see cref="LuauDiagnostic.Code"/> of the warnings it reports. A module can turn a check off with a
/// <c>--!nolint Name</c> comment.
/// </remarks>
[Flags]
public enum LuauLints : ulong
{
	/// <summary>No checks.</summary>
	None = 0,

	/// <summary>A global that is not defined is read. Superseded by the type checker.</summary>
	UnknownGlobal = 1UL << 1,

	/// <summary>A deprecated global is used.</summary>
	DeprecatedGlobal = 1UL << 2,

	/// <summary>A global is only used inside one function, and could be a local.</summary>
	GlobalUsedAsLocal = 1UL << 3,

	/// <summary>A local has the same name as another local or a global.</summary>
	LocalShadow = 1UL << 4,

	/// <summary>Several statements are on the same line.</summary>
	SameLineStatement = 1UL << 5,

	/// <summary>A statement spans several lines without being indented.</summary>
	MultiLineStatement = 1UL << 6,

	/// <summary>A local is never used.</summary>
	LocalUnused = 1UL << 7,

	/// <summary>A function is never used.</summary>
	FunctionUnused = 1UL << 8,

	/// <summary>The result of a <c>require</c> is never used.</summary>
	ImportUnused = 1UL << 9,

	/// <summary>A built-in global is overwritten.</summary>
	BuiltinGlobalWrite = 1UL << 10,

	/// <summary>The placeholder <c>_</c> is read.</summary>
	PlaceholderRead = 1UL << 11,

	/// <summary>Code can never be reached.</summary>
	UnreachableCode = 1UL << 12,

	/// <summary>A type name compared with the result of <c>type</c> or <c>typeof</c> does not exist.</summary>
	UnknownType = 1UL << 13,

	/// <summary>The range of a <c>for</c> loop looks wrong.</summary>
	ForRange = 1UL << 14,

	/// <summary>An assignment has a different number of variables and values.</summary>
	UnbalancedAssignment = 1UL << 15,

	/// <summary>A function returns a value on some paths, but not on others.</summary>
	ImplicitReturn = 1UL << 16,

	/// <summary>A local or parameter is defined twice in the same statement.</summary>
	DuplicateLocal = 1UL << 17,

	/// <summary>A format string or pattern is invalid.</summary>
	FormatString = 1UL << 18,

	/// <summary>A table literal defines the same key twice.</summary>
	TableLiteral = 1UL << 19,

	/// <summary>A local is read before it is given a value.</summary>
	UninitializedLocal = 1UL << 20,

	/// <summary>A function is defined twice in the same scope.</summary>
	DuplicateFunction = 1UL << 21,

	/// <summary>A deprecated function or property is used.</summary>
	DeprecatedApi = 1UL << 22,

	/// <summary>A <c>table</c> function is used in a way that looks wrong.</summary>
	TableOperations = 1UL << 23,

	/// <summary>The same condition is checked twice.</summary>
	DuplicateCondition = 1UL << 24,

	/// <summary>An <c>a and b or c</c> expression always evaluates to <c>c</c>.</summary>
	MisleadingAndOr = 1UL << 25,

	/// <summary>A <c>--!</c> comment is unknown or misplaced.</summary>
	CommentDirective = 1UL << 26,

	/// <summary>A number literal loses precision.</summary>
	IntegerParsing = 1UL << 27,

	/// <summary>A comparison such as <c>not a == b</c> does not do what it looks like.</summary>
	ComparisonPrecedence = 1UL << 28,

	/// <summary>A <c>@native</c> attribute has no effect, because the whole module is already native.</summary>
	RedundantNativeAttribute = 1UL << 29,

	/// <summary>Every check, including the ones added by later versions of Luau.</summary>
	All = ulong.MaxValue,
}
