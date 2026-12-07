# Guia do testador beta

Atualizado em 07/12/2026. Este guia é para quem recebeu acesso privado ao beta do NOVAIS boost.

> A preparação do código está concluída, mas o receptor e os convites ainda dependem de P-12/P-13, e a distribuição assinada depende de P-05. Só comece quando o organizador fornecer um executável confiável e o convite individual. Não ignore alertas do SmartScreen nem desligue proteções do Windows para abrir o programa.

## 1. Prepare um PC de teste

- Use Windows 11 de 64 bits em um PC de teste ou em uma instalação que você possa recuperar. Evite seu PC principal e feche jogos, transmissões e trabalhos importantes antes de aplicar ajustes.
- Mantenha Defender, Secure Boot, TPM, firewall e SmartScreen ligados. O NOVAIS boost não pede para desativá-los.
- Obtenha o executável e o SHA-256 diretamente do organizador. No PowerShell, na pasta do arquivo, confira:

  ```powershell
  Get-FileHash ".\NOVAIS boost.exe" -Algorithm SHA256
  ```

  Compare todos os 64 caracteres com o valor recebido por um canal confiável. Se o hash não coincidir, ou se o Windows avisar que o arquivo não pode ser verificado, não abra o arquivo; peça orientação ao organizador.

O aplicativo é um executável único, sem instalador. Guarde-o numa pasta própria, como `Documentos\NOVAIS beta`; não é preciso copiar arquivos para pastas do Windows.

## 2. Crie um ponto de restauração

Antes de qualquer aplicação:

1. Salve seu trabalho e abra **Criar um ponto de restauração** pelo menu Iniciar.
2. Em **Proteção do Sistema**, selecione a unidade do Windows e confira se a proteção está ativa.
3. Selecione **Criar**, dê um nome como `Antes do NOVAIS beta - AAAA-MM-DD` e aguarde a confirmação do Windows.
4. Se o Windows não permitir criar o ponto, pare antes de aplicar ajustes e avise o organizador.

O NOVAIS também tenta criar um ponto e exporta os valores anteriores antes de aplicar. O ponto manual dá uma opção de recuperação independente. Não use a Restauração do Sistema como substituto do comando de reversão do aplicativo.

## 3. Faça primeiro as leituras

Abra o PowerShell na pasta do executável. Estes comandos não alteram o Windows:

```powershell
& ".\NOVAIS boost.exe" --doctor --json
& ".\NOVAIS boost.exe" --diagnostico --json
& ".\NOVAIS boost.exe" --simular --json
```

Leia os avisos e a simulação. Na primeira abertura interativa, escolha um nome de 3 a 40 caracteres para identificar este PC nos relatórios. Use um nome inventado ou genérico; o programa não usa o nome do computador do Windows. Anote também o local do relatório que o aplicativo mostrar.

## 4. Revise e aplique somente se estiver pronto

1. Abra o menu do aplicativo e escolha **2 — Otimização Universal**.
2. Revise cada ajuste, seu risco e a simulação. Não aplique itens que você não entende ou que não quer testar.
3. Confirme a aplicação somente depois de verificar o ponto de restauração e o backup. O menu pede elevação do Windows quando necessário.
4. Aguarde o resultado e a leitura de volta. Se algum ajuste falhar ou ficar sem verificação, anote o ID e a mensagem exibida; não repita a aplicação às cegas.

O padrão é simular. Não use `--confirmar` sem compreender que ele autoriza escrita no sistema.

## 5. Decida sobre o envio

A versão oficial já vem com o destino do beta. Na primeira abertura, o app mostra o que é enviado e pergunta uma única vez se pode enviar. Com "sim", cada relatório vai sozinho ao Drive do beta no fim da execução, e o app mostra o link ou o erro. Para parar, desligue o envio em **11 — Configurações**.

Se você compilou o código-fonte sem o destino embutido, o organizador fornece um arquivo JSON com um endpoint HTTPS e um código. Mantenha esse arquivo privado. Para importá-lo:

```powershell
& ".\NOVAIS boost.exe" --beta-convite "$env:USERPROFILE\Downloads\convite.json"
```

Importar o convite configura o destino e o código e mostra a mesma pergunta de consentimento. Depois do "sim", o envio é automático ao fim de cada execução (otimizar, aplicar, reparar ou provar). Se falhar, o relatório fica na fila e é reenviado na próxima abertura; itens expirados são removidos após sete dias.

Se nada chegar ao Drive, rode `& ".\NOVAIS boost.exe" --beta-status`. Ele mostra, sem usar a rede, o receptor, se há código, consentimento, nome do PC, ID da instalação, quantos relatórios estão na fila e o que falta.

O relatório completo permanece no PC em `%ProgramData%\NOVAIS boost\relatorios`. Itens aguardando envio ficam em `%ProgramData%\NOVAIS boost\beta\fila`. O envio, quando habilitado pelo responsável, cria ou atualiza no Drive os dados associados ao PC escolhido e acrescenta a execução à planilha-índice. Não há envio sem o seu consentimento. Nunca envie o código do convite por issue, e-mail público ou comentário de suporte.

## 6. Desfaça os ajustes

Para reverter pelo menu, escolha **8 — Reverter / Backups** e selecione a reversão apropriada. Para desfazer todos os ajustes do aplicativo no terminal:

```powershell
& ".\NOVAIS boost.exe" --reverter-tudo --confirmar
```

Confirme a elevação do Windows se for solicitada. Reinicie o PC se o aplicativo pedir e confira o resultado no menu **8 — Reverter / Backups**. Se a reversão falhar, não tente editar o Registro manualmente: preserve o relatório local, pare de testar e procure o organizador. O ponto de restauração criado antes do teste é a recuperação do Windows caso seja necessária.

## 7. Retire consentimento ou peça exclusão

Em **11 — Configurações**, desligue o consentimento para interromper envios futuros. Para pedir a exclusão dos dados beta enviados, escolha a opção de exclusão e confirme. O pedido envia o ID aleatório da instalação e o código do convite, sem anexar relatório. A exclusão depende do receptor processar o pedido; no Apps Script, os arquivos vão para a Lixeira do Drive e o proprietário precisa esvaziá-la para remoção permanente.

Antes de compartilhar qualquer relatório ou log para suporte, abra-o e remova informações que possam identificar você ou seu PC. Consulte [a política de privacidade](PRIVACIDADE.md) para os detalhes do envio, da fila e da exclusão.
