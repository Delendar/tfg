using Microsoft.EntityFrameworkCore;
using Tfg.Application.Common.Interfaces;
using Tfg.Domain.Catalog;
using Tfg.Domain.Layouts;
using Tfg.Domain.PointsOfSale;
using Tfg.Domain.Pricing;
using Tfg.Domain.Sessions;
using Tfg.Domain.ShoppingLists;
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

    /// <summary>Tabla <c>sessions</c>: las familias de sesión abiertas (RN-20.3).</summary>
    public DbSet<Session> Sessions => Set<Session>();

    /// <summary>Tabla <c>refresh_tokens</c>: los eslabones de la rotación (RN-20.4).</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>Tabla <c>catalog_items</c>: los conceptos del catálogo.</summary>
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();

    /// <summary>Tabla <c>catalog_terms</c>: los términos que ve el usuario.</summary>
    public DbSet<CatalogTerm> CatalogTerms => Set<CatalogTerm>();

    /// <summary>Tabla <c>catalog_term_synonyms</c>: variantes de escritura.</summary>
    public DbSet<CatalogTermSynonym> CatalogTermSynonyms => Set<CatalogTermSynonym>();

    /// <summary>Tabla <c>product_attributes</c>: el vocabulario de atributos.</summary>
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();

    /// <summary>Tabla <c>sites</c>: puntos de venta con catálogo en línea.</summary>
    public DbSet<Site> Sites => Set<Site>();

    /// <summary>Tabla <c>user_sites</c>: suscripciones de usuario a sitios.</summary>
    public DbSet<UserSite> UserSites => Set<UserSite>();

    /// <summary>Tabla <c>site_products</c>: las ofertas de cada sitio.</summary>
    public DbSet<SiteProduct> SiteProducts => Set<SiteProduct>();

    /// <summary>Tabla <c>prices</c>: histórico append-only de precios.</summary>
    public DbSet<Price> Prices => Set<Price>();

    /// <summary>Tabla <c>shopping_lists</c>: las listas de la compra.</summary>
    public DbSet<ShoppingList> ShoppingLists => Set<ShoppingList>();

    /// <summary>Tabla <c>shopping_list_items</c>: los ítems de cada lista.</summary>
    public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();

    /// <summary>Tabla <c>layouts</c>: los planos de distribución.</summary>
    public DbSet<Layout> Layouts => Set<Layout>();

    /// <summary>Tabla <c>user_layouts</c>: los planos de [Tu Biblioteca].</summary>
    public DbSet<UserLayout> UserLayouts => Set<UserLayout>();

    /// <summary>Tabla <c>pois</c>: los locales físicos con plano vinculable.</summary>
    public DbSet<Poi> Pois => Set<Poi>();

    /// <summary>Tabla <c>poi_layouts</c>: las vinculaciones plano-POI (RN-40.1).</summary>
    public DbSet<PoiLayout> PoiLayouts => Set<PoiLayout>();

    /// <summary>Tabla <c>upvotes</c>: los votos a una vinculación (RN-40.2).</summary>
    public DbSet<Upvote> Upvotes => Set<Upvote>();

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
