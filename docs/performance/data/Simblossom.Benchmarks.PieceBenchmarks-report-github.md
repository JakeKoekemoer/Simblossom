```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core i7-9700KF CPU 3.60GHz (Coffee Lake), 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host]   : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method | Piece       | Mean     | Error    | StdDev   | Gen0     | Gen1    | Gen2    | Allocated |
|------- |------------ |---------:|---------:|---------:|---------:|--------:|--------:|----------:|
| **Write**  | **Farm-Spring** | **485.6 μs** | **197.9 μs** | **10.85 μs** |  **91.7969** | **18.5547** |       **-** | **566.52 KB** |
| **Write**  | **Finale**      | **347.7 μs** | **221.4 μs** | **12.14 μs** |  **71.2891** |  **9.7656** |       **-** | **437.28 KB** |
| **Write**  | **Market**      | **794.6 μs** | **114.4 μs** |  **6.27 μs** | **155.2734** | **60.5469** | **30.2734** | **985.17 KB** |
