# Painel NOVAIS boost

Painel privado do servidor beta, em pt-BR. Foi desenhado como uma ferramenta de operação: PC, execução e recebimento são identificáveis antes de métricas agregadas. As telas consultam os endpoints administrativos da API e não substituem respostas vazias por dados sintéticos. Fixtures determinísticas são usadas somente nos testes de navegador. A direção da Visão geral prioriza, conforme a escolha do usuário, a atividade diária dos relatórios e a quantidade que chegou com atraso.

## Direção

O conceito **Folha de sessão** orienta a trilha de recebimento: início da execução, horário recebido e duração do atraso aparecem em colunas previsíveis. A lista usa linhas tabulares e, em telas menores, cartões empilhados. A direção não usa placares nem a metáfora visual de uma estação.

## Tokens

| Token | Claro | Escuro | Uso |
|---|---|---|---|
| Marca principal | `#7C3AED` | `#C084FC` | foco, seleção e ação primária |
| Marca intermediária | `#A855F7` | `#A855F7` | marca NOVAIS e gráficos |
| Marca suave | `#C084FC` | `#7C3AED` | estados sutis e realce |
| Fundo | `#F8F6FA` | `#17121F` | tela |
| Superfície | `#FFFFFF` | `#21172F` | cartão, menu e painel |
| Texto principal | `#21172F` | `#F6F3FA` | títulos e dados |
| Texto secundário | `#61576D` | `#C3B8CF` | explicações e metadados |
| Borda | `#E4DCEB` | `#3A2C47` | separação estrutural |
| Atraso | `#8A5A00` | `#F2C66D` | atraso com rótulo textual |

- Tipografia: Geist Sans nos controles e títulos; numerais tabulares e pilha mono do sistema para horários, IDs e versões.
- Raio de controle: 0,5rem. Bordas finas substituem sombras decorativas.
- A interface respeita `prefers-reduced-motion`; dados e estados não dependem só de cor.
- Gráficos trazem um resumo textual ou tabela equivalente.

## Componentes

Usamos shadcn/ui no sistema Base para botão, campo, rótulo, cartão, badge, tabela, seleção, abas, separador, menu, tooltip, sheet e gráfico. `@/components/ui` contém componentes gerados pelo CLI; mudanças de estilo vêm dos tokens, sem redefinir a aparência interna a cada tela.

## Layout e rotas

- A área autenticada tem navegação lateral no desktop, cabeçalho com período/versão/hardware/Windows/modo e conteúdo com largura de leitura limitada.
- A URL guarda os filtros globais ativos. O padrão de 7 dias aparece na interface sem poluir o endereço; abrir ou compartilhar uma URL com filtros conserva a visão selecionada.
- Em 390 px, a navegação fica em sheet, filtros podem rolar horizontalmente e linhas de tabela viram listas com rótulos.
- Login fica fora do shell autenticado e pede senha e TOTP em etapas distintas.
- `/api/overview` fornece métricas agregadas e série diária; `/api/runs` usa cursor, `pageSize` máximo 100, filtros e busca; detalhes retornam o JSON bruto já redigido.
- `/api/installations` usa páginas de até 100 itens e busca; detalhe do PC consulta a instalação e a linha do tempo de execuções no recorte atual. As opções dos filtros vêm de `/api/filter-options`.
- `/ajustes` e `/ajustes/:id` mostram contagens e taxa de falha, motivos, hardware, build do Windows, versão e execuções recentes por ajuste. `/diagnostico` compara disparos e resolução antes/depois, persistência, novas regras e suspeitas. `/ganho` separa GN-01 do A/B coletivo e só conta limites inferiores de IC acima de zero como ganho comprovado.
- `/erros` agrupa assinaturas já redigidas; `/versoes` compara a taxa de falha das duas versões mais recentes; `/auditoria` mostra achados abertos e ação sugerida. O botão `audit.json` baixa apenas contagens agregadas de achados ativos, sem identificadores ou detalhes brutos; os CSVs exportam as linhas filtradas carregadas.
- `/admin` opera códigos beta (o valor novo é exibido uma única vez), revoga/exclui instalações com confirmação, configura retenção e webhook, mostra banco, sessão de teste ativa (“Ativa desde …”), resultado do último backup concluído e leitura disponível do disco, e registra ações. A sessão atual não é apresentada como falha de backup. Webhook aceita HTTPS em host Discord/Telegram, porta padrão e caminho exato; Discord não aceita query e Telegram exige somente `?chat_id=<id>` ou `?chat_id=@canal`. O destino inteiro é cifrado no banco e não retorna pela API. O JSON do log administrativo é uma exportação separada, restrita ao operador.
- Tabelas de análise têm busca, ordenação, paginação de 50 linhas e estado na URL. A API limita agregados e instalações por página para manter respostas previsíveis.
- Todos os endpoints do painel exigem a sessão da aplicação. O menu permite sair e envia o CSRF da sessão; falha de API tem estado e tentativa de repetição visíveis.

## Estados e acessibilidade

Cada rota oferece estados de carregamento, vazio, erro, não encontrado e falta de sessão com uma ação seguinte clara. Foco visível, teclado, rótulos de formulário, contraste AA e alvos de toque confortáveis fazem parte dos componentes. A validação automatizada inclui axe em viewports de 390 px e 1280 px; Playwright verifica também LCP < 2,5 s e latência amostrada de interação < 200 ms com 10 mil execuções sintéticas.
