# Receptor beta no Google Drive

Este receptor recebe relatórios de execução do NOVAIS boost por HTTPS e grava os dados na pasta privada `NovaisBoost_beta`
da conta que implantou o Apps Script. Ele cria uma planilha de índice com as abas `Execuções` e `Ajustes` e, no primeiro
relatório de cada instalação, um documento com o nome escolhido para o PC e os seis primeiros caracteres do ID. O JSON
recebido também é guardado em `dados/<ID>`.

O receptor aceita o esquema v1 do `RunReport`, exige `consent.userConsentGiven: true`, limita o corpo a 256 KiB e aceita até
20 relatórios por ID de instalação por dia. O código do convite é comparado no servidor e nunca é gravado nos documentos,
na planilha ou nos arquivos JSON. O nome do PC precisa ser escolhido pelo testador e corresponder ao nome dentro do
relatório.

## Testar os mocks localmente

Não é necessário instalar `clasp` nem conectar uma conta Google para rodar os testes. No PowerShell, na raiz do repositório:

```powershell
Set-Location .\beta\drive-receiver
npm test
```

Os testes executam o `Code.gs` em Node e substituem `DriveApp`, `DocumentApp` e `SpreadsheetApp` por mocks. Eles cobrem o
limite de tamanho, a validação, o limite diário, a criação da pasta/planilha/abas/documento, as duas tabelas e a exclusão
isolada de linhas por instalação. Isso não implanta o script nem acessa uma conta real.

## P-12 — implantar e autorizar o receptor

Faça estes passos na conta Google que será dona dos dados do beta:

