# 0005. IA como sugestão, com consentimento

Data: 26/12/2026. Situação: aceita.

## Contexto

Digitar o protocolo de um print é o passo mais chato do registro. Um modelo com visão lê o print, mas pode errar, e a imagem contém dados pessoais enviados a terceiros.

## Decisão

- A leitura devolve uma sugestão e não grava nada. O usuário confirma pelo cadastro normal.
- A chamada exige `consent=true`.
- A resposta do modelo segue um JSON Schema. Campo duvidoso vem nulo, e data futura é descartada.
- O texto da imagem é tratado como dado. O modelo não tem ferramentas, então uma instrução escondida no print altera, no máximo, a sugestão exibida.
- Os logs registram o tipo da falha, sem imagem nem texto extraído.
- `IPrintExtractor` isola o fornecedor. Sem chave, só esse recurso fica indisponível.

## Consequências

- Há custo por leitura, contido por 10 chamadas por minuto por usuário. Não há teto diário.
- Se o modelo principal recusar uma imagem, a própria Anthropic tenta outro modelo na mesma chamada.
