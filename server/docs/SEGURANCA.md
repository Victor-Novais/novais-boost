# Segurança do NOVAIS Server

Atualizado em 16/12/2026. Escopo: API beta, painel administrativo, imagens, scripts de operação e dados de teste. A implantação
real, DNS, Access, certificados e credenciais externas continuam sob controle do operador e não foram configurados nesta fase.

## Referência e método

O checklist usa o OWASP Application Security Verification Standard **5.0.0 estável**, nível 1, publicado em 30/05/2026.
Foram conferidos os 70 requisitos de nível 1 do CSV oficial: [release e arquivos do ASVS 5.0.0](https://github.com/OWASP/ASVS/releases/tag/v5.0.0_release).
Cada ID abaixo aponta para um teste executável ou declara por que o requisito não se aplica/qual desvio permanece. A lista
é revisada junto com mudanças no fluxo de autenticação, ingestão, armazenamento ou implantação.

Estados: **Teste** indica cobertura automatizada ou verificação na CI; **Justificado** indica requisito fora do uso do produto,
com a razão e eventual controle compensatório. Justificativa não significa que um controle não implementado foi testado.

## Ameaças e controles

| Ameaça | Controle | Evidência |
|---|---|---|
| Código beta extraído do executável ou reutilizado | Token aleatório por instalação, hash no banco, rotação, revogação, limites e detecção de abuso | `InstallationRegistrationTests`, `PostgresIngestionTests`, `AlertEvaluatorTests` |
| Relatório forjado para outra instalação | Bearer obrigatório, vinculação entre token, `installationId` e `pcName`, validação no servidor | `ApiRequestGuardTests`, `ReportIngestionTests`, `PostgresIngestionTests` |
| Força bruta no painel | Argon2id, TOTP, 5 falhas/15 min, atraso informado, Access ou tailnet antes do painel | `AdminAuthEndpointTests`, `InMemoryRequestRateLimiterTests` |
| CSRF, XSS ou execução de conteúdo enviado | Cookie `__Host-` seguro, SameSite Strict, CSRF, CSP sem `unsafe-inline`, React renderiza texto | `AdminAuthEndpointTests`, Playwright de segurança e CSP |
| Banco exposto à internet | Banco sem porta publicada, rede Compose interna e API única na rede backend | `docker compose config`, teste de rede da CI |
| Painel publicado sem controle externo | Sessão exigida pela API; Caddy separa os hosts e nega rotas administrativas na origem da API | `AdminAuthEndpointTests`, `caddy-host-routing.sh` |
| Credenciais commitadas ou imagem vulnerável | `.env` ignorado, Gitleaks, pnpm audit, auditoria NuGet e Trivy nas três imagens | workflow `server.yml` |
| Perda ou alteração de backup | Arquivo `age` cifrado, retenção local/remota limitada a 30, restore com confirmação e backup prévio | `restore-test.ps1` na CI |
| Dados pessoais gravados ou expostos | Redação no app/API, retenção, exclusão autenticada; IP só participa do rate limit em memória | `PostgresIngestionTests`, `InstallationDeletionTests`, `privacy-db-scan.tests.ps1` após o E2E |

## Imagem web e declaração VEX

A imagem do painel compila Caddy v2.11.9 com Go 1.27.5, `golang.org/x/net` v0.64.0 e `github.com/klauspost/compress` v1.20.2;
o runtime `scratch` contém somente o binário, o Caddyfile, os assets, os certificados raiz e a licença upstream. A CI continua
falhando para achados HIGH/CRITICAL nas imagens e aplica `server/deploy/caddy.vex.json` pelo arquivo `trivy.yaml`.

A declaração única informa que `CVE-2026-116587` não é alcançável na imagem web: o Caddyfile executado só abre HTTP nas portas
8080 e 8081, não configura site TLS, PKI ou emissor ACME e o Compose não publica o serviço no host. Assim, o parser RSA JWK de `go-jose/v3`
não recebe entrada por nenhuma rota configurada. A VEX aponta somente ao PURL exato `go-jose/v3@v3.0.5` e a CI usa essa declaração
somente no scan da imagem web. `caddy-runtime-policy.tests.ps1` valida a configuração e limita a declaração ao pacote. Se a
configuração passar a ativar site TLS/PKI/ACME ou expuser o admin de Caddy, esse VEX fica
inválido e a CI volta a tratar o achado como bloqueador até nova avaliação.

## OWASP ASVS 5.0.0 — nível 1

| ID | Controle resumido | Estado e evidência |
|---|---|---|
| V1.2.1 | Codificar saída conforme o contexto HTML/HTTP | Teste — React escapa conteúdo por padrão; Playwright verifica texto de relatório e ausência de execução. |
| V1.2.2 | Codificar URLs e permitir apenas protocolos seguros | Teste — `WebhookEndpointParserTests` aceita somente HTTPS e hosts Discord/Telegram previstos. |
| V1.2.3 | Evitar injeção ao gerar JavaScript/JSON dinâmico | Teste — serializadores JSON da plataforma; nenhum relatório é concatenado em código executável; Playwright cobre conteúdo de relatório malicioso. |
| V1.2.4 | Usar consultas parametrizadas para dados não confiáveis | Teste — EF Core/Npgsql e filtros parametrizados; integração PostgreSQL cobre ingestão e consultas. |
| V1.2.5 | Evitar injeção de comandos do sistema operacional | Justificado — a API não inicia processos nem converte dados recebidos em comandos; scripts locais usam argumentos explícitos e validação. |
| V1.3.1 | Sanitizar HTML recebido de editor rico | Justificado — não há editor WYSIWYG nem endpoint de HTML; conteúdo de relatório é tratado como texto/JSON. |
| V1.3.2 | Evitar `eval` e execução dinâmica de código | Teste — scanner de segurança verifica fontes do painel; React/Vite não executam conteúdo do relatório. |
| V1.5.1 | Desativar entidades externas em parser XML | Justificado — a API recebe JSON e não possui endpoint nem parser XML para entrada externa. |
| V2.1.1 | Documentar a validação de entradas | Teste — contratos e limites estão em `server/docs/API.md`; `RunReportValidatorTests`, `ContractVersionTests` e testes de endpoints. |
| V2.2.1 | Validar valores, padrões e limites no servidor | Teste — validadores de contrato, identificador, código beta, webhook e tamanho de corpo; testes unitários e PostgreSQL. |
| V2.2.2 | Fazer validação na camada confiável do servidor | Teste — `ApiRequestGuardMiddleware` e endpoints validam independentemente do painel; `ApiRequestGuardTests`. |
| V2.3.1 | Exigir sequência correta no fluxo de negócio | Teste — senha cria desafio, TOTP consome desafio uma vez e só então emite sessão; `AdminAuthEndpointTests`. |
| V3.2.1 | Impedir interpretação de conteúdo em contexto errado | Teste — CSP, `nosniff`, nenhum upload executável e Playwright valida os cabeçalhos entregues pelo Caddy. |
| V3.2.2 | Renderizar conteúdo destinado a texto como texto | Teste — componentes React não usam `dangerouslySetInnerHTML`; Playwright envia marcação inerte e verifica que não executa. |
| V3.3.1 | Marcar cookies de sessão como Secure | Teste — cookie `__Host-novais_admin` tem Secure, HttpOnly, Path=/ e SameSite=Strict; `AdminAuthEndpointTests`. |
| V3.4.1 | Enviar HSTS com idade de pelo menos um ano | Teste — Caddy inclui HSTS em todas as respostas; Playwright confere `max-age=31536000` no host do painel. A borda real depende de P-14. |
| V3.4.2 | Restringir CORS a origens confiáveis | Teste — API e painel são same-origin e não habilitam CORS; teste de segurança verifica ausência de `Access-Control-Allow-Origin`. |
| V3.5.1 | Proteger ações sensíveis contra CSRF | Teste — cookie SameSite=Strict, token CSRF e cabeçalho não safelisted; login/Post/logout exercitados em `AdminAuthEndpointTests`. |
| V3.5.2 | Não depender de preflight CORS para autorização | Justificado — CORS não está habilitado; autenticação e CSRF são verificados no servidor. |
| V3.5.3 | Usar métodos HTTP não seguros para mutações | Teste — mutations usam POST/PUT/DELETE e passam por auth/CSRF; testes de endpoints e OpenAPI. |
| V4.1.1 | Definir Content-Type correto para cada resposta | Teste — JSON e `application/problem+json` verificados em `OpenApiContractTests`, `AdminAuthEndpointTests` e testes de ingestão. |
| V4.4.1 | Usar WSS para WebSocket | Justificado — o painel não possui endpoint WebSocket nem transporta dados por WebSocket. |
| V5.2.1 | Limitar tamanho de arquivos aceitos | Justificado — não há upload de arquivos; corpos JSON têm limite de bytes testado em `ApiRequestGuardTests`. |
| V5.2.2 | Conferir extensão e conteúdo de uploads | Justificado — a API não recebe arquivos nem arquivos compactados. |
| V5.3.1 | Impedir execução de arquivos enviados | Justificado — não há upload; Caddy serve somente assets compilados, em imagem read-only, sem código do servidor no webroot. |
| V5.3.2 | Evitar traversal e nomes de arquivo não confiáveis | Teste — restore aceita somente arquivo NOVAIS cifrado dentro do volume de backup; `restore-test.ps1` cobre confirmação e caminhos. |
| V6.1.1 | Documentar limites contra força bruta | Teste — seção “Autenticação” descreve rate limit/lockout; testes verificam 5 erros, janela de 15 min e Retry-After. |
| V6.2.1 | Exigir tamanho adequado para senha definida pelo usuário | Justificado — não existe cadastro nem senha escolhida pelo usuário; o CLI gera senha aleatória de 32 bytes (43 caracteres Base64URL). |
| V6.2.2 | Permitir troca de senha pelo usuário | Justificado — há uma única conta de operação, sem usuários finais; o responsável pode gerar uma senha nova por `admin reset-password`, que invalida sessões e desafios. |
| V6.2.3 | Exigir senha atual e nova na troca | Justificado — não há troca self-service; reset é uma ação offline do operador e gera novo segredo aleatório, sem aceitar senha fornecida. |
| V6.2.4 | Conferir senhas escolhidas contra lista de senhas comuns | Justificado — nenhuma senha é escolhida pelo usuário; CLI gera 256 bits aleatórios. |
| V6.2.5 | Não impor regras de composição a senhas escolhidas | Justificado — senha não é escolhida nem validada por composição; segredo gerado usa Base64URL aleatório. |
| V6.2.6 | Mascarar campos de senha | Teste — login usa `type=password`; Playwright de ponta a ponta confere o campo. |
| V6.2.7 | Permitir colar e usar gerenciadores de senha | Teste — formulário não bloqueia paste/autofill e anuncia `autocomplete=current-password`; Playwright valida os atributos. |
| V6.2.8 | Verificar senha sem normalização | Teste — Argon2id compara os bytes recebidos sem trim/case-fold; testes do hasher e autenticação. |
| V6.3.1 | Mitigar brute force e credential stuffing | Teste — cinco falhas bloqueiam por 15 min; integração valida lockout e resposta. |
| V6.3.2 | Não instalar conta default ativa | Teste — migrações não criam administrador; o CLI exige criação explícita e único operador. |
| V6.4.1 | Gerar senha inicial aleatória e encerrar seu uso inicial | Justificado — CLI cria segredo CSPRNG de 256 bits e o mostra uma vez; não há expiração automática após o primeiro login. Para a conta única do operador, TOTP, Access/tailnet, Argon2id, auditoria e `admin reset-password` são controles compensatórios; este desvio não é declarado conforme. |
| V6.4.2 | Não usar perguntas de segurança ou dicas de senha | Justificado — recuperação não usa perguntas; o responsável faz reset offline com o CLI e recadastra TOTP quando necessário. |
| V7.2.1 | Validar sessão no backend confiável | Teste — middleware valida hash e expiração da sessão no PostgreSQL para cada rota protegida; `AdminAuthEndpointTests`. |
| V7.2.2 | Gerar tokens de sessão dinâmicos, sem segredo estático | Teste — tokens são aleatórios por autenticação, guardados como hash e vinculados a sessão; `AdminAuthEndpointTests`. |
| V7.2.3 | Usar token de referência imprevisível com ≥128 bits | Teste — CSPRNG gera token opaco de 256 bits; teste verifica que valor bruto não é persistido. |
| V7.2.4 | Emitir token novo ao autenticar novamente | Teste — cada TOTP válido cria nova sessão/token; desafios são consumidos e resets de senha revogam sessões ativas. |
| V7.4.1 | Invalidar sessão no logout ou expiração | Teste — logout marca sessão revogada e token expira em 8 h; `AdminAuthEndpointTests`. |
| V7.4.2 | Encerrar sessões quando conta é desativada/removida | Justificado — não há desativação ou remoção self-service de administrador; reset de senha revoga todas as sessões existentes; remoção de conta permanece operação assistida no banco. |
| V8.1.1 | Documentar autorização por função e recurso | Teste — seção “Autorização” descreve painel administrativo e escopo por instalação; integração cobre token e sessão. |
| V8.2.1 | Restringir funções a usuários autorizados | Teste — middleware exige sessão administrativa; rotas de instalação exigem bearer próprio; `AdminAuthEndpointTests` e `ApiRequestGuardTests`. |
| V8.2.2 | Restringir acesso a dados específicos | Teste — ingestão, leitura e exclusão de instalação são vinculadas ao token; PostgreSQL verifica isolamento e exclusão. |
| V8.3.1 | Aplicar autorização no serviço confiável | Teste — endpoint/middleware no servidor impõe sessão e CSRF; não há autorização baseada só em JavaScript. |
| V9.1.1 | Validar assinatura/MAC de token autocontido | Justificado — não há JWT nem token autocontido; painel e instalações usam tokens opacos conferidos por hash no banco. |
| V9.1.2 | Restringir algoritmos de tokens autocontidos | Justificado — nenhum token autocontido ou algoritmo de validação de JWT é usado. |
| V9.1.3 | Fixar origem das chaves de tokens autocontidos | Justificado — não há cabeçalhos de token que escolham URL/chave; segredos são configuração privada. |
| V9.2.1 | Validar validade de tokens autocontidos | Justificado — tokens são referências opacas; expiração e revogação são verificadas no servidor. |
| V10.4.1 | Validar redirect URI por allowlist OAuth | Justificado — o servidor não implementa OAuth/OIDC nem redirects de autorização. |
| V10.4.2 | Consumir authorization code uma única vez | Justificado — não há fluxo OAuth nem authorization code; desafio TOTP tem consumo único testado. |
| V10.4.3 | Expirar authorization code em prazo curto | Justificado — não há authorization code OAuth; desafio TOTP dura cinco minutos. |
| V10.4.4 | Permitir somente grants OAuth necessários | Justificado — não há servidor OAuth nem grants. |
| V10.4.5 | Mitigar replay de refresh token | Justificado — não há refresh token; renovação exige novo login com senha e TOTP. |
| V11.3.1 | Não usar modo/padding criptográfico fraco | Teste — segredos de webhook/TOTP usam AES-GCM e backups usam `age`; testes de proteção e restore. |
| V11.3.2 | Usar cifradores aprovados como AES-GCM | Teste — AES-GCM cifra segredos em repouso, `age` cifra backups; testes verificam round-trip e rejeição de chave/tag inválido. |
| V11.4.1 | Usar funções hash aprovadas para criptografia | Justificado — senhas usam Argon2id e bearers/códigos usam SHA-256; TOTP usa HMAC-SHA1 por interoperabilidade com RFC 6238 e autenticadores comuns. Não há MD5 nem hash criptográfico próprio. |
| V12.1.1 | Preferir TLS 1.3 e manter somente versões recomendadas | Justificado — TLS termina na borda Cloudflare/Tailscale, que administra versões; configuração real depende de P-14. Não há listener público HTTP direto. |
| V12.2.1 | Usar TLS nas conexões HTTP externas | Teste — webhook só aceita HTTPS, não segue redirect e usa timeout; `WebhookEndpointParserTests`/`WebhookNotifierTests`. Túnel real depende de P-14. |
| V12.2.2 | Usar certificados TLS publicamente confiáveis | Justificado — Cloudflare ou Tailscale entrega certificados públicos; nenhum domínio real foi configurado antes de P-14. |
| V13.4.1 | Não publicar metadata de controle de versão | Teste — Dockerfiles copiam somente artefatos necessários; varredura da imagem de web confirma ausência de `.git`/`.svn`. |
| V14.2.1 | Não colocar credenciais ou dados sensíveis em URL | Teste — bearer/cookie ficam em header; código beta e senha ficam no corpo; testes de request e busca de query sensível no Playwright. |
| V14.3.1 | Limpar estado autenticado ao encerrar sessão | Teste — logout remove sessão do servidor e CSRF de `sessionStorage`; Playwright verifica retorno ao login após logout. |
| V15.1.1 | Definir prazos para corrigir dependências vulneráveis | Teste — política abaixo define prazos por severidade e auditoria mensal das dependências. |
| V15.2.1 | Não manter dependência fora do prazo de correção | Teste — `pnpm audit`, NuGet `--vulnerable` e Trivy falham na CI para HIGH/CRITICAL. |
| V15.3.1 | Retornar somente campos necessários | Teste — DTOs explícitos, redator e projeção; integração confirma que relatório bruto não expõe identificadores privados. |

## Autenticação e autorização

- Há um único tipo de conta: o operador do servidor. Não existe cadastro público nem papel configurável pelo usuário.
- O operador cria e reinicia a senha pelo CLI dentro da rede Compose. O CLI gera 32 bytes com CSPRNG, guarda somente hash Argon2id,
  registra a ação e, no reset, revoga sessões e desafios pendentes. A saída contém a senha nova uma única vez; ela não vai para logs.
- O painel exige senha e TOTP. Após cinco erros em 15 minutos, a conta fica bloqueada por 15 minutos. A borda Cloudflare Access
  ou a política da tailnet restringe a superfície do painel; isso é uma camada adicional, não substitui autenticação da API.
- Cookies de painel são `__Host-`, Secure, HttpOnly, SameSite=Strict e Path=/; endpoints mutáveis exigem CSRF. Não há CORS liberado.
- Sessões são tokens aleatórios opacos; PostgreSQL guarda apenas hash, criação, expiração e revogação. Logout invalida no servidor.
- Tokens beta são aleatórios e armazenados como hash. Cada endpoint valida o escopo da instalação no servidor.

## Cabeçalhos e borda

O Caddy aplica em cada host uma CSP sem `unsafe-inline` nem `unsafe-eval`: `default-src 'self'`, `base-uri 'self'`,
`object-src 'none'`, `frame-ancestors 'none'`, `form-action 'self'`, `script-src 'self'`, `style-src 'self'`, recursos de
imagem e fonte em `'self'` ou `data:`, e conexões somente para `'self'`. A política é adequada ao bundle estático: gráficos e
indicadores usam atributos SVG e classes CSS, sem estilos ou scripts inline. O spec Playwright no Compose isolado confere a CSP,
HSTS com `max-age=31536000`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `Permissions-Policy` restritiva
e `X-Frame-Options: DENY` na resposta do painel e da API; também tenta injetar script inline e verifica que não executa. O painel
usa API same-origin; não precisa de CORS. Cloudflare/Tailscale termina TLS público e encaminha ao Caddy em rede privada. O
listener Tailscale Funnel é somente para API beta. HSTS e certificado na borda real dependem da configuração operacional P-14.

## Componentes e resposta a vulnerabilidades

Dependências diretas e transitivas passam por `pnpm audit --audit-level high` e `dotnet list package --vulnerable
--include-transitive --format json`; o parser da solução também tem teste com achados críticos, altos e moderados. Trivy v0.77.0,
chamado pela action fixada no commit `ed142fd0673e97e23eac54620cfb913e5ce36c25`, examina as imagens API, web/Caddy e backup
com os tipos de vulnerabilidade de sistema operacional e bibliotecas. As três ferramentas falham em HIGH/CRITICAL e não há
allowlist nem `continue-on-error`. A equipe revisa alertas mensalmente e em cada atualização de imagem/base. Prazo máximo a partir da confirmação:

| Severidade | Ação |
|---|---|
| Crítica | Conter imediatamente; corrigir ou desativar a superfície em até 24 horas. |
| Alta | Corrigir em até 7 dias; até lá, restringir a superfície afetada e registrar a exceção. |
| Média | Corrigir em até 30 dias ou na próxima versão mensal, o que vier primeiro. |
| Baixa | Corrigir em até 90 dias e acompanhar a atualização do fornecedor. |

Uma exceção exige CVE/advisory, componente/versão, alcance, justificativa, compensação, responsável e data de expiração em
`docs/DECISOES.md`. HIGH/CRITICAL não têm supressão silenciosa na CI.

## Dados pessoais e retenção

O servidor guarda relatórios redigidos e projeções em PostgreSQL, com retenção padrão de 12 meses, configurável pelo operador;
backups cifrados têm retenção local/remota de 30 arquivos. O IP não é persistido e só é usado em memória no rate limit. A exclusão
autenticada pelo app remove os dados associados à instalação. Os dados incluem somente campos e evidências descritos em
`docs/PRIVACIDADE.md`; nenhum ambiente externo foi provisionado nesta fase.
