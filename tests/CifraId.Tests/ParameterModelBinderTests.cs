using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using CifraId.Attributes;
using CifraId.Configuration;
using CifraId.Encoding;
using CifraId.ModelBinding;
using CifraId.Services;

namespace CifraId.Tests;

public class ParameterModelBinderTests
{
    private const string ParamName = "orderId";

    private readonly ICifraIdService _service;
    private readonly CifraIdParameterModelBinder _binder = new();

    public ParameterModelBinderTests()
    {
        var settings = Options.Create(new HashSettings
        {
            Salt = "param-binder-test-salt",
            MinHashLength = 6,
        });
        _service = new CifraIdService(new Encoder(settings));
    }

    [Fact]
    public async Task Binds_Int_Parameter()
    {
        var ctx = CreateContext<int>(_service.EncodeId(42)!);

        await _binder.BindModelAsync(ctx);

        Assert.True(ctx.Result.IsModelSet);
        Assert.Equal(42, Assert.IsType<int>(ctx.Result.Model));
        Assert.True(ctx.ModelState.IsValid);
    }

    [Fact]
    public async Task Binds_Long_Parameter()
    {
        var ctx = CreateContext<long>(_service.EncodeId(123456789L)!);

        await _binder.BindModelAsync(ctx);

        Assert.True(ctx.Result.IsModelSet);
        Assert.Equal(123456789L, Assert.IsType<long>(ctx.Result.Model));
    }

    [Fact]
    public async Task Binds_Enum_Parameter()
    {
        var ctx = CreateContext<TestStatus>(_service.EncodeEnum(TestStatus.Inactive)!);

        await _binder.BindModelAsync(ctx);

        Assert.True(ctx.Result.IsModelSet);
        Assert.Equal(TestStatus.Inactive, Assert.IsType<TestStatus>(ctx.Result.Model));
    }

    [Fact]
    public async Task Binds_Nullable_Int_Parameter()
    {
        var ctx = CreateContext<int?>(_service.EncodeId(7)!);

        await _binder.BindModelAsync(ctx);

        Assert.True(ctx.Result.IsModelSet);
        Assert.Equal(7, Assert.IsType<int>(ctx.Result.Model));
    }

    [Fact]
    public async Task Missing_Nullable_Parameter_Binds_Null()
    {
        var ctx = CreateContext<int?>(null);

        await _binder.BindModelAsync(ctx);

        Assert.True(ctx.Result.IsModelSet);
        Assert.Null(ctx.Result.Model);
        Assert.True(ctx.ModelState.IsValid);
    }

    [Fact]
    public async Task Missing_NonNullable_Parameter_Adds_Error()
    {
        var ctx = CreateContext<int>(null);

        await _binder.BindModelAsync(ctx);

        Assert.False(ctx.Result.IsModelSet);
        Assert.False(ctx.ModelState.IsValid);
        Assert.True(ctx.ModelState.ContainsKey(ParamName));
    }

    [Fact]
    public async Task Invalid_Encoded_Value_Adds_Error()
    {
        var ctx = CreateContext<int>("not-a-valid-id");

        await _binder.BindModelAsync(ctx);

        Assert.False(ctx.Result.IsModelSet);
        Assert.False(ctx.ModelState.IsValid);
        Assert.True(ctx.ModelState.ContainsKey(ParamName));
    }

    [Fact]
    public async Task Unsupported_Type_Adds_Error()
    {
        var ctx = CreateContext<string>("anything");

        await _binder.BindModelAsync(ctx);

        Assert.False(ctx.Result.IsModelSet);
        Assert.False(ctx.ModelState.IsValid);
    }

    [Fact]
    public void FromCifraId_Attribute_Uses_Parameter_Binder()
    {
        var attr = new FromCifraIdAttribute();

        Assert.Equal(typeof(CifraIdParameterModelBinder), attr.BinderType);
    }

    private ModelBindingContext CreateContext<T>(string? rawValue)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_service);
        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        var values = new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>();
        if (rawValue is not null)
        {
            values[ParamName] = rawValue;
        }

        return new DefaultModelBindingContext
        {
            ModelMetadata = new EmptyModelMetadataProvider().GetMetadataForType(typeof(T)),
            ModelName = ParamName,
            ValueProvider = new QueryStringValueProvider(
                Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.Query,
                new Microsoft.AspNetCore.Http.QueryCollection(values),
                System.Globalization.CultureInfo.InvariantCulture),
            ActionContext = new Microsoft.AspNetCore.Mvc.ActionContext { HttpContext = httpContext },
            ModelState = new ModelStateDictionary(),
        };
    }
}
