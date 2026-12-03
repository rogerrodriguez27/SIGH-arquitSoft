using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigh.Admision.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "admision");

            migrationBuilder.CreateTable(
                name: "pacientes",
                schema: "admision",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_documento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    numero_documento = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    nombres = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    apellido_paterno = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    apellido_materno = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    sexo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    fecha_nacimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    distrito = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    telefono = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    identidad_verificada = table.Column<bool>(type: "boolean", nullable: false),
                    numero_historia = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    historia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    registrado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    texto_busqueda = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pacientes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ingresos",
                schema: "admision",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    paciente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    historia_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    prioridad = table.Column<short>(type: "smallint", nullable: true),
                    registrado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    registrado_por = table.Column<Guid>(type: "uuid", nullable: false),
                    cerrado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cerrado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ingresos", x => x.id);
                    table.ForeignKey(
                        name: "FK_ingresos_pacientes_paciente_id",
                        column: x => x.paciente_id,
                        principalSchema: "admision",
                        principalTable: "pacientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "triajes",
                schema: "admision",
                columns: table => new
                {
                    ingreso_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enfermero_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enfermero_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    temperatura = table.Column<decimal>(type: "numeric(4,1)", precision: 4, scale: 1, nullable: true),
                    frecuencia_cardiaca = table.Column<int>(type: "integer", nullable: true),
                    frecuencia_respiratoria = table.Column<int>(type: "integer", nullable: true),
                    presion_sistolica = table.Column<int>(type: "integer", nullable: true),
                    presion_diastolica = table.Column<int>(type: "integer", nullable: true),
                    saturacion_oxigeno = table.Column<int>(type: "integer", nullable: true),
                    peso = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    talla = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    prioridad = table.Column<short>(type: "smallint", nullable: false),
                    registrado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_triajes", x => x.ingreso_id);
                    table.ForeignKey(
                        name: "FK_triajes_ingresos_ingreso_id",
                        column: x => x.ingreso_id,
                        principalSchema: "admision",
                        principalTable: "ingresos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_ingresos_cola",
                schema: "admision",
                table: "ingresos",
                columns: new[] { "estado", "prioridad", "registrado_en" });

            migrationBuilder.CreateIndex(
                name: "ux_ingresos_paciente_abierto",
                schema: "admision",
                table: "ingresos",
                column: "paciente_id",
                unique: true,
                filter: "estado IN ('PendienteTriaje', 'EnCola')");

            migrationBuilder.CreateIndex(
                name: "ux_pacientes_documento",
                schema: "admision",
                table: "pacientes",
                columns: new[] { "tipo_documento", "numero_documento" },
                unique: true);

            // El triaje no se modifica después de registrarse (spec 004, D5).
            migrationBuilder.Sql("""
                CREATE FUNCTION admision.bloquear_modificacion() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'Los registros de %.% no se modifican ni se eliminan (%)',
                        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP USING ERRCODE = 'insufficient_privilege';
                END;
                $$;

                CREATE TRIGGER bloquear_modificacion BEFORE UPDATE OR DELETE OR TRUNCATE ON admision.triajes
                    FOR EACH STATEMENT EXECUTE FUNCTION admision.bloquear_modificacion();
                CREATE TRIGGER bloquear_eliminacion BEFORE DELETE OR TRUNCATE ON admision.pacientes
                    FOR EACH STATEMENT EXECUTE FUNCTION admision.bloquear_modificacion();
                CREATE TRIGGER bloquear_eliminacion BEFORE DELETE OR TRUNCATE ON admision.ingresos
                    FOR EACH STATEMENT EXECUTE FUNCTION admision.bloquear_modificacion();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS admision.bloquear_modificacion() CASCADE;");

            migrationBuilder.DropTable(
                name: "triajes",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "ingresos",
                schema: "admision");

            migrationBuilder.DropTable(
                name: "pacientes",
                schema: "admision");
        }
    }
}
