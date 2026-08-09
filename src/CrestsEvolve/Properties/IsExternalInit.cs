// Polyfill: netstandard2.1 does not define IsExternalInit, which init-only setters
// and records require when LangVersion is set to latest.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
