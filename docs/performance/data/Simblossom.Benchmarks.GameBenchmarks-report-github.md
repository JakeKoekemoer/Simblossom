```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core i7-9700KF CPU 3.60GHz (Coffee Lake), 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host]   : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method      | Mean             | Error             | StdDev          | Gen0     | Gen1     | Allocated |
|------------ |-----------------:|------------------:|----------------:|---------:|---------:|----------:|
| LoadContent | 6,211,411.458 ns | 4,497,470.7386 ns | 246,521.5482 ns | 765.6250 | 531.2500 | 4846289 B |
| NewFarm     |     1,656.757 ns |       311.7929 ns |      17.0904 ns |   0.9727 |   0.0134 |    6112 B |
| WriteSave   |    13,445.357 ns |     5,367.6370 ns |     294.2183 ns |   3.8452 |   0.0610 |   24146 B |
| Night       |     8,140.536 ns |     4,555.7461 ns |     249.7158 ns |   1.7395 |        - |   10973 B |
| Tick        |         9.733 ns |         0.6183 ns |       0.0339 ns |        - |        - |         - |
