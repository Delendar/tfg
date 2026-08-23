using Microsoft.EntityFrameworkCore;
using Tfg.Application.Common.Interfaces;
using Tfg.Domain.Catalog;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence;

/// <summary>
/// Contexto de EF Core sobre PostgreSQL. Implementa <see cref="IAppDbContext"/>,
/// que es la única vista que la capa de aplicación tiene de la persistencia.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IAppDbContext
{
    /// <inheritdoc />
    public DbSet<User> Users => Set<User>();

    /// <summary>Tabla <c>catalog_items</c>: los conceptos del catálogo.</summary>
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();

    /// <summary>Tabla <c>catalog_terms</c>: los términos que ve el usuario.</summary>
    public DbSet<CatalogTerm> CatalogTerms => Set<CatalogTerm>();

    /// <summary>Tabla <c>catalog_term_synonyms</c>: variantes de escritura.</summary>
    public DbSet<CatalogTermSynonym> CatalogTermSynonyms => Set<CatalogTermSynonym>();

    /// <summary>Tabla <c>product_attributes</c>: el vocabulario de atributos.</summary>
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Necesaria para el índice gin_trgm_ops del autocompletado. Sin esta
        // línea la migración no emite el CREATE EXTENSION y el CREATE INDEX
        // falla al aplicarse.
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Aplica todas las configuraciones de Persistence/Configurations/.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
