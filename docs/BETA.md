# Análise do beta NOVAIS boost

Gerado por `scripts/beta-analise.ps1`. Os resultados são agregados; nomes de PC, IDs de instalação, comentários e arquivos de origem não aparecem neste documento.

> Os arquivos em `beta/samples` são exemplos fictícios para validar o gerador; não são medições de testadores.

Execuções A/B válidas: **3** · linhas de ajustes analisadas: **6** · arquivos ignorados: **0**.

## Ajustes com mais falhas

| Ajuste | Falhas | PCs distintos |
|---|---:|---:|
| game-mode | 2 | 2 |

## Ajustes que mais estavam aplicados

| Ajuste | Execuções | PCs distintos |
|---|---:|---:|
| game-mode | 1 | 1 |

## Ganho observado por classe de hardware

GN-01 é a média descritiva das execuções A/B válidas da classe. O ganho do plano completo não é atribuído a um ajuste isolado.

| Classe (fator de forma · fabricante CPU · fabricante GPU) | Execuções | GN-01 médio |
|---|---:|---:|
| Desktop · AMD CPU · NVIDIA GPU | 2 | 0.6% |
| Notebook · Intel CPU · AMD GPU | 1 | 0.4% |

## Regras sinalizadas como possível falso positivo

Só entram aqui comentários que identificam a regra pelo ID e usam “falso positivo” ou “false positive”; o texto livre não é reproduzido.

| Regra | PCs distintos |
|---|---:|
| SY-08 | 1 |

## Falhas repetidas a acompanhar como BUG

Um ajuste recebe um `BUG-xx` neste relatório quando falha em duas ou mais instalações distintas. Isso não abre issue nem altera o plano ou o catálogo.

| Registro | Ajuste | PCs distintos | Falhas |
|---|---|---:|---:|
| BUG-32 | game-mode | 2 | 2 |

Arquivos válidos agregados: 3. Dados insuficientes e classes pequenas não são tratados como prova de ganho, e nenhum ajuste é promovido automaticamente.

