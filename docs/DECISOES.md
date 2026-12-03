# Decisões de engenharia

| Data | Fase | Decisão | Motivo |
|---|---|---|---|
| 03/12/2026 | F33 | Manter o aplicativo sem driver de kernel próprio | APIs do Windows e dos fabricantes reduzem dependências de segurança e compatibilidade com anti-cheat. |
| 03/12/2026 | F33 | Guardian usa AboveNormal por padrão | High é opcional. A prioridade padrão deixa espaço para áudio, streaming e tarefas do sistema. |
| 03/12/2026 | F33 | Low Latency Mode fica fora do catálogo NVIDIA | A integração exige confirmação do identificador e dos valores aplicáveis. Os jogos compatíveis têm orientação para Reflex. |
| 03/12/2026 | F33 | Overwatch 2 segue como guia | Preservar os arquivos controlados pelo jogo até existir um formato de configuração validado. |
| 03/12/2026 | BUG-01 | Vestígios genéricos não atribuem marca | Uma afinidade forçada ou um reparo sugerido pode ter origem manual. A associação com um fabricante exige um nome listado. |
| 03/12/2026 | BUG-05 | As médias existentes continuam no veredito A/B e nas evidências antigas | Os percentis aparecem em métricas próprias. Arquivos antigos continuam legíveis, com percentis ausentes quando a captura não os contém. |
| 03/12/2026 | BUG-06 | Classificar gravidade pela distância ao limiar efetivo | Isso aplica a mesma escala de gravidade com medianas e mínimos configurados diferentes. |
| 03/12/2026 | BUG-07 | Histórico por contexto da conta | Diagnósticos sem elevação salvam só nota e achados em `%LOCALAPPDATA%`. Diagnósticos elevados e tarefas usam a pasta de relatórios protegida. |
| 03/12/2026 | F33.6 | CA1716 desativada em `SystemInterfaces.cs` | Preservar os nomes `Get`, `Set` e `Error` dos contratos C# existentes. |
| 03/12/2026 | F33.6 | CA1720 desativada em `TweakDefinition.cs` | `RegistryValueType.String` reflete o tipo nativo e o nome gravado no catálogo e em backups. |
| 03/12/2026 | F33.6 | CA1861 desativada nos testes | Arrays locais deixam o dado de cada cenário visível e independente. A regra continua ativa no código de produção. |
