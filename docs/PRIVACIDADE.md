# Política de privacidade do NOVAIS boost

Última atualização: 16/12/2026. Este texto segue a Lei Geral de Proteção de Dados (LGPD, Lei 13.709/2018).

## O que fica no seu PC

Backups, logs, relatórios, configurações e o resultado dos testes ficam em `C:\ProgramData\NOVAIS boost`. Nada disso sai do
seu computador, a não ser nos três casos opcionais abaixo.

## O que pode ser enviado (só se você ativar)

Os envios opcionais ficam **desligados por padrão**. Você pode ligar ou desligar a qualquer momento em [11] Configurações.

1. **Base anônima de resultados.** Depois de um "Provar ajustes": modelo da CPU e da GPU, RAM (GB e MT/s), build do Windows,
   mês do teste, ids dos ajustes testados, grupo, jogo, veredito e a variação relativa (FPS médio e 1% low, com o intervalo de
   confiança). A tela de consentimento mostra o envio exato antes de você decidir.
2. **Relatório de erros.** Tipo da exceção, mensagem sem caminhos, nomes, e-mails ou IPs, linhas do código onde aconteceu,
   versão do app e build do Windows.
3. **Relatório do programa beta.** O envio exige um destino configurado e o seu consentimento, pedido uma única vez. Os dados, a fila,
   os destinos e a exclusão estão descritos em [Programa beta](#programa-beta).

## Programa beta

O programa beta é opcional e envia à API do servidor próprio NOVAIS por HTTPS. A versão oficial recebe a URL e o código de
acesso como segredos de build; quem compila sem eles pode importar um convite. A primeira abertura mostra o destino e os dados
enviados, e pede consentimento uma vez para aquele servidor. Só depois dessa autorização o app cadastra a instalação e envia
relatórios redigidos. O beta pode ser desligado em [11] Configurações; erros e base coletiva têm controles de consentimento
separados. `--beta-status` não usa a rede; `--beta-status --testar` faz uma consulta explícita somente a `/health`.

### Destino e tratamento no servidor

O domínio e a hospedagem são escolhidos pelo operador do projeto na entrada em produção assistida; não são fixados nesta
política. A implantação depende de concluir P-13 e P-14. Até esse passo, não há servidor de produção ativo nem coleta remota
do beta. Quando ativo, o PostgreSQL guarda relatórios redigidos e dados necessários ao painel privado, acessível ao operador
com senha, TOTP e a camada externa de acesso. O servidor aplica retenção padrão de 12 meses. Os backups são cifrados e mantidos
em até 30 arquivos; o destino externo depende da configuração local do operador.

O relatório pode incluir o nome do PC escolhido pelo testador, um ID aleatório da instalação, modelos de hardware, versão
do Windows, ajustes e resultados. O aplicativo nunca preenche o nome escolhido com `MachineName`. Esses dados são
pseudonimizados, não anônimos: o ID aleatório agrupa envios da mesma instalação e o nome escolhido pode identificar você.
**Nunca** são enviados `MachineName`, nome de usuário, e-mail, número de série, endereço MAC, endereço IP, caminho pessoal
ou lista de programas instalados.

O servidor e o código ficam em `settings.json`; o código não vai na URL nem nos relatórios. O token bearer da instalação é
guardado separadamente sob `%LOCALAPPDATA%\NOVAIS boost\beta` e protegido com DPAPI CurrentUser. O servidor grava relatórios
redigidos e projeções em PostgreSQL; a retenção padrão é de 12 meses, configurável pelo operador. Relatórios completos
continuam no PC em `%ProgramData%\NOVAIS boost\relatorios`.

Se o servidor ou a rede estiver indisponível, o relatório redigido fica em `%ProgramData%\NOVAIS boost\beta\fila` por até
30 dias. As tentativas seguem 1 min, 10 min, 1 h, 6 h e depois a cada 24 h; o Guardian verifica a fila enquanto estiver
ativo. O app exibe uma mensagem neutra quando o servidor está desligado. Itens vencidos são removidos.

O relatório beta é pseudonimizado, não anônimo: pode conter o nome escolhido para o PC, GUID aleatório da instalação,
hardware, versão do Windows, ajustes, resultados e opinião opcional. O redator do app e da API remove usuário, `MachineName`,
caminhos pessoais, serial, MAC, IP, e-mail e lista de programas. O servidor usa o IP apenas em memória para limitar pedidos;
não o grava no banco.

Para pedir exclusão, use [11] Configurações e confirme. O app envia um `DELETE /v1/installations/me` autenticado pelo token
da instalação, sem relatório ou código beta. A API remove dados associados àquela instalação; o token local só é removido
depois de a API confirmar. A exclusão depende do servidor estar disponível e processar o pedido.

**Relatórios de erro** só são enviados quando a opção própria está ligada. Incluem tipo da exceção, mensagem e stack trace
sanitizados, versão do app, build do Windows e horário; ficam também guardados localmente. **Base coletiva** tem uma opção
separada: envia classe ampla de hardware e medidas do A/B, e lê agregados públicos. Nenhuma dessas opções é ligada pelo
consentimento beta de execução. Erros e base coletiva vinculam o consentimento ao servidor vigente; ao trocar o convite, a
autorização anterior é removida e precisa ser dada de novo.

## Base legal e finalidade

Consentimento (art. 7º, I). Os dados servem só para mostrar quais ajustes funcionam em cada tipo de hardware e para corrigir
erros. Os relatórios do programa beta são pseudonimizados: o ID aleatório permite agrupar envios da mesma instalação, e o
nome escolhido pelo testador pode identificá-lo. Portanto, não os tratamos como dados anônimos. Os relatórios da base
coletiva não expõem esse ID nas consultas públicas. O servidor associa cada resultado ao ID do bearer autenticado apenas para
permitir exclusão pelo testador; essa associação é apagada junto com os demais dados quando a instalação pede exclusão.

## Seus direitos

Você pode retirar o consentimento a qualquer momento, desligando a opção. Para os detalhes do pedido de exclusão beta, veja
a seção acima. Os resultados enviados à base coletiva são agregados sem ID de instalação e não podem ser localizados
individualmente depois do envio.

## Contato

Abra uma issue no repositório do projeto no GitHub.
