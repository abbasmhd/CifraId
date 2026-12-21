using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using CifraId.Configuration;
using CifraId.Encoding;
using CifraId.Services;
using Microsoft.Extensions.Options;

namespace CifraId.Benchmarks;

/// <summary>
/// Compares <see cref="CifraIdService"/> against <see cref="NoOpCifraIdService"/> for
/// single, batch, and enum encode/decode operations.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class ServiceBenchmarks
{
    private const int Id = 987_654_321;
    private const int BatchSize = 100;

    private ICifraIdService _service = null!;
    private ICifraIdService _noOp = null!;

    private int[] _ids = null!;
    private string[] _encodedIds = null!;
    private string[] _noOpEncodedIds = null!;

    private string _encodedEnum = null!;
    private string _noOpEncodedEnum = null!;

    /// <summary>Sample enum used for the enum encode/decode benchmarks.</summary>
    public enum Status
    {
        Pending = 1,
        Active = 2,
        Closed = 3,
    }

    [GlobalSetup]
    public void Setup()
    {
        // Fixed salt so results are reproducible across runs on the same machine.
        var settings = new HashSettings { Salt = "CifraId-Benchmark-Salt" };
        var encoder = new Encoder(Options.Create(settings));
        _service = new CifraIdService(encoder);
        _noOp = new NoOpCifraIdService();

        _ids = Enumerable.Range(1, BatchSize).Select(i => Id - i).ToArray();

        _encodedIds = _service.EncodeIds(_ids).Select(Require).ToArray();
        _noOpEncodedIds = _noOp.EncodeIds(_ids).Select(Require).ToArray();

        _encodedEnum = Require(_service.EncodeEnum(Status.Active));
        _noOpEncodedEnum = Require(_noOp.EncodeEnum(Status.Active));
    }

    [BenchmarkCategory("EncodeId"), Benchmark(Baseline = true)]
    public string? CifraIdService_EncodeId() => _service.EncodeId(Id);

    [BenchmarkCategory("EncodeId"), Benchmark]
    public string? NoOp_EncodeId() => _noOp.EncodeId(Id);

    [BenchmarkCategory("DecodeId"), Benchmark(Baseline = true)]
    public int? CifraIdService_DecodeId() => _service.DecodeId(_encodedIds[0]);

    [BenchmarkCategory("DecodeId"), Benchmark]
    public int? NoOp_DecodeId() => _noOp.DecodeId(_noOpEncodedIds[0]);

    [BenchmarkCategory("EncodeIds"), Benchmark(Baseline = true)]
    public string?[] CifraIdService_EncodeIds() => _service.EncodeIds(_ids);

    [BenchmarkCategory("EncodeIds"), Benchmark]
    public string?[] NoOp_EncodeIds() => _noOp.EncodeIds(_ids);

    [BenchmarkCategory("DecodeIds"), Benchmark(Baseline = true)]
    public int?[] CifraIdService_DecodeIds() => _service.DecodeIds(_encodedIds);

    [BenchmarkCategory("DecodeIds"), Benchmark]
    public int?[] NoOp_DecodeIds() => _noOp.DecodeIds(_noOpEncodedIds);

    [BenchmarkCategory("EncodeEnum"), Benchmark(Baseline = true)]
    public string? CifraIdService_EncodeEnum() => _service.EncodeEnum(Status.Active);

    [BenchmarkCategory("EncodeEnum"), Benchmark]
    public string? NoOp_EncodeEnum() => _noOp.EncodeEnum(Status.Active);

    [BenchmarkCategory("DecodeEnum"), Benchmark(Baseline = true)]
    public Status? CifraIdService_DecodeEnum() => _service.DecodeEnum<Status>(_encodedEnum);

    [BenchmarkCategory("DecodeEnum"), Benchmark]
    public Status? NoOp_DecodeEnum() => _noOp.DecodeEnum<Status>(_noOpEncodedEnum);

    private static string Require(string? value) =>
        value ?? throw new InvalidOperationException("Encoding produced no value; benchmark inputs are invalid.");
}
