# Notebook de primeira classe (F27)

O diagnóstico identifica a fonte atual (`GetSystemPowerStatus`), capacidade e desgaste quando `Win32_Battery` fornece os campos, zonas térmicas ACPI, a combinação iGPU/dGPU e a ligação do painel interno via `QueryDisplayConfig`/`EnumDisplayDevices`.

O token `laptop-ac-only` permite ajustes de energia na tomada e bloqueia-os na bateria. O Guardian relê a fonte durante a execução: restaura o plano agressivo ao remover o carregador, usa EcoQoS para o trabalho em segundo plano e retoma o perfil de jogo quando a tomada volta. Toda reversão passa pelo estado já salvo do Guardian.

O `--monitor` usa `CallNtPowerInformation(SystemBatteryState)` para a leitura de baixo custo a cada amostra e consulta `Win32_Battery` uma vez para status, desgaste e ciclos. Os campos ausentes permanecem nulos; o CSV identifica a fonte de cada linha. Não executa `powercfg /batteryreport`, pois esse comando grava um arquivo: a combinação nativa + WMI mantém o modo somente leitura e fornece os mesmos campos resumidos disponíveis pelo provedor.

Para ASUS, Lenovo, HP, Dell e MSI o programa só exibe uma recomendação documentada e detecta processos conhecidos. Não há escrita em Armoury Crate, G-Helper, Lenovo Vantage, OMEN, Dell Power Manager ou MSI Center: uma API pública e estável de escrita ainda precisa ser confirmada por fabricante.

Validação pendente: P-03 exige dois notebooks reais (um com dGPU/MUX e outro só com iGPU). Os resultados A/B devem ser registrados em `docs/VALIDACAO.md` e `docs/RESULTADOS.md`; os testes automatizados cobrem a decisão, o bloqueio em bateria e as regras de diagnóstico, mas não substituem hardware real.
