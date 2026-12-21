using Microsoft.AspNetCore.Mvc;
using CifraId.ModelBinding;

namespace CifraId.Attributes;

/// <summary>
/// Binds an action parameter from a CifraId-encoded value, similar to <c>[FromQuery]</c>.
/// The parameter must be <c>int</c>, <c>long</c>, an enum, or a nullable of these.
/// The raw value is read from route, query, or other value providers and decoded.
/// </summary>
/// <example>
/// <code>
/// [HttpGet("{orderId}")]
/// public ActionResult&lt;OrderResponseDto&gt; GetOrder([FromCifraId] int orderId) { ... }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class FromCifraIdAttribute : ModelBinderAttribute
{
    /// <summary>
    /// Initializes a new instance of <see cref="FromCifraIdAttribute"/>.
    /// </summary>
    public FromCifraIdAttribute()
        : base(typeof(CifraIdParameterModelBinder))
    {
    }
}
