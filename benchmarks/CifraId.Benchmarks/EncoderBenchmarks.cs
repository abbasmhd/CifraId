using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using CifraId.Configuration;
using CifraId.Encoding;
using Microsoft.Extensions.Options;

namespace CifraId.Benchmarks;

/// <summary>
/// Compares <see cref="Encoder"/> (Hashids-style obfuscation) against <see cref="NoOpEncoder"/>.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class EncoderBenchmarks
{
    private const int SmallId = 42;
    private const int LargeId = 987_654_321;
    private const int NearMaxId = int.MaxValue - 1;

    private Encoder _encoder = null!;
    private NoOpEncoder _noOp = null!;

    private string _encodedSmall = null!;
    private string _encodedLarge = null!;
    private string _noOpSmall = null!;
    private string _noOpLarge = null!;

    [GlobalSetup]
    public void Setup()
    {
        // Fixed salt so results are reproducible across runs on the same machine.
        var settings = new HashSettings { Salt = "CifraId-Benchmark-Salt" };
        _encoder = new Encoder(Options.Create(settings));
        _noOp = new NoOpEncoder();

        _encodedSmall = Require(_encoder.Encode(SmallId));
        _encodedLarge = Require(_encoder.Encode(LargeId));
        _noOpSmall = Require(_noOp.Encode(SmallId));
        _noOpLarge = Require(_noOp.Encode(LargeId));
    }

    [BenchmarkCategory("Encode-Small"), Benchmark(Baseline = true)]
    public long? Encoder_Encode_Small() => _encoder.Encode(SmallId);

    [BenchmarkCategory("Encode-Small"), Benchmark]
    public long? NoOp_Encode_Small() => _noOp.Encode(SmallId);

    [BenchmarkCategory("Encode-Large"), Benchmark(Baseline = true)]
    public long? Encoder_Encode_Large() => _encoder.Encode(LargeId);

    [BenchmarkCategory("Encode-Large"), Benchmark]
    public long? NoOp_Encode_Large() => _noOp.Encode(LargeId);

    [BenchmarkCategory("Encode-NearMax"), Benchmark(Baseline = true)]
    public long? Encoder_Encode_NearMax() => _encoder.Encode(NearMaxId);

    [BenchmarkCategory("Encode-NearMax"), Benchmark]
    public long? NoOp_Encode_NearMax() => _noOp.Encode(NearMaxId);

    [BenchmarkCategory("Decode-Small"), Benchmark(Baseline = true)]
    public int? Encoder_Decode_Small() => _encoder.Decode(_encodedSmall);

    [BenchmarkCategory("Decode-Small"), Benchmark]
    public int? NoOp_Decode_Small() => _noOp.Decode(_noOpSmall);

    [BenchmarkCategory("Decode-Large"), Benchmark(Baseline = true)]
    public int? Encoder_Decode_Large() => _encoder.Decode(_encodedLarge);

    [BenchmarkCategory("Decode-Large"), Benchmark]
    public int? NoOp_Decode_Large() => _noOp.Decode(_noOpLarge);

    private static string Require(long? value) =>
        value?.ToString() ?? throw new InvalidOperationException("Encoding produced no value; benchmark inputs are invalid.");
}
