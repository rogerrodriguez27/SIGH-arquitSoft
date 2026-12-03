using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigh.Farmacia.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "farmacia");

            migrationBuilder.CreateTable(
                name: "dispensaciones",
                schema: "farmacia",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    receta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    farmaceutico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    registrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dispensaciones", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "medicamentos",
                schema: "farmacia",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    stock_minimo = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medicamentos", x => x.codigo);
                });

            migrationBuilder.CreateTable(
                name: "lotes",
                schema: "farmacia",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_medicamento = table.Column<string>(type: "character varying(20)", nullable: false),
                    numero = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    vencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    recibido = table.Column<int>(type: "integer", nullable: false),
                    disponible = table.Column<int>(type: "integer", nullable: false),
                    recibido_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    recibido_por = table.Column<Guid>(type: "uuid", nullable: false),
                    avisado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lotes", x => x.id);
                    table.CheckConstraint("ck_lotes_disponible", "disponible >= 0 AND disponible <= recibido");
                    table.ForeignKey(
                        name: "FK_lotes_medicamentos_codigo_medicamento",
                        column: x => x.codigo_medicamento,
                        principalSchema: "farmacia",
                        principalTable: "medicamentos",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dispensacion_salidas",
                schema: "farmacia",
                columns: table => new
                {
                    lote_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispensacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_medicamento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dispensacion_salidas", x => new { x.dispensacion_id, x.lote_id });
                    table.ForeignKey(
                        name: "FK_dispensacion_salidas_dispensaciones_dispensacion_id",
                        column: x => x.dispensacion_id,
                        principalSchema: "farmacia",
                        principalTable: "dispensaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_dispensacion_salidas_lotes_lote_id",
                        column: x => x.lote_id,
                        principalSchema: "farmacia",
                        principalTable: "lotes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dispensacion_salidas_lote_id",
                schema: "farmacia",
                table: "dispensacion_salidas",
                column: "lote_id");

            migrationBuilder.CreateIndex(
                name: "ux_dispensaciones_receta",
                schema: "farmacia",
                table: "dispensaciones",
                column: "receta_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lotes_medicamento_vencimiento",
                schema: "farmacia",
                table: "lotes",
                columns: new[] { "codigo_medicamento", "vencimiento" });

            // Las dispensaciones no se modifican ni se eliminan: son el sustento de cada salida de stock.
            migrationBuilder.Sql("""
                CREATE FUNCTION farmacia.bloquear_modificacion() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Los registros de %.% no se modifican ni se eliminan (%)',
                        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP USING ERRCODE = 'insufficient_privilege';
                END;
                $$;

                CREATE TRIGGER bloquear_modificacion BEFORE UPDATE OR DELETE OR TRUNCATE ON farmacia.dispensaciones
                    FOR EACH STATEMENT EXECUTE FUNCTION farmacia.bloquear_modificacion();
                CREATE TRIGGER bloquear_modificacion BEFORE UPDATE OR DELETE OR TRUNCATE ON farmacia.dispensacion_salidas
                    FOR EACH STATEMENT EXECUTE FUNCTION farmacia.bloquear_modificacion();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS farmacia.bloquear_modificacion() CASCADE;");

            migrationBuilder.DropTable(
                name: "dispensacion_salidas",
                schema: "farmacia");

            migrationBuilder.DropTable(
                name: "dispensaciones",
                schema: "farmacia");

            migrationBuilder.DropTable(
                name: "lotes",
                schema: "farmacia");

            migrationBuilder.DropTable(
                name: "medicamentos",
                schema: "farmacia");
        }
    }
}
