// Vendored third-party code: MultiValueDictionary (Microsoft experimental collections, corefxlab), adapted; not commented here.
using System;
namespace Validation
{
	[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
	internal sealed class ValidatedNotNullAttribute : Attribute
	{
	}
}
