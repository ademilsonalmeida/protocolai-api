# Contexto da aplicação

## Propósito

O Protocolaí ajuda o consumidor brasileiro a provar que reclamou e a saber quando a empresa descumpriu o prazo. Esta API guarda os registros e calcula os prazos para os aplicativos clientes.

## Domínio

Atendimento ao consumidor (SAC) sob os Decretos 11.034/2022 e 13.135/2026.

| Termo | Significado |
| --- | --- |
| Reclamação (`Complaint`) | Demanda registrada em uma empresa. Raiz do agregado. |
| Contato (`Contact`) | Um atendimento, com canal, data e protocolo. |
| Prova (`Evidence`) | Arquivo anexado, identificado por SHA-256. |
| Prazo (`LegalDeadline`) | Limite calculado, com a base legal que o sustenta. |

## Responsabilidades

- Manter contas, reclamações, contatos e provas, isolados por usuário.
- Calcular prazos conforme o decreto vigente na data de cada fato.
- Gerar o dossiê factual em PDF.
- Sugerir os dados de um atendimento a partir de um print.

## Limites

- Não redige petições nem orienta juridicamente.
- Não contata empresas, órgãos de defesa ou o Judiciário.
- Não envia notificações: `GET /api/v1/deadlines` alimenta os lembretes do cliente.
- Não verifica se as informações do usuário são verdadeiras.

## Fluxos principais

1. **Registro:** o cliente envia a reclamação com `id` próprio; a API grava uma vez e devolve os prazos calculados.
2. **Prova:** o arquivo tem tipo e tamanho verificados, recebe um SHA-256 e vai para o armazenamento; os metadados vão para o banco. Se o banco recusar, o arquivo é apagado.
3. **Agenda:** os prazos vencidos ou próximos das reclamações não resolvidas voltam em ordem de vencimento.
4. **Dossiê:** fatos, prazos e provas viram um PDF gerado sob demanda, sem cópia guardada.
5. **Leitura de print:** com consentimento, a imagem vai à Anthropic e volta como sugestão. Nada é salvo.

## Arquitetura e tecnologia

.NET 10 em quatro projetos (`Domain`, `Application`, `Infrastructure`, `Api`), PostgreSQL com EF Core e provas em disco. Edições simultâneas da mesma reclamação são detectadas pela coluna `xmin` e respondem `CONCURRENT_UPDATE`.

## Configuração

| Seção | Efeito |
| --- | --- |
| `ConnectionStrings:Database` | Conexão com o PostgreSQL. |
| `Jwt:SigningKey` | Chave de assinatura. A API não inicia com menos de 32 bytes. |
| `Database:ApplyMigrationsOnStartup` | Aplica migrations ao iniciar. |
| `EvidenceStorage:RootPath` | Pasta das provas. |
| `PrintExtraction` | Chave e modelo da Anthropic. Sem chave, a leitura fica indisponível. |
| `RateLimits` | Limites por minuto de autenticação e de leitura de prints. |
| `Cors:AllowedOrigins` | Origens web aceitas. |
| `OpenApi:Enabled` | Expõe o contrato e a documentação interativa. |

## Sistemas externos

- **Anthropic (saída, HTTPS):** recebe a imagem do print e devolve campos em JSON. É o único destino externo de dados do usuário.

## Fontes de referência

Em ordem de precedência: código e testes, configuração, [decisões de arquitetura](docs/adr) e [README](README.md).
