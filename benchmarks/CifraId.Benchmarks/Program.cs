using BenchmarkDotNet.Running;

// Run a subset with: dotnet run --project benchmarks/CifraId.Benchmarks -c Release -- --filter *EncoderBenchmarks*
BenchmarkSwitcher
    .FromAssembly(typeof(Program).Assembly)
    .Run(args);
