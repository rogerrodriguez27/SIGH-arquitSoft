using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigh.Reportes.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reportes");

            migrationBuilder.CreateTable(
                name: "revisiones_alerta",
                schema: "reportes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    alerta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    comentario = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    registrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revisiones_alerta", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_revisiones_alerta_fecha",
                schema: "reportes",
                table: "revisiones_alerta",
                columns: new[] { "alerta_id", "registrada_en" });

            // Cada cambio de estado es una revisión nueva (spec 007, FR-006).
            migrationBuilder.Sql("""
                CREATE FUNCTION reportes.bloquear_modificacion() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Los registros de %.% no se modifican ni se eliminan (%)',
                        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP USING ERRCODE = 'insufficient_privilege';
                END;
                $$;

                CREATE TRIGGER bloquear_modificacion BEFORE UPDATE OR DELETE OR TRUNCATE ON reportes.revisiones_alerta
                    FOR EACH STATEMENT EXECUTE FUNCTION reportes.bloquear_modificacion();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS reportes.bloquear_modificacion() CASCADE;");

            migrationBuilder.DropTable(
                name: "revisiones_alerta",
                schema: "reportes");
        }
    }
}
