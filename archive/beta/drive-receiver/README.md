# Receptor beta legado (arquivado)

Este receptor do Google Apps Script foi substituído pela API própria NOVAIS em `server/`. O aplicativo atual envia relatórios
consentidos ao servidor por `BetaReportClient`; este diretório não é necessário, não é implantado pela CI e não deve ser
usado para novos convites ou instalações.

Os arquivos `Code.gs` e `test/` permanecem aqui somente como registro histórico da F55. O teste `npm test` desta pasta não faz
parte das verificações do produto atual. Não há endpoint, código beta ou credencial real neste arquivo.

Para preparar uma implantação nova, siga [`server/docs/GO-LIVE.md`](../../../server/docs/GO-LIVE.md) e as ações listadas em
[`docs/PENDENCIAS_USUARIO.md`](../../../docs/PENDENCIAS_USUARIO.md). O legado continua bloqueado na migração de configurações
para que uma cópia antiga não volte a enviar para `script.google.com`.
