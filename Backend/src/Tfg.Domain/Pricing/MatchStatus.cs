namespace Tfg.Domain.Pricing;

/// <summary>
/// Estado del emparejamiento de una oferta con el catálogo normalizado.
/// </summary>
public enum MatchStatus : short
{
    /// <summary>Sin emparejar. El escaneo de precios la ignora.</summary>
    Pending = 0,

    /// <summary>Emparejada con un concepto del catálogo.</summary>
    Matched = 1,
}
