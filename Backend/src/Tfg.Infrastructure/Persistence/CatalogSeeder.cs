using Microsoft.EntityFrameworkCore;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence;

/// <summary>
/// Carga el vocabulario de atributos y el catálogo normalizado inicial.
/// </summary>
/// <remarks>
/// Es idempotente: inserta solo lo que falta, comparando por la clave natural
/// (el nombre del concepto, la etiqueta del término). Puede ejecutarse en cada
/// arranque sin duplicar nada.
/// <para>
/// El catálogo definitivo se redacta a partir de nombres crudos reales, no de
/// memoria. Este conjunto inicial es el mínimo para verificar el esquema.
/// </para>
/// </remarks>
public static class CatalogSeeder
{
    /// <summary>Vocabulario de atributos. <c>true</c> significa restrictivo.</summary>
    private static readonly (string Key, bool IsRestrictive)[] Attributes =
    [
        ("lactosa", true),
        ("gluten", true),
        ("grasa", false),
        ("tratamiento", false),
    ];

    /// <summary>
    /// Catálogo inicial: concepto, y por cada término su etiqueta, sus atributos
    /// y sus variantes de escritura.
    /// </summary>
    private static readonly (string Concept, (string Label,
        (string Key, string Value)[] Attributes, string[] Synonyms)[] Terms)[] Catalog =
    [
        ("Leche",
        [
            ("Leche", [], ["leches"]),
            ("Leche entera", [("grasa", "entera")], []),
            ("Leche semidesnatada", [("grasa", "semidesnatada")], ["semidesnat."]),
            ("Leche desnatada", [("grasa", "desnatada")], ["desnat.", "0% m.g."]),
            ("Leche sin lactosa", [("lactosa", "sin")], ["s/lactosa", "sin lactosa"]),
        ]),
        ("Yogur",
        [
            ("Yogur", [], ["yogures", "yoghurt"]),
            ("Yogur natural", [], []),
            ("Yogur sin lactosa", [("lactosa", "sin")], ["yogur s/lactosa"]),
        ]),
        ("Pan",
        [
            ("Pan", [], ["panes"]),
            ("Pan sin gluten", [("gluten", "sin")], ["pan s/gluten"]),
        ]),
        ("Zanahoria", [("Zanahoria", [], ["zanahorias"])]),
    ];

    /// <summary>
    /// Inserta lo que falte del vocabulario y del catálogo. No modifica ni borra
    /// nada de lo que ya exista.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var existingKeys = await db.ProductAttributes
            .Select(a => a.AttributeKey)
            .ToListAsync(cancellationToken);

        foreach (var (key, isRestrictive) in Attributes)
        {
            if (!existingKeys.Contains(key))
            {
                db.ProductAttributes.Add(
                    new ProductAttribute { AttributeKey = key, IsRestrictive = isRestrictive });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        foreach (var (concept, terms) in Catalog)
        {
            var item = await db.CatalogItems
                .FirstOrDefaultAsync(i => i.Name == concept, cancellationToken);

            if (item is null)
            {
                item = new CatalogItem { Name = concept };
                db.CatalogItems.Add(item);
                await db.SaveChangesAsync(cancellationToken);
            }

            foreach (var (label, termAttributes, synonyms) in terms)
            {
                var term = await db.CatalogTerms
                    .FirstOrDefaultAsync(t => t.Label == label, cancellationToken);

                if (term is null)
                {
                    term = new CatalogTerm
                    {
                        ItemId = item.ItemId,
                        Label = label,
                        Attributes = termAttributes.ToDictionary(a => a.Key, a => a.Value),
                    };
                    db.CatalogTerms.Add(term);
                    await db.SaveChangesAsync(cancellationToken);
                }

                foreach (var synonym in synonyms)
                {
                    var hasSynonym = await db.CatalogTermSynonyms
                        .AnyAsync(s => s.Synonym == synonym, cancellationToken);

                    if (!hasSynonym)
                    {
                        db.CatalogTermSynonyms.Add(
                            new CatalogTermSynonym { Synonym = synonym, TermId = term.TermId });
                    }
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
