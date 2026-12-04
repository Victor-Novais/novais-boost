# Desempenho e budgets da F38

Os limites de desempenho ficam em `data/budgets.json`. O script `scripts/perf-budget.ps1` executa somente os modos de leitura `--doctor --json` e `--diagnostico --json`, mede o p95 do diagnóstico e verifica o tamanho do executável.

Os limites de CPU do monitor e memória privada do Guardian são declarados, mas não são inferidos a partir de uma execução CLI curta: exigem uma sessão Windows com o processo em observação. O script os imprime como `não medidos` e emite aviso para evitar um falso verde. A confirmação é registrada por máquina em `docs/VALIDACAO.md`.

O projeto `benchmarks/NovaisBoost.Benchmarks.csproj` contém microbenchmarks reproduzíveis para a análise de frames e a avaliação estatística A/B. Ele não é executado durante o uso normal do aplicativo.
