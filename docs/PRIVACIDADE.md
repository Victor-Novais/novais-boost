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
3. **Relatório do programa beta.** Só com convite importado, consentimento ativado e confirmação antes de cada envio. O app
   mostra o destino HTTPS, um resumo e o JSON exato. Relatórios redigidos aguardam localmente em
   `%ProgramData%\NOVAIS boost\beta\fila`; na próxima abertura interativa, cada envio precisa de nova confirmação e a rede
   roda em segundo plano. Falhas de conexão ficam na fila por até sete dias. O relatório pode incluir o nome que você
   escolheu para o PC, um ID aleatório da instalação, modelos de hardware, versão do Windows, ajustes e resultados. O
   endpoint e o código do convite ficam em `settings.json`; o código não vai na URL. O receptor pode ser o Apps Script no
   Drive ou, se o responsável o configurar, a alternativa Worker em `/v1/beta-report`, que guarda o JSON em D1. A alternativa
   Worker também aceita exclusão por ID; sua implantação e retenção dependem da revisão P-07. Importar convite ou ativar
   consentimento não envia nada.
   Em [11] Configurações, você pode pedir a exclusão dos dados; só após confirmar o app envia ao mesmo destino o ID aleatório
   e o código do convite, sem incluir um relatório.

**Nunca** são enviados: `MachineName`, nome de usuário, e-mail, número de série, endereço MAC, endereço IP ou caminho
pessoal. O nome do PC que pode aparecer em um relatório beta é escolhido pelo testador; o app nunca o preenche a partir do
nome do computador no Windows. A lista de programas instalados também não é enviada.

## Base legal e finalidade

Consentimento (art. 7º, I). Os dados servem só para mostrar quais ajustes funcionam em cada tipo de hardware e para corrigir
erros. Os relatórios do programa beta são pseudonimizados: o ID aleatório permite agrupar envios da mesma instalação, e o
nome escolhido pelo testador pode identificá-lo. Portanto, não os tratamos como dados anônimos. Os relatórios da base
coletiva não incluem esse ID de instalação.

## Seus direitos

Você pode retirar o consentimento a qualquer momento (desligando a opção). Para apagar os relatórios beta de uma instalação,
use [11] Configurações e confirme o pedido de exclusão; o app envia ao receptor beta o ID aleatório e o código do convite,
sem enviar relatório. O Apps Script remove as linhas das abas `Execuções` e `Ajustes` e move a pasta e o documento para a Lixeira do Drive; somente
o proprietário pode esvaziá-la para tornar a remoção permanente. O Worker remove os registros correspondentes do D1. Em
ambos os casos, a exclusão depende de o receptor aceitar e processar o pedido. Os resultados enviados à base coletiva são
agregados sem ID de instalação e não podem ser localizados individualmente depois do envio.

## Contato

Abra uma issue no repositório do projeto no GitHub.
