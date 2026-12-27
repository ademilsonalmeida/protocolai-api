# 0001. Regras legais versionadas por vigência

Data: 26/12/2026. Situação: aceita.

## Contexto

O Decreto 13.135/2026 passou a valer em 02/11/2026 no lugar do Decreto 11.034/2022. Mudaram os setores cobertos, a contagem do prazo do histórico, os canais gravados, e surgiu o limite de 48 horas para suspender a cobrança. Uma reclamação de outubro continua regida pelo decreto antigo.

## Decisão

Cada decreto é um valor imutável com início de vigência (`SacDecree`). O cálculo escolhe o decreto pela data, em São Paulo, do fato que inicia o prazo: registro, pedido de histórico ou contato. Os prazos são calculados a cada leitura e não ficam no banco. Toda resposta traz a base legal.

## Consequências

- Um novo decreto é uma nova entrada, sem alterar as existentes.
- Corrigir uma interpretação corrige todas as reclamações, sem migração de dados.
- A mesma reclamação pode citar dois decretos, se os fatos ocorreram em vigências diferentes.
- Não é possível filtrar prazos no SQL. A agenda carrega as reclamações não resolvidas do usuário, um volume pequeno por pessoa.

Fontes: [Decreto 11.034/2022](https://www.planalto.gov.br/ccivil_03/_ato2019-2022/2022/decreto/D11034.htm) e [Decreto 13.135/2026](https://www.planalto.gov.br/ccivil_03/_ato2023-2026/2026/decreto/D13135.htm).
