namespace Protocolai.Domain.Complaints;

public enum CompanySector
{
    /// <summary>Serviço regulado pelo Poder Executivo federal: telecom, energia, planos de saúde, aviação.</summary>
    FederallyRegulated,

    /// <summary>Serviço financeiro ou de pagamento por meio digital, supervisionado pelo Banco Central.</summary>
    DigitalFinancialService,

    /// <summary>Demais empresas, às quais o decreto do SAC não se aplica.</summary>
    Other,
}

public enum ComplaintCategory
{
    General,
    UndueCharge,
    UnsolicitedService,
    Cancellation,
}

public enum ComplaintStatus
{
    Open,
    Answered,
    Resolved,
}

public enum ContactChannel
{
    Phone,
    Chat,
    Messaging,
    Email,
    InPerson,
}