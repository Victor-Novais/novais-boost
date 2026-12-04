# Registro de validação

Este arquivo é o livro de evidências do Portão V. Uma linha só pode ser marcada `ok` depois de executar o roteiro na
máquina indicada; fixtures e `-WhatIf` comprovam o caminho do código, não o comportamento do Windows real.

| Data | Fase/ID | Máquina | Windows/build | Passos executados | Resultado | Evidência | Observações |
|---|---|---|---|---|---|---|---|
| 03/12/2026 | F36 código | ambiente Linux | SDK .NET 10.0.15 | `dotnet build ... -warnaserror`; Core; fakes ADLX/IGCL | ok (código) | testes automatizados | APIs Windows ficam pendentes de Windows real |
| — | F26.1 | LAB-1 | — | `scripts/vm-smoke.ps1`, `scripts/vm-test.ps1` | ⛔ P-01 | — | VM/Sandbox ainda não disponível |
| — | F26.11 | LAB-2..6 | — | matriz anti-cheat com contas secundárias | ⛔ P-03/P-09 | — | não executar com conta principal |
| — | F26.8 / A04 | LAB-1 + 3 PCs | — | comparar máximos por driver em execuções equivalentes | ⛔ P-01/P-03 | — | aplicar o roteiro de DPC/ISR abaixo |

## Roteiro por máquina

1. Criar snapshot limpo e executar `scripts/vm-smoke.ps1`.
2. Executar `scripts/vm-damage.ps1 -IUnderstandThisIsAVm` somente na VM; reparar e confirmar relatório vazio.
3. Executar `scripts/vm-test.ps1 -IUnderstandThisIsAVm` e guardar os exports antes/depois.
4. Executar `NOVAIS boost.exe --laboratorio cs2-demo --grupo <grupo> --rodadas 5 --json` e guardar a saída em
   `lab/<maquina>/<AAAA-MM-DD>/plan.json`.
5. Para cada grupo, capturar cinco rodadas antes e cinco depois na mesma cena, reiniciando quando o ajuste exigir;
   copiar os CSVs e o HTML para a pasta da máquina.
6. Preencher `docs/RESULTADOS.md` somente com `measured` quando o IC e o veredito do NOVAIS forem reais.

## Comparação DPC/ISR com LatencyMon

1. Repita o mesmo cenário em execuções de 20 s. No terminal elevado use Benchmark → DPC/ISR por driver. Na outra execução use LatencyMon com a mesma carga e duração. Alterne a ordem por rodada e registre a versão de cada ferramenta.
2. Guarde a tabela NOVAIS e a guia Drivers do LatencyMon em `lab/<máquina>/<data>/`. Crie `novais-dpc.csv` e `latencymon-dpc.csv` com as colunas `driver,max_us` e ponto decimal. No NOVAIS anote o maior entre o máximo DPC e o máximo ISR. No LatencyMon converta o maior tempo reportado por driver de ms para µs multiplicando por 1.000.
3. Rode `pwsh ./scripts/compare-latencymon.ps1 -NovaisCsv ./novais-dpc.csv -LatencyMonCsv ./latencymon-dpc.csv -OutputCsv ./dpc-comparacao.csv` na pasta da rodada. Compare os módulos em comum com tolerância de 10% e registre valores ausentes ou fora da tolerância. Repita em VM e em três PCs para fechar A04.

## Estado das dependências

- P-01 bloqueia a execução do portão V e qualquer alteração de sistema em VM.
- P-02 bloqueia uma linha de base honesta no desktop de desenvolvimento.
- P-03 bloqueia a validação em Radeon, Arc, notebooks e PC de 8 GB.
- P-09 bloqueia testes com anti-cheat em contas do laboratório.
