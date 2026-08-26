namespace Tfg.Domain.Common;

/// <summary>
/// Naturaleza de un incumplimiento de regla de negocio, expresada en vocabulario de
/// dominio y no de HTTP. La frontera de la API la traduce a un código de estado (EC-50.1).
/// </summary>
/// <remarks>
/// Es un enumerado cerrado a propósito: la tabla de traducción a códigos de estado queda
/// acotada por sus valores y no crece al añadir reglas de negocio nuevas.
/// </remarks>
public enum DomainErrorKind
{
    /// <summary>Un dato de entrada no cumple su regla de formato o de presencia.</summary>
    Validation,

    /// <summary>Credenciales ausentes, inválidas o caducadas.</summary>
    Unauthenticated,

    /// <summary>Identificado, pero el recurso no le pertenece.</summary>
    Forbidden,

    /// <summary>El recurso referenciado no existe.</summary>
    NotFound,

    /// <summary>Choca con un dato ya presente: unicidad o estado incompatible.</summary>
    Conflict,
}
