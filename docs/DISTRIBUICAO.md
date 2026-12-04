# Distribuição e releases (F31)

O código da distribuição está pronto. **Nada foi publicado**: faltam o certificado (P-05), a hospedagem e o domínio (P-06/P-11) e a licença (P-04). Este roteiro diz o que fazer quando cada um existir.

## O que o repositório já faz

| Peça | Onde | Estado |
|---|---|---|
| Build determinístico | `Directory.Build.props` (`Deterministic`, `ContinuousIntegrationBuild` na CI) | pronto |
| Assinatura | `scripts/build.ps1` (`-CertificateThumbprint`, `-TrustedSigningMetadata`, `-PfxBase64Variable`) | pronto; sem o segredo o build sai sem assinatura e avisa |
| SHA256, `latest.json`, SBOM, winget e Scoop | `scripts/release-assets.ps1` | pronto, testado |
| Release no GitHub | `.github/workflows/release.yml` (só em tag `v*`; recusa exe sem assinatura; cria rascunho) | pronto, nunca executado |
| Reputação | `scripts/reputation.ps1` (VirusTotal, meta ≤ 1 detecção) | pronto; usa o segredo `VT_API_KEY` |
| Instalador | `scripts/bootstrap.ps1` prefere a release assinada da mesma versão (SHA256 + Authenticode) e cai para o build local | pronto, testado |
| Atualização automática | `Updater` com SHA256, Authenticode e mesmo autor; devolve o exe antigo se a troca falhar; `--voltar-versao` | pronto, testado com fakes |
| Endereço do `latest.json` | `settings.json` → `updates.manifestUrl` (https). Esse host passa a valer também para o download | pronto |

## Arquivos de uma release

`scripts/release-assets.ps1 -Version X.Y.Z -Directory artifacts/publish -Output artifacts/release -Assets src/NovaisBoost.App/obj/project.assets.json`

| Arquivo | Para quê |
|---|---|
| `NOVAIS.boost.exe`, `NOVAIS.boost.GUI.exe` | O GitHub troca espaços por pontos no nome. |
| `SHA256SUMS.txt` | Conferência manual (`Get-FileHash`). |
| `latest.json` | O que a atualização automática lê. Mantém só os campos que as versões instaladas conhecem. |
| `latest-gui.json` | Mesmo formato, para a interface gráfica (usado pelo instalador). |
| `sbom.cdx.json` | Lista de componentes (CycloneDX 1.5): pacotes NuGet com hash e o PresentMon. |
| `winget/*.yaml`, `scoop/novais-boost.json` | Manifestos prontos para envio. |

Dois builds do mesmo commit geram os mesmos arquivos de apoio (o SBOM usa a data do commit, não a data atual).

## Quando cada pendência for resolvida

1. **P-05 (certificado):** cadastre os segredos `SIGNING_PFX_BASE64` (PFX em Base64) e `SIGNING_PFX_PASSWORD` no repositório. Nunca coloque o PFX no repositório (`*.pfx` está no `.gitignore`). Para Azure Trusted Signing, use `-TrustedSigningMetadata` e `-TrustedSigningDlib` no `build.ps1`.
2. **P-06/P-11 (hospedagem, domínio, e-mail):** se as releases ficarem fora do GitHub, passe `-DownloadBaseUrl` ao `release-assets.ps1` e aponte `updates.manifestUrl` para o novo endereço. Preencha o e-mail de suporte em `docs/PRIVACIDADE.md`.
3. **P-04 (licença):** troque `-License Proprietary` pelo identificador SPDX escolhido e registre a decisão em `docs/DECISOES.md`.
4. **Primeira release:** crie a tag `vX.Y.Z`. O workflow monta tudo e cria a release como rascunho; revise e publique.
5. **WDSI (F31.7):** envie o exe assinado em <https://www.microsoft.com/wdsi/filesubmission> a cada release, como software desenvolvedor, e guarde o número do envio. Envie também uma vez ao VirusTotal; depois o `reputation.ps1` passa a conferir a contagem.
6. **winget (F31.8):** valide os arquivos de `winget/` com `winget validate --manifest winget`, teste com `winget install --manifest winget` numa VM e abra o PR em `microsoft/winget-pkgs` (por exemplo com `wingetcreate submit`). Para o Scoop, publique `scoop/novais-boost.json` num bucket.
