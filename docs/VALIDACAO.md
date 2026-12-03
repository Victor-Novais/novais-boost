# Registro de validação

Este arquivo é o livro de evidências do Portão V. Uma linha só pode ser marcada `ok` depois de executar o roteiro na
máquina indicada; fixtures e `-WhatIf` comprovam o caminho do código, não o comportamento do Windows real.

| Data | Fase/ID | Máquina | Windows/build | Passos executados | Resultado | Evidência | Observações |
|---|---|---|---|---|---|---|---|
| 03/12/2026 | F36 código | ambiente Linux | SDK .NET 10.0.15 | `dotnet build ... -warnaserror`; Core; fakes ADLX/IGCL | ok (código) | testes automatizados | APIs Windows ficam pendentes de Windows real |
| — | F26.1 | LAB-1 | — | `scripts/vm-smoke.ps1`, `scripts/vm-test.ps1` | ⛔ P-01 | — | VM/Sandbox ainda não disponível |
| — | F26.11 | LAB-2..6 | — | matriz anti-cheat com contas secundárias | ⛔ P-03/P-09 | — | não executar com conta principal |

## Roteiro por máquina

1. Criar snapshot limpo e executar `scripts/vm-smoke.ps1`.
2. Executar `scripts/vm-damage.ps1 -IUnderstandThisIsAVm` somente na VM; reparar e confirmar relatório vazio.
3. Executar `scripts/vm-test.ps1 -IUnderstandThisIsAVm` e guardar os exports antes/depois.
4. Executar `NOVAIS boost.exe --laboratorio cs2-demo --grupo <grupo> --rodadas 5 --json` e guardar a saída em
   `lab/<maquina>/<AAAA-MM-DD>/plan.json`.
5. Para cada grupo, capturar cinco rodadas antes e cinco depois na mesma cena, reiniciando quando o ajuste exigir;
   copiar os CSVs e o HTML para a pasta da máquina.
6. Preencher `docs/RESULTADOS.md` somente com `measured` quando o IC e o veredito do NOVAIS forem reais.

## Estado das dependências

- P-01 bloqueia a execução do portão V e qualquer alteração de sistema em VM.
- P-02 bloqueia uma linha de base honesta no desktop de desenvolvimento.
- P-03 bloqueia a validação em Radeon, Arc, notebooks e PC de 8 GB.
- P-09 bloqueia testes com anti-cheat em contas do laboratório.
