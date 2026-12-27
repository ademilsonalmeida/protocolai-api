# 0002. Casos de uso sem mediador e falhas como resultado

Data: 26/12/2026. Situação: aceita.

## Contexto

Projetos .NET em camadas costumam usar um mediador entre controllers e casos de uso, e exceções para recusar uma operação. Aqui há um único ponto de entrada, HTTP, e as recusas são parte normal do fluxo.

## Decisão

O controller chama o caso de uso por injeção direta. Validação de formato roda em um filtro do ASP.NET Core. Domínio e aplicação devolvem `Result`, e a API traduz `Error` para ProblemDetails em um só lugar. Exceções ficam para falhas inesperadas.

## Consequências

- "Ir para a definição" leva do endpoint ao código executado, sem indireção nem dependência extra.
- A assinatura mostra que a operação pode falhar.
- Um segundo ponto de entrada, como uma fila, teria de chamar os validadores por conta própria.
