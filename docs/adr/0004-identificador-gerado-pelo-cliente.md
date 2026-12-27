# 0004. Identificador gerado pelo cliente

Data: 26/12/2026. Situação: aceita.

## Contexto

O consumidor registra o protocolo durante a ligação, às vezes sem rede. O app reenvia quando a conexão volta e pode não saber se a primeira tentativa chegou.

## Decisão

A criação de reclamação e de contato aceita um `id` opcional. Se ele já existe e pertence ao usuário, a API devolve 200 com o registro existente. Se pertence a outra pessoa, devolve 409, sem revelar dados.

## Consequências

- Reenviar é seguro, inclusive em paralelo; a chave primária resolve a disputa.
- O reenvio não altera o registro. Mudanças usam `PUT`.
- O 409 confirma que um UUID existe, o que não ajuda a acessá-lo.
