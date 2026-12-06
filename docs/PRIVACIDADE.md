# Política de privacidade do NOVAIS boost

Última atualização: 27/11/2026. Este texto segue a Lei Geral de Proteção de Dados (LGPD, Lei 13.709/2018).

## O que fica no seu PC

Backups, logs, relatórios, configurações e o resultado dos testes ficam em `C:\ProgramData\NOVAIS boost`. Nada disso sai do
seu computador, a não ser nos três casos opcionais abaixo.

## O que pode ser enviado (só se você ativar)

Os dois envios vêm **desligados**. Você pode ligar ou desligar a qualquer momento em [11] Configurações.

1. **Base anônima de resultados.** Depois de um "Provar ajustes": modelo da CPU e da GPU, RAM (GB e MT/s), build do Windows,
   mês do teste, ids dos ajustes testados, grupo, jogo, veredito e a variação relativa (FPS médio e 1% low, com o intervalo de
   confiança). A tela de consentimento mostra o envio exato antes de você decidir.
2. **Relatório de erros.** Tipo da exceção, mensagem sem caminhos, nomes, e-mails ou IPs, linhas do código onde aconteceu,
   versão do app e build do Windows.
3. **Relatório do programa beta.** Só com convite importado, consentimento ativado e confirmação antes de cada envio. O app
   mostra o destino HTTPS e permite revisar o JSON exato. O relatório pode incluir o nome que você escolheu para o PC, um ID
   aleatório da instalação, modelos de hardware, versão do Windows, ajustes e resultados. O endpoint e o código do convite
   ficam em `settings.json`; o código não vai na URL. Importar convite ou ativar consentimento não envia nada.

**Nunca** são enviados: `MachineName`, nome de usuário, e-mail, número de série, endereço MAC, endereço IP ou caminho
pessoal. O nome do PC que pode aparecer em um relatório beta é escolhido pelo testador; o app nunca o preenche a partir do
nome do computador no Windows. A lista de programas instalados também não é enviada.

## Base legal e finalidade

Consentimento (art. 7º, I). Os dados servem só para mostrar quais ajustes funcionam em cada tipo de hardware e para corrigir
erros. Como não identificam ninguém, são dados anonimizados (art. 12).

## Seus direitos

Você pode retirar o consentimento a qualquer momento (desligando a opção). Como os dados não têm vínculo com você, não é
possível localizar e apagar um envio específico depois de feito.

## Contato

Abra uma issue no repositório do projeto no GitHub.
