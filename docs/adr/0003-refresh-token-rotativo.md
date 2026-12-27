# 0003. Refresh token rotativo com detecção de reuso

Data: 26/12/2026. Situação: aceita.

## Contexto

O app móvel precisa manter a sessão por semanas. Um token longo que vaze daria acesso pelo mesmo período.

## Decisão

O token de acesso dura 15 minutos. O refresh token dura 30 dias, é opaco, vale para um único uso e só o seu SHA-256 vai para o banco. Cada renovação emite outro da mesma família. Apresentar um token já usado revoga a família inteira.

## Consequências

- Se um token for roubado, a sessão cai quando a segunda das duas partes tentar renovar com ele.
- O cliente deve serializar a renovação: duas chamadas com o mesmo token podem encerrar a sessão.
- Um token de acesso já emitido vale até expirar, mesmo após o logout.
