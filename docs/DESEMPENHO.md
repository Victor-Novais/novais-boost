# Desempenho e budgets da F38

Os limites de desempenho ficam em `data/budgets.json`. O script `scripts/perf-budget.ps1` executa somente os modos de leitura `--doctor --json` e `--diagnostico --json`, mede o p95 do diagnóstico e verifica o tamanho do executável.

Os limites de CPU do monitor e memória privada do Guardian são declarados, mas não são inferidos a partir de uma execução CLI curta: exigem uma sessão Windows com o processo em observação. O script os imprime como `não medidos` e emite aviso para evitar um falso verde. A confirmação é registrada por máquina em `docs/VALIDACAO.md`.

Em 05/12/2026, cinco rodadas com o executável `win-x64` da F41 neste PC registraram 1,35 s no máximo do doctor e 6,16 s no p95 do diagnóstico. No mesmo build comprimido, o executável ocupou 45,05 MiB. O limite de 49,54 MiB usa a `main` de partida (`1314996`) como referência.

Em uma sessão de 35 s do `--monitor`, a janela de 25 s após os primeiros 5 s consumiu 0,734 s de CPU. Isso corresponde a 0,245% da capacidade total dos 12 processadores lógicos deste PC.

O projeto `benchmarks/NovaisBoost.Benchmarks.csproj` contém microbenchmarks reproduzíveis para a análise de frames e a avaliação estatística A/B. Ele não é executado durante o uso normal do aplicativo.
