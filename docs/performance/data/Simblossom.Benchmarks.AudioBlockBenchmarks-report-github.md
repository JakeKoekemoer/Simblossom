```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
Intel Core i7-9700KF CPU 3.60GHz (Coffee Lake), 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host]   : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method      | Piece       | Sampled | Mean     | Error      | StdDev   | Allocated |
|------------ |------------ |-------- |---------:|-----------:|---------:|----------:|
| **RenderBlock** | **Evening**     | **False**   | **288.7 μs** |   **625.2 μs** | **34.27 μs** |         **-** |
| **RenderBlock** | **Evening**     | **True**    | **171.3 μs** |   **190.5 μs** | **10.44 μs** |         **-** |
| **RenderBlock** | **Farm-Autumn** | **False**   | **258.1 μs** |   **925.7 μs** | **50.74 μs** |         **-** |
| **RenderBlock** | **Farm-Autumn** | **True**    | **144.3 μs** |   **118.7 μs** |  **6.50 μs** |         **-** |
| **RenderBlock** | **Farm-Spring** | **False**   | **271.9 μs** | **1,387.8 μs** | **76.07 μs** |         **-** |
| **RenderBlock** | **Farm-Spring** | **True**    | **156.5 μs** |   **211.3 μs** | **11.58 μs** |         **-** |
| **RenderBlock** | **Farm-Summer** | **False**   | **365.4 μs** |   **777.9 μs** | **42.64 μs** |         **-** |
| **RenderBlock** | **Farm-Summer** | **True**    | **168.3 μs** |   **109.4 μs** |  **6.00 μs** |         **-** |
| **RenderBlock** | **Farm-Winter** | **False**   | **248.8 μs** | **1,042.5 μs** | **57.14 μs** |         **-** |
| **RenderBlock** | **Farm-Winter** | **True**    | **182.5 μs** |   **239.3 μs** | **13.12 μs** |         **-** |
| **RenderBlock** | **Finale**      | **False**   | **362.9 μs** |   **960.6 μs** | **52.66 μs** |         **-** |
| **RenderBlock** | **Finale**      | **True**    | **208.2 μs** |   **526.8 μs** | **28.87 μs** |         **-** |
| **RenderBlock** | **IntroCity**   | **False**   | **262.4 μs** |   **927.7 μs** | **50.85 μs** |         **-** |
| **RenderBlock** | **IntroCity**   | **True**    | **135.0 μs** |   **175.0 μs** |  **9.59 μs** |         **-** |
| **RenderBlock** | **Market**      | **False**   | **228.3 μs** |   **134.9 μs** |  **7.40 μs** |         **-** |
| **RenderBlock** | **Market**      | **True**    | **148.9 μs** |   **108.8 μs** |  **5.96 μs** |         **-** |
| **RenderBlock** | **Village**     | **False**   | **253.7 μs** |   **801.5 μs** | **43.93 μs** |         **-** |
| **RenderBlock** | **Village**     | **True**    | **147.2 μs** |   **195.4 μs** | **10.71 μs** |         **-** |
