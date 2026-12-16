# Política de privacidade do NOVAIS boost

Última atualização: 07/12/2026. Este texto segue a Lei Geral de Proteção de Dados (LGPD, Lei 13.709/2018).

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

O programa beta é opcional. A versão oficial já traz o destino HTTPS do beta; quem compila o código-fonte sem ele só envia
depois de importar um convite. Na primeira abertura, uma tela mostra o destino e os dados enviados e pede o seu
consentimento, uma única vez. Depois do "sim", cada relatório é enviado automaticamente ao fim da execução, e o app mostra o
link do documento ou o erro. Configurar o destino ou responder à tela, por si só, não faz chamadas de rede. Você pode
retirar o consentimento em [11] Configurações; a partir daí nada mais é enviado.

O relatório pode incluir o nome do PC escolhido pelo testador, um ID aleatório da instalação, modelos de hardware, versão
do Windows, ajustes e resultados. O aplicativo nunca preenche o nome escolhido com `MachineName`. Esses dados são
pseudonimizados, não anônimos: o ID aleatório agrupa envios da mesma instalação e o nome escolhido pode identificar você.
**Nunca** são enviados `MachineName`, nome de usuário, e-mail, número de série, endereço MAC, endereço IP, caminho pessoal
ou lista de programas instalados.

O endpoint e o código ficam em `settings.json`; o código não vai na URL nem nos relatórios. O código embutido na versão oficial
serve para filtrar envios aleatórios e não é segredo forte: o receptor também limita tamanho, formato e quantidade por instalação. Relatórios redigidos
aguardam localmente em `%ProgramData%\NOVAIS boost\beta\fila` quando o envio falha, e são reenviados na próxima abertura,
sem nova pergunta, enquanto o consentimento estiver ativo. Falhas de conexão ficam na fila por até sete dias,
e itens expirados são removidos. Os relatórios completos continuam no PC em `%ProgramData%\NOVAIS boost\relatorios`.

O receptor Apps Script, quando implantado pelo responsável, grava os dados em `NovaisBoost_beta`, com documento por PC,
arquivo JSON por execução em `dados/<id>` e linha no índice. A alternativa Worker em `/v1/beta-report` pode guardar os dados
em D1; implantação e retenção dependem da revisão P-07. Não há receptor habilitado por este texto.

Para pedir exclusão, use [11] Configurações e confirme. O aplicativo envia ao mesmo destino apenas o ID aleatório e o código
do convite, sem incluir relatório. O Apps Script remove as linhas de `Execuções` e `Ajustes` e move a pasta/arquivos e o
documento do PC para a Lixeira do Drive; somente o proprietário pode esvaziá-la para tornar a remoção permanente. O Worker
remove os registros correspondentes do D1. A exclusão depende de o receptor aceitar e processar o pedido.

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
