# Guia do testador beta

Atualizado em 16/12/2026. Este guia é para quem recebeu acesso privado ao beta do NOVAIS boost.

> O servidor beta só deve ser usado depois da entrada em produção assistida, que depende de P-13, P-14 e P-18. A distribuição assinada também depende de P-05. Só comece quando o organizador fornecer um executável confiável e o convite individual. Não ignore alertas do SmartScreen nem desligue proteções do Windows para abrir o programa.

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

A versão oficial usa o servidor próprio NOVAIS por HTTPS. Quando ele estiver ativo, a primeira abertura mostra a URL de destino e o que é enviado, e pergunta uma única vez se pode enviar. Com "sim", cada relatório redigido vai ao servidor no fim da execução. Para parar, desligue o beta em **11 — Configurações**. O domínio e a hospedagem dependem da configuração do organizador; confira o endereço exibido antes de consentir.

Se você compilou o código-fonte sem o destino embutido, o organizador fornece um arquivo JSON com `server` (URL HTTPS base) e `code`. Mantenha esse arquivo privado. Para importá-lo:

```powershell
& ".\NOVAIS boost.exe" --beta-convite "$env:USERPROFILE\Downloads\convite.json"
```

Importar o convite configura destino e código, sem ativar envios. Depois do consentimento, o envio é automático ao fim de cada execução (otimizar, aplicar, reparar ou provar). Se o servidor estiver desligado, o relatório fica na fila por até 30 dias e tenta novamente após 1 min, 10 min, 1 h, 6 h e, depois, a cada 24 h. O Guardian reenvia quando está ativo. A mensagem de servidor desligado é informativa; itens expirados são removidos.

Rode `& ".\NOVAIS boost.exe" --beta-status` para ver, sem rede, servidor, consentimento, nome do PC, ID da instalação, quantidade na fila e o que falta. Se quiser testar disponibilidade, rode `& ".\NOVAIS boost.exe" --beta-status --testar`; essa opção consulta somente `/health`.

O relatório completo permanece no PC em `%ProgramData%\NOVAIS boost\relatorios`. Itens aguardando envio ficam em `%ProgramData%\NOVAIS boost\beta\fila`. O servidor associa os relatórios à instalação aleatória para permitir consulta e exclusão, mantém os dados por até 12 meses e não grava endereços IP. O operador autorizado pode consultar os dados pseudonimizados no painel privado. Erros e base coletiva têm consentimentos separados. Nunca envie o código do convite por issue, e-mail público ou comentário de suporte.

## 6. Desfaça os ajustes

Para reverter pelo menu, escolha **8 — Reverter / Backups** e selecione a reversão apropriada. Para desfazer todos os ajustes do aplicativo no terminal:

```powershell
& ".\NOVAIS boost.exe" --reverter-tudo --confirmar
```

Confirme a elevação do Windows se for solicitada. Reinicie o PC se o aplicativo pedir e confira o resultado no menu **8 — Reverter / Backups**. Se a reversão falhar, não tente editar o Registro manualmente: preserve o relatório local, pare de testar e procure o organizador. O ponto de restauração criado antes do teste é a recuperação do Windows caso seja necessária.

## 7. Retire consentimento ou peça exclusão

Em **11 — Configurações**, desligue o consentimento desejado para interromper futuros envios de beta, erros ou base coletiva. Para excluir dados beta enviados, escolha a opção de exclusão e confirme. O app envia um pedido autenticado ao servidor, sem anexar relatório ou código do convite. A exclusão depende de o servidor estar disponível e processar o pedido.

Antes de compartilhar qualquer relatório ou log para suporte, abra-o e remova informações que possam identificar você ou seu PC. Consulte [a política de privacidade](PRIVACIDADE.md) para os detalhes do envio, da fila e da exclusão.
