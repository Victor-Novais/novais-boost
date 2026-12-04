# Ajustes de privacidade

A lista Ajustes individuais oferece 29 políticas adicionais com revisão, backup e reversão. O catálogo registra a opção
e o caminho oficial para cada ação. As políticas de app definem o padrão geral. Exceções por pacote podem prevalecer.
As opções de câmera e microfone podem afetar apps de transmissão e chamadas. As novas políticas exigem Windows Pro,
Education ou Enterprise. [Catálogo de equivalências](../data/privacy.json) · [Políticas App Privacy](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-privacy)

## Equivalências com O&O ShutUp10++

| Categoria do fornecedor | Opções equivalentes no NOVAIS boost | Escopo a conferir |
|---|---|---|
| Privacidade | Spotlight, sugestões de terceiros e personalização de anúncios | Opções de Configurações e notificações variam por build |
| Telemetria e comportamento | `privacy-telemetry`, `privacy-ads`, `telemetry-tasks` | Edição e políticas de diagnóstico aplicáveis |
| Privacidade de apps | 20 controles `privacy-app-*`, inclusive voz, câmera, microfone, localização e contatos | Permissões específicas por pacote, bibliotecas e dispositivos mais recentes |
| Cortana e personalização | Destaques da Pesquisa e opções de voz compatíveis | Opções de Cortana antiga dependem da versão em uso |
| Localização | `privacy-app-location` | Permissão de apps, com localização do sistema configurável pelo Windows |
| Pesquisa | `search-web-off`, `privacy-cloud-search`, `privacy-search-highlights` | Separação por tipos de conta depende do Windows |
| Sincronização do Windows | Área de transferência entre dispositivos e sincronização de dispositivos por apps | Opções da conta Microsoft ficam em Configurações |
| Segurança | Controles de segurança preservados | As opções listadas pelo fornecedor exigem revisão individual |
| Windows Update | Adiamento de drivers no catálogo existente | Atualização e acesso ao serviço continuam disponíveis |
| Edge Chromium | Feedback, recomendações e Startup Boost | Outras políticas variam com o canal e a versão do Edge |
| Edge legado | Orientação para aplicações em suporte | Versões antigas fora do alvo Windows 11 |
| Office e Microsoft 365 | Orientação pela Central de Confiabilidade do produto | Preferências de conta e instalação pertencem ao Office |
| Explorador | Política de sugestões de pesquisa do Explorer | Opções de arquivos de nuvem e integração com serviços |
| Tela de bloqueio | Spotlight e ativação de voz bloqueada | Preferências de imagem e widgets do modelo de Windows |
| Barra de tarefas | Widgets e destaques da Pesquisa | Recursos variam pela edição e pela build |
| Histórico e área de transferência | Atividade publicada/enviada, histórico de cópia, sincronização da área de transferência | Histórico anterior é preservado |
| Defender e SpyNet | Proteções mantidas | As ações do NOVAIS preservam a proteção do Windows |
| Copilot e IA | `recall-off` e opção existente de Copilot, conforme a build | Recursos de IA recém-lançados aguardam mapeamento oficial |
| Dispositivos móveis | `privacy-app-device-sync` e `privacy-app-trusted-devices` | Configuração do Vincular ao Celular por conta é feita no app |
| Diversos | Opções individuais documentadas em `data/privacy.json` | Configurações legadas ou não confirmadas ficam fora das políticas aplicáveis |
| Jogos | Game Mode e opções documentadas de captura já presentes | Mantém a Xbox Game Bar e o suporte ao escalonamento X3D |

O manual do fornecedor descreve famílias de controles e exemplos. A tabela indica o que é aplicável pelo NOVAIS e os
itens sem equivalência validada. [Manual do O&O](https://manuals.oo-software.com/ooshutup10/en/docs/features/overview/)
