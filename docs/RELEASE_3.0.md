# Preparar o release 3.0

Este roteiro prepara assinatura, artefatos e manifestos, mas não autoriza publicar. P-04 (licença), P-05 (certificado), P-06/P-11 (hospedagem, domínio e contato) continuam decisões externas. Enquanto qualquer uma delas estiver pendente, não crie nem envie a tag `v3.0.0`.

## 1. Pré-requisitos

- Feche os itens de código da Parte 5 e confira `docs/LANCAMENTO.md`, `docs/AUDITORIA.md` e o CI verde na `main`.
- Decida a licença em `docs/DECISOES.md`; o gerador usa `Proprietary` enquanto P-04 não tiver decisão.
- Escolha onde hospedar os arquivos e `latest.json`, configure o domínio HTTPS e o e-mail de suporte em `docs/PRIVACIDADE.md` (P-06/P-11).
- Faça a validação P-01 e os testes de instalação/rollback em uma VM descartável. Não use a conta principal.

## 2. Assinatura (P-05)

Use um certificado de assinatura de código que passe a política vigente do Windows e do fornecedor de distribuição. Não gere um certificado de teste para o release público. Para a CI com PFX, cadastre `SIGNING_PFX_BASE64` e `SIGNING_PFX_PASSWORD` em **Settings → Secrets and variables → Actions**. Nunca grave o PFX, a senha ou o conteúdo Base64 no repositório, em artefatos ou no log.

O workflow `.github/workflows/release.yml` injeta os dois segredos no processo de build. Sem assinatura Authenticode válida, ele recusa criar o draft. O comando local equivalente, em uma máquina segura com o certificado e SDK já instalados, é:

```powershell
# Execute só em um agente seguro no qual o cofre já injetou os dois valores no processo.
pwsh .\scripts\build.ps1 -Version 3.0.0 `
  -PfxBase64Variable SIGNING_PFX_BASE64 `
  -PfxPasswordVariable SIGNING_PFX_PASSWORD `
  -RequireSigning
```

Se a organização usar Microsoft Artifact Signing, configure `-TrustedSigningMetadata` e `-TrustedSigningDlib` conforme a [documentação oficial de integração](https://learn.microsoft.com/azure/trusted-signing/how-to-signing-integrations). O `build.ps1` passa os argumentos `/dlib` e `/dmdf` ao SignTool.

## 3. Gerar e revisar os arquivos

Depois que P-04/P-05/P-06 forem resolvidos, faça o build assinado, gere os metadados e confira as assinaturas e hashes:

```powershell
pwsh .\scripts\release-assets.ps1 `
  -Version 3.0.0 `
  -Directory .\artifacts\publish `
  -Output .\artifacts\release `
  -Assets .\src\NovaisBoost.App\obj\project.assets.json

Get-AuthenticodeSignature '.\artifacts\publish\NOVAIS boost.exe' | Format-List
Get-AuthenticodeSignature '.\artifacts\publish\NOVAIS boost GUI.exe' | Format-List
Get-FileHash '.\artifacts\publish\NOVAIS boost.exe' -Algorithm SHA256
Get-Content .\artifacts\release\SHA256SUMS.txt
```

Revise `latest.json`, `latest-gui.json`, o SBOM, `winget/` e `scoop/`. Se P-06 escolher outro host, gere novamente com `-DownloadBaseUrl` e `-ManifestUrl`; confira que `updates.manifestUrl`, URL de download e domínio estão alinhados. Não altere o formato de `latest.json`: versões instaladas recusam campos extras.

## 4. Testar o manifesto winget

Em uma VM Windows descartável com App Installer/WinGet:

```powershell
winget validate --manifest .\artifacts\release\winget
winget install --manifest .\artifacts\release\winget
```

O segundo comando instala o pacote indicado pelo manifesto local; execute-o somente na VM de teste, confira desinstalação e reinstalação e não aceite avisos de licença em nome de outra pessoa. Veja a referência de [validação de manifestos](https://learn.microsoft.com/windows/package-manager/winget/validate), [instalação a partir de manifesto local](https://learn.microsoft.com/windows/package-manager/winget/install) e [envio ao repositório](https://learn.microsoft.com/windows/package-manager/package/repository).

## 5. Criar um draft (somente após aprovação externa)

Releia P-04/P-05/P-06/P-11, confirme que o commit está na `main` e que a assinatura é válida. Só então crie e envie a tag; isso dispara `.github/workflows/release.yml`, que gera os artefatos e abre um release **draft**:

```powershell
git switch main
git pull --ff-only
git tag -a v3.0.0 -m 'NOVAIS boost 3.0.0'
git push origin v3.0.0
gh run watch
gh release view v3.0.0
```

Revise o draft e os artefatos. A publicação final, envio a `microsoft/winget-pkgs`, publicação do bucket Scoop, envio ao Microsoft Security Intelligence e anúncio ficam com o responsável pelo produto; nenhum deles é feito por este roteiro. O PR do winget deve ser aberto pelo mantenedor depois da validação, seguindo o fluxo oficial do repositório.

## Estado em código

`release.yml`, `build.ps1` e `release-assets.ps1` já automatizam build, testes, assinatura disponível, hashes, manifests e o draft condicionado a uma tag e assinatura válida. Nenhuma tag, release, instalação por winget ou publicação foi executada para a v3.0. P-04, P-05, P-06/P-11 e P-09 permanecem em `docs/PENDENCIAS_USUARIO.md` até decisão ou validação do responsável.
