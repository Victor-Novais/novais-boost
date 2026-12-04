# Matriz de Windows (F29.5 e F29.7)

Cada célula é uma VM limpa com snapshot. Rode `scripts/vm-matrix.ps1` dentro dela; o script escolhe o roteiro pela build e
grava `artifacts/vm-matrix/<build>-<edição>-<arquitetura>.json`. Copie o JSON para `lab/vm-matrix/` e marque a célula aqui.

| Versão | Build | Home | Pro | Education | Enterprise LTSC | IoT Enterprise | Roteiro |
|---|---|---|---|---|---|---|---|
| Windows 10 22H2 | 19045 | ⛔ P-01 | ⛔ P-01 | ⛔ P-01 | — | — | Somente leitura; `--aplicar` recusado |
| Windows 10 LTSC 2021 | 19044 | — | — | — | ⛔ P-01 | ⛔ P-01 | Somente leitura; `--aplicar` recusado |
| Windows 11 23H2 | 22631 | ⛔ P-01 | ⛔ P-01 | ⛔ P-01 | — | — | Leitura + `vm-test.ps1` |
| Windows 11 24H2 | 26100 | ⛔ P-01 | ⛔ P-01 | ⛔ P-01 | ⛔ P-01 (LTSC 2024) | ⛔ P-01 | Leitura + `vm-test.ps1` |
| Windows 11 25H2 | 26200 | ⛔ P-01 | ⛔ P-01 | ⛔ P-01 | — | — | Leitura + `vm-test.ps1` |
| Windows 11 ARM64 | 26100+ | — | ⛔ P-03 | — | — | — | Snapdragon X real; leitura + `vm-test.ps1` |

Notas por edição:

- **Home:** `defer-feature-updates` e outras políticas de Windows Update for Business ficam indisponíveis (`not-home`).
- **LTSC/IoT:** não trazem Microsoft Store, Widgets nem Copilot; os ajustes correspondentes devem aparecer como "já aplicado"
  ou indisponíveis, nunca como erro.
- **Education:** políticas de privacidade podem vir definidas pela edição; o diagnóstico mostra o valor atual.
- **PC gerenciado:** uma célula extra com a VM em domínio de teste ou MDM de teste confirma o modo somente leitura (F29.9).
