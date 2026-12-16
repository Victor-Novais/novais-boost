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
- Todos os endpoints do painel exigem a sessão da aplicação. O menu permite sair e envia o CSRF da sessão; falha de API tem estado e tentativa de repetição visíveis.

## Estados e acessibilidade

Cada rota oferece estados de carregamento, vazio, erro, não encontrado e falta de sessão com uma ação seguinte clara. Foco visível, teclado, rótulos de formulário, contraste AA e alvos de toque confortáveis fazem parte dos componentes. A validação automatizada inclui axe em viewports de 390 px e 1280 px; Playwright verifica também LCP < 2,5 s e latência amostrada de interação < 200 ms com 10 mil execuções sintéticas.