1. Abra [script.google.com](https://script.google.com) e crie um projeto independente para o receptor.
2. Substitua o conteúdo de `Code.gs` pelo arquivo deste diretório e salve o projeto. Não copie testes, convites ou valores
   reais para o repositório.
3. Abra **Configurações do projeto → Propriedades do script**. Adicione `BETA_CODE` com o código aleatório gerado na etapa
   P-13. Se a pasta `NovaisBoost_beta` já existe no Meu Drive, também adicione `BETA_FOLDER_ID` com o ID da pasta (o trecho
   depois de `/folders/` na URL do Drive). Essa propriedade é opcional: sem ela o script procura a pasta pelo nome e, se não
   encontrar, cria uma. Não compartilhe a pasta do Drive com os testadores.
4. No seletor de funções, escolha `authorizeReceiver` e clique em **Executar**. Revise a tela de permissões e autorize o
    acesso do script ao Drive, Documentos e Planilhas da sua conta. Essa função prepara a pasta e as duas abas com cabeçalhos
    fixos; ela não cria um documento de PC nem envia um relatório.
5. Clique em **Implantar → Nova implantação** e escolha **App da Web**. Use a descrição `NOVAIS boost beta receiver`,
   configure **Executar como: eu** e **Quem pode acessar: qualquer pessoa**, inclusive sem login, e clique em **Implantar**.
   O acesso público é necessário para que o app de um testador consiga enviar o POST sem uma sessão Google; o código do
   convite e a cota diária são validados pelo receptor.
6. Copie a URL do app da Web que termina em `/exec` para um local privado. Essa URL é necessária no arquivo de convite e
   não deve ser publicada em issues, documentação pública ou no repositório.

Se o projeto já estiver implantado e você editar `Code.gs`, use **Implantar → Gerenciar implantações → Editar → Nova versão →
Implantar** para atualizar a versão mantendo o endereço `/exec` existente. As opções de execução e acesso seguem os
controles de [Apps Script Web Apps](https://developers.google.com/apps-script/guides/web).

O receptor usa `ContentService`. O Google redireciona a resposta JSON para uma URL temporária em `script.googleusercontent.com`;
clientes HTTP precisam seguir esse redirecionamento para ler o resultado. Consulte a [documentação de Content Service](https://developers.google.com/apps-script/guides/content#redirects).

## P-13 — gerar o código e preparar convites

Gere 32 bytes aleatórios com o gerador criptográfico do Windows PowerShell. Rode localmente, guarde o resultado em um
gerenciador de senhas e não o salve em arquivo versionado:

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
$rng.GetBytes($bytes)
$code = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
$rng.Dispose()
$code
```

Cadastre esse valor como `BETA_CODE` nas Propriedades do script. Se trocar o valor, atualize a propriedade e gere novos
convites; os antigos deixarão de funcionar. Alterar somente uma propriedade não exige uma nova versão da implantação.

Crie um arquivo UTF-8 fora do repositório para cada testador. O formato aceito tem somente estas duas propriedades:

```json
{
  "endpoint": "https://example.invalid/replace-with-the-web-app-url",
  "code": "EXEMPLO_NAO_USAR"
}
```

Substitua os dois exemplos pelos valores reais fora do repositório. O arquivo real deve ficar acessível somente ao
testador escolhido e ser enviado por um canal privado. Para o receptor Apps Script, o endpoint deve ser a URL `/exec`
copiada no P-12. Se o responsável provisionou o Worker alternativo conforme `backend/README.md`, use a URL HTTPS
terminada em `/v1/beta-report`. O código vai no corpo das requisições, nunca na URL. Não cole nenhum dos valores reais em
issues, commits, screenshots ou logs.

O testador importa o arquivo assim:

```powershell
& '.\NOVAIS boost.exe' --beta-convite 'C:\caminho\NOVAIS-beta-convite.json'
```

Importar o convite guarda as configurações e mostra a pergunta de consentimento. Depois do "sim", cada relatório é enviado
automaticamente ao fim da execução.

## Envio automático na versão oficial

Para que todo mundo que baixar a release envie sem convite, cadastre os dois valores como segredos do repositório no GitHub
(**Settings → Secrets and variables → Actions → New repository secret**), ou rode no seu terminal:

```powershell
gh secret set NOVAIS_BETA_ENDPOINT   # cole a URL /exec do P-12
gh secret set NOVAIS_BETA_CODE       # cole o mesmo valor de BETA_CODE
```

O workflow `release.yml` passa os segredos ao `scripts/build.ps1`, e o `NovaisBoost.App.csproj` grava os dois valores no
exe. Na primeira abertura, o app pede o consentimento uma única vez; depois disso, envia sozinho. Quem clona e compila o
código-fonte não tem os segredos e só envia depois de importar um convite. O código embutido pode ser extraído do exe: ele
filtra envios aleatórios, e o receptor também valida formato, tamanho e limite diário por instalação. Para trocar o código,
atualize `BETA_CODE`, o segredo e publique uma release nova.

Para testar localmente com o receptor real, defina as variáveis só na sessão do terminal antes de compilar:

```powershell
$env:NOVAIS_BETA_ENDPOINT = Read-Host 'URL /exec'
$env:NOVAIS_BETA_CODE = Read-Host 'Código do beta'
dotnet build src/NovaisBoost.App
``` Para conferir as chamadas e o redator de privacidade sem uma conta Google, rode os testes
com mocks da primeira seção. Não envie um relatório de um PC real como teste de implantação.

## Arquivos e exclusão

- `NovaisBoost_beta - Índice`, aba `Execuções`: uma linha por execução. Colunas fixas: data, ID, nome, versão, CPU, GPU,
  RAM, Windows, notebook, nível, ajustes no plano, aplicados, verificados, já estavam, pulados, falhas, saúde antes, saúde
  depois, problemas resolvidos, GN-01, IC, opinião e duração.
- Aba `Ajustes`: uma linha por ajuste de cada execução, com data, ID da instalação, PC escolhido, ID da execução, ID do
  ajuste, resultado e motivo. Resultados ausentes aparecem como `unknown`; ajustes excluídos aparecem como `skipped` com o
  motivo tipado. Texto de exceção não é copiado para esta aba.
- Um documento por instalação, nomeado `<nome escolhido> - <6 caracteres do ID>`, com a execução mais recente no topo.
- `dados/<ID>/<data>.json`: cópia JSON do relatório, sem o código do convite.
- A ação `delete` valida o código e o ID, move para a Lixeira do Drive a pasta `dados/<ID>` e o documento daquele PC,
  remove as linhas correspondentes das abas `Execuções` e `Ajustes` e limpa os contadores diários. Os itens de outros IDs e a planilha compartilhada
  permanecem. Só o proprietário da conta pode esvaziar a Lixeira para tornar a remoção permanente; não apague a pasta
  compartilhada manualmente enquanto houver relatórios ativos.

Para analisar uma exportação, baixe as abas `Execuções` e `Ajustes` como CSV em uma pasta local, por exemplo `dados/exportacao`, e rode
`pwsh -NoProfile -File scripts/beta-analise.ps1 -InputPath .\dados\exportacao -OutputPath docs/BETA.md`. O script também lê os
JSON brutos em `dados/`. Ele grava apenas contagens agregadas, classe ampla de hardware e IDs de ajuste/regra; não inclui
nome do PC, ID de instalação nem texto livre de opinião.

A API usa [`Folder.setTrashed`](https://developers.google.com/apps-script/reference/drive/folder#settrashedtrashed) e
[`Sheet.deleteRow`](https://developers.google.com/apps-script/reference/spreadsheet/sheet#deleterowrowposition) para esta
operação.

A implantação e a autorização são feitas pelo dono da conta Google. Este repositório não contém credenciais, URL real do
receptor ou código ativo.
