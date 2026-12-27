# Protocolaí API

API para o consumidor brasileiro guardar protocolos de atendimento, acompanhar os prazos do decreto do SAC e reunir as provas em um dossiê PDF.

## O problema

Quem reclama com uma operadora ou um banco acumula protocolos em papéis, prints e ligações. Quando precisa provar que reclamou, não acha o número, não sabe se o prazo venceu e descobre que a gravação já pode ter sido apagada. O Protocolaí registra cada contato, calcula o prazo com o artigo que o sustenta e entrega um documento com a linha do tempo.

## O que a API faz

- **Reclamações e contatos**, com `id` gerado pelo cliente: o app registra offline e reenvia sem duplicar.
- **Prazos legais** calculados pelo decreto vigente na data de cada fato: resposta, suspensão de cobrança, envio do histórico e guarda da gravação.
- **Provas** em PNG, JPEG, WebP, PDF, MP3, M4A ou OGG, com tipo verificado pelo conteúdo e SHA-256.
- **Dossiê em PDF** com fatos, prazos e provas. Não é petição nem orientação jurídica.
- **Leitura de print com IA**, opcional: sugere empresa, protocolo, data e canal. Exige consentimento e não salva nada.
- **Contas** com JWT de 15 minutos, refresh token rotativo e exclusão completa dos dados.

## Como executar

Requisitos: Docker, `openssl` e, para o teste de fluxo, `curl` e `jq`.

```bash
scripts/create-env.sh
docker compose up --build --detach
scripts/smoke-test.sh
```

O primeiro comando cria o `.env` com segredos aleatórios. O último percorre a API de ponta a ponta e grava `dossie.pdf`. A documentação interativa fica em <http://localhost:8080/scalar>.

Para encerrar e manter os dados:

```bash
docker compose down
```

### A partir do código

Requer o SDK do .NET 10.

```bash
docker compose up --detach database
set -a; . ./.env; set +a
export ConnectionStrings__Database="Host=localhost;Database=protocolai;Username=protocolai;Password=$POSTGRES_PASSWORD"
export Jwt__SigningKey="$JWT_SIGNING_KEY"
dotnet run --project src/Protocolai.Api
```

A API responde em <http://localhost:5187/scalar>.

### Leitura de prints

A chave vai na variável `ANTHROPIC_API_KEY` do `.env`, lida pelo contêiner. Sem ela, `POST /api/v1/extractions` responde 503 e o resto funciona. Cada leitura é cobrada na conta dona da chave. O modelo padrão é o Claude Opus 5.6, que exige retenção de dados de 30 dias pela Anthropic; `PrintExtraction__Model` troca o modelo.

## Testes

```bash
dotnet test
dotnet format --verify-no-changes
```

Os testes de unidade cobrem as regras de prazo e o domínio. Os de integração sobem a API sobre um PostgreSQL real com Testcontainers, por isso exigem o Docker ativo. A Anthropic é simulada no nível HTTP.

## Arquitetura

```text
Api ──────────► Application ──────────► Domain
                     ▲
Infrastructure ──────┘
```

| Projeto | Responsabilidade |
| --- | --- |
| `Protocolai.Domain` | Reclamação, prazos legais e usuários. Sem dependências externas. |
| `Protocolai.Application` | Casos de uso, validação e portas. |
| `Protocolai.Infrastructure` | EF Core com PostgreSQL, arquivos, PDF, tokens e Anthropic. |
| `Protocolai.Api` | HTTP, autenticação, limites de uso e composição. |

Decisões registradas:

- [Regras legais versionadas por vigência](docs/adr/0001-regras-legais-versionadas.md)
- [Casos de uso sem mediador e falhas como resultado](docs/adr/0002-casos-de-uso-sem-mediador.md)
- [Refresh token rotativo com detecção de reuso](docs/adr/0003-refresh-token-rotativo.md)
- [Identificador gerado pelo cliente](docs/adr/0004-identificador-gerado-pelo-cliente.md)
- [IA como sugestão, com consentimento](docs/adr/0005-ia-como-sugestao.md)

## Erros

Falhas seguem o ProblemDetails com um `code` estável, como `COMPLAINT_NOT_FOUND` ou `FILE_TOO_LARGE`. O app decide pelo `code`; o texto é para o usuário. Mudanças simultâneas na mesma reclamação, inclusive dois envios de prova em paralelo, podem responder 409 com `CONCURRENT_UPDATE`: basta repetir.

## Limitações conhecidas

- A interpretação dos decretos é do projeto e **não passou por revisão jurídica**.
- O calendário de dias úteis considera feriados nacionais, sem estaduais e municipais.
- A leitura de prints foi testada só contra um provedor simulado.
- As provas ficam em disco local, o que limita a API a uma instância. Trocar por armazenamento de objetos exige outro adaptador de `IEvidenceStorage`.
- Os arquivos não passam por antivírus.
- Não há confirmação de e-mail nem recuperação de senha.
- Atrás de um proxy, defina `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`; sem isso, o limite de tentativas de login conta todos os usuários como um só.

## Licença

Código sob a licença [MIT](LICENSE).

O PDF usa o QuestPDF sob a licença Community, que tem [condições de uso](https://www.questpdf.com/license/) próprias.
