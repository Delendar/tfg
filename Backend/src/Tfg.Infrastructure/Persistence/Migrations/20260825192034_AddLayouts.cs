using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tfg.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "layouts",
                columns: table => new
                {
                    layout_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    owner_id = table.Column<int>(type: "integer", nullable: true),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "Plano sin título"),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    layout = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                    grid_cols = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)12),
                    grid_rows = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)12),
                    creation_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    update_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    forked_from_layout_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_layouts", x => x.layout_id);
                    table.CheckConstraint("ck_layouts_grid_cols_positive", "grid_cols > 0");
                    table.CheckConstraint("ck_layouts_grid_rows_positive", "grid_rows > 0");
                    table.ForeignKey(
                        name: "fk_layouts_layouts_forked_from_layout_id",
                        column: x => x.forked_from_layout_id,
                        principalTable: "layouts",
                        principalColumn: "layout_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_layouts_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "pois",
                columns: table => new
                {
                    poi_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    place_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    display_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    site_id = table.Column<int>(type: "integer", nullable: true),
                    latitude = table.Column<double>(type: "double precision", nullable: true),
                    longitude = table.Column<double>(type: "double precision", nullable: true),
                    full_address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    street_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    street_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    apartment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    city_locality = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    state_province = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    postal_code = table.Column<string>(type: "character(5)", fixedLength: true, maxLength: 5, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pois", x => x.poi_id);
                    table.CheckConstraint("ck_pois_coordinates_complete", "(latitude IS NULL) = (longitude IS NULL)");
                    table.CheckConstraint("ck_pois_latitude_range", "latitude IS NULL OR (latitude BETWEEN -90 AND 90)");
                    table.CheckConstraint("ck_pois_longitude_range", "longitude IS NULL OR (longitude BETWEEN -180 AND 180)");
                    table.CheckConstraint("ck_pois_place_id_or_address", "place_id IS NOT NULL OR full_address IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_pois_sites_site_id",
                        column: x => x.site_id,
                        principalTable: "sites",
                        principalColumn: "site_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "user_layouts",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    layout_id = table.Column<int>(type: "integer", nullable: false),
                    saved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_layouts", x => new { x.user_id, x.layout_id });
                    table.ForeignKey(
                        name: "fk_user_layouts_layouts_layout_id",
                        column: x => x.layout_id,
                        principalTable: "layouts",
                        principalColumn: "layout_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_layouts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "poi_layouts",
                columns: table => new
                {
                    poi_layout_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    layout_id = table.Column<int>(type: "integer", nullable: false),
                    poi_id = table.Column<int>(type: "integer", nullable: false),
                    num_upvotes = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    linked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_poi_layouts", x => x.poi_layout_id);
                    table.CheckConstraint("ck_poi_layouts_num_upvotes_non_negative", "num_upvotes >= 0");
                    table.ForeignKey(
                        name: "fk_poi_layouts_layouts_layout_id",
                        column: x => x.layout_id,
                        principalTable: "layouts",
                        principalColumn: "layout_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_poi_layouts_pois_poi_id",
                        column: x => x.poi_id,
                        principalTable: "pois",
                        principalColumn: "poi_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "upvotes",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    poi_layout_id = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_upvotes", x => new { x.user_id, x.poi_layout_id });
                    table.ForeignKey(
                        name: "fk_upvotes_poi_layouts_poi_layout_id",
                        column: x => x.poi_layout_id,
                        principalTable: "poi_layouts",
                        principalColumn: "poi_layout_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_upvotes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_layouts_creation_date_inactive",
                table: "layouts",
                column: "creation_date",
                filter: "NOT is_active");

            migrationBuilder.CreateIndex(
                name: "ix_layouts_forked_from_layout_id",
                table: "layouts",
                column: "forked_from_layout_id");

            migrationBuilder.CreateIndex(
                name: "ix_layouts_owner_id",
                table: "layouts",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_poi_layouts_layout_id_poi_id",
                table: "poi_layouts",
                columns: new[] { "layout_id", "poi_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_poi_layouts_poi_id_num_upvotes",
                table: "poi_layouts",
                columns: new[] { "poi_id", "num_upvotes" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_pois_place_id",
                table: "pois",
                column: "place_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pois_site_id",
                table: "pois",
                column: "site_id");

            migrationBuilder.CreateIndex(
                name: "ix_upvotes_poi_layout_id",
                table: "upvotes",
                column: "poi_layout_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_layouts_layout_id",
                table: "user_layouts",
                column: "layout_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "upvotes");

            migrationBuilder.DropTable(
                name: "user_layouts");

            migrationBuilder.DropTable(
                name: "poi_layouts");

            migrationBuilder.DropTable(
                name: "layouts");

            migrationBuilder.DropTable(
                name: "pois");
        }
    }
}
