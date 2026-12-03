# Avisos de terceiros

O NOVAIS boost inclui ou usa os componentes abaixo. Todos têm licença MIT.

| Componente | Versão | Uso | Origem |
|---|---|---|---|
| Intel PresentMon (console) | 2.6.0 | Captura de quadros no benchmark, embutido em `tools\` | https://github.com/GameTechDev/PresentMon |
| Microsoft.Diagnostics.Tracing.TraceEvent | 3.2.8 | Gravação ETW de DPC/ISR por driver | https://github.com/microsoft/perfview |
| Spectre.Console | 0.54.0 | Interface no terminal | https://github.com/spectreconsole/spectre.console |
| JsonSchema.Net | 9.5.0 | Validação do catálogo de ajustes | https://github.com/json-everything/json-everything |
| System.Management | 10.0.9 | Consultas WMI | https://github.com/dotnet/runtime |
| System.Diagnostics.EventLog | 10.0.9 | Leitura do log do Sistema no diagnóstico | https://github.com/dotnet/runtime |
| BenchmarkDotNet | 0.14.0 | Microbenchmarks do Core na F38 | https://github.com/dotnet/BenchmarkDotNet |

## Intel PresentMon

```
Copyright (C) 2017-2024 Intel Corporation

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"),
to deal in the Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom
the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included
in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS
OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL
THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES
OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE
OR OTHER DEALINGS IN THE SOFTWARE.
```

## Demais componentes (licença MIT)

```
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

Copyright de cada componente: Microsoft Corporation (TraceEvent), .NET Foundation e colaboradores (System.Management),
Patrik Svensson, Phil Scott, Nils Andresen e colaboradores (Spectre.Console), Greg Dennis (JsonSchema.Net).

## SDKs de GPU consultados, não distribuídos

O código não empacota DLL, driver ou binding binário de ADLX ou IGCL. A detecção é somente leitura e só fica ativa
quando uma implementação versionada for disponibilizada pelo driver/SDK oficial. O ADLX é mantido pela AMD em
[GPUOpen-LibrariesAndSDKs/ADLX](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX); o IGCL é mantido pela Intel em
[drivers.gpu.control-library](https://github.com/intel/drivers.gpu.control-library). Portanto não há SHA256 ou
licença de binário de fabricante a declarar neste pacote.
