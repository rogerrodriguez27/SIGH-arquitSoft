using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigh.Hce.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hce");

            migrationBuilder.CreateSequence(
                name: "numero_historia",
                schema: "hce");

            migrationBuilder.CreateTable(
                name: "historias_clinicas",
                schema: "hce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    paciente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    abierta_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historias_clinicas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "antecedentes",
                schema: "hce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    historia_clinica_id = table.Column<Guid>(type: "uuid", nullable: false),
                    autor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    autor_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    registrado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_antecedentes", x => x.id);
                    table.ForeignKey(
                        name: "FK_antecedentes_historias_clinicas_historia_clinica_id",
                        column: x => x.historia_clinica_id,
                        principalSchema: "hce",
                        principalTable: "historias_clinicas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "atenciones",
                schema: "hce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    historia_clinica_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medico_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    evolucion = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    tratamiento = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    registrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fecha_firma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_atenciones", x => x.id);
                    table.ForeignKey(
                        name: "FK_atenciones_historias_clinicas_historia_clinica_id",
                        column: x => x.historia_clinica_id,
                        principalSchema: "hce",
                        principalTable: "historias_clinicas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "atencion_diagnosticos",
                schema: "hce",
                columns: table => new
                {
                    codigo_cie10 = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    atencion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_atencion_diagnosticos", x => new { x.atencion_id, x.codigo_cie10 });
                    table.ForeignKey(
                        name: "FK_atencion_diagnosticos_atenciones_atencion_id",
                        column: x => x.atencion_id,
                        principalSchema: "hce",
                        principalTable: "atenciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "notas_correccion",
                schema: "hce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    atencion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    autor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    autor_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    texto = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    registrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notas_correccion", x => x.id);
                    table.ForeignKey(
                        name: "FK_notas_correccion_atenciones_atencion_id",
                        column: x => x.atencion_id,
                        principalSchema: "hce",
                        principalTable: "atenciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ordenes",
                schema: "hce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    historia_clinica_id = table.Column<Guid>(type: "uuid", nullable: false),
                    atencion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medico_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    emitida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atendida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    atendida_por = table.Column<Guid>(type: "uuid", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ordenes", x => x.id);
                    table.ForeignKey(
                        name: "FK_ordenes_atenciones_atencion_id",
                        column: x => x.atencion_id,
                        principalSchema: "hce",
                        principalTable: "atenciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ordenes_historias_clinicas_historia_clinica_id",
                        column: x => x.historia_clinica_id,
                        principalSchema: "hce",
                        principalTable: "historias_clinicas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recetas",
                schema: "hce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    historia_clinica_id = table.Column<Guid>(type: "uuid", nullable: false),
                    atencion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medico_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medico_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    emitida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    dispensada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    dispensada_por = table.Column<Guid>(type: "uuid", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recetas", x => x.id);
                    table.ForeignKey(
                        name: "FK_recetas_atenciones_atencion_id",
                        column: x => x.atencion_id,
                        principalSchema: "hce",
                        principalTable: "atenciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recetas_historias_clinicas_historia_clinica_id",
                        column: x => x.historia_clinica_id,
                        principalSchema: "hce",
                        principalTable: "historias_clinicas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orden_examenes",
                schema: "hce",
                columns: table => new
                {
                    codigo_examen = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    orden_id = table.Column<Guid>(type: "uuid", nullable: false),
                    descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    unidad = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    valores_referencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orden_examenes", x => new { x.orden_id, x.codigo_examen });
                    table.ForeignKey(
                        name: "FK_orden_examenes_ordenes_orden_id",
                        column: x => x.orden_id,
                        principalSchema: "hce",
                        principalTable: "ordenes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "resultados",
                schema: "hce",
                columns: table => new
                {
                    codigo_examen = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    orden_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valor = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    observacion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resultados", x => new { x.orden_id, x.codigo_examen });
                    table.ForeignKey(
                        name: "FK_resultados_ordenes_orden_id",
                        column: x => x.orden_id,
                        principalSchema: "hce",
                        principalTable: "ordenes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "receta_items",
                schema: "hce",
                columns: table => new
                {
                    codigo_medicamento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    receta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    descripcion = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    dosis = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    frecuencia = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    duracion_dias = table.Column<int>(type: "integer", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_receta_items", x => new { x.receta_id, x.codigo_medicamento });
                    table.ForeignKey(
                        name: "FK_receta_items_recetas_receta_id",
                        column: x => x.receta_id,
                        principalSchema: "hce",
                        principalTable: "recetas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_antecedentes_historia_clinica_id",
                schema: "hce",
                table: "antecedentes",
                column: "historia_clinica_id");

            migrationBuilder.CreateIndex(
                name: "ix_atenciones_historia_fecha",
                schema: "hce",
                table: "atenciones",
                columns: new[] { "historia_clinica_id", "registrada_en" });

            migrationBuilder.CreateIndex(
                name: "ux_historias_clinicas_numero",
                schema: "hce",
                table: "historias_clinicas",
                column: "numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_historias_clinicas_paciente",
                schema: "hce",
                table: "historias_clinicas",
                column: "paciente_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notas_correccion_atencion_id",
                schema: "hce",
                table: "notas_correccion",
                column: "atencion_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_atencion_id",
                schema: "hce",
                table: "ordenes",
                column: "atencion_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_historia_clinica_id",
                schema: "hce",
                table: "ordenes",
                column: "historia_clinica_id");

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_estado_fecha",
                schema: "hce",
                table: "ordenes",
                columns: new[] { "estado", "emitida_en" });

            migrationBuilder.CreateIndex(
                name: "IX_recetas_atencion_id",
                schema: "hce",
                table: "recetas",
                column: "atencion_id");

            migrationBuilder.CreateIndex(
                name: "IX_recetas_historia_clinica_id",
                schema: "hce",
                table: "recetas",
                column: "historia_clinica_id");

            migrationBuilder.CreateIndex(
                name: "ix_recetas_estado_fecha",
                schema: "hce",
                table: "recetas",
                columns: new[] { "estado", "emitida_en" });

            // Inmutabilidad en la base (RN-04, ADR-008, spec 003 D2). Las recetas y las órdenes solo pasan una
            // vez de Pendiente a su estado final. No se usa REVOKE: las claves foráneas necesitan bloquear la fila padre.
            migrationBuilder.Sql("""
                CREATE FUNCTION hce.bloquear_modificacion() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'RN-04: los registros de %.% no se modifican ni se eliminan (%)',
                        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP USING ERRCODE = 'insufficient_privilege';
                END;
                $$;

                CREATE FUNCTION hce.permitir_solo_cierre() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE
                    cambiables text[] := ARRAY['estado', 'version', TG_ARGV[1], TG_ARGV[2]];
                BEGIN
                    IF OLD.estado <> 'Pendiente' OR NEW.estado <> TG_ARGV[0]
                        OR (to_jsonb(NEW) - cambiables) IS DISTINCT FROM (to_jsonb(OLD) - cambiables) THEN
                        RAISE EXCEPTION 'RN-04: %.% solo puede pasar una vez de Pendiente a %',
                            TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_ARGV[0] USING ERRCODE = 'insufficient_privilege';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                DO $$
                DECLARE
                    tabla text;
                BEGIN
                    FOREACH tabla IN ARRAY ARRAY['historias_clinicas', 'antecedentes', 'atenciones', 'atencion_diagnosticos',
                        'notas_correccion', 'receta_items', 'orden_examenes', 'resultados'] LOOP
                        EXECUTE format('CREATE TRIGGER bloquear_modificacion BEFORE UPDATE OR DELETE OR TRUNCATE ON hce.%I
                            FOR EACH STATEMENT EXECUTE FUNCTION hce.bloquear_modificacion()', tabla);
                    END LOOP;
                    FOREACH tabla IN ARRAY ARRAY['recetas', 'ordenes'] LOOP
                        EXECUTE format('CREATE TRIGGER bloquear_eliminacion BEFORE DELETE OR TRUNCATE ON hce.%I
                            FOR EACH STATEMENT EXECUTE FUNCTION hce.bloquear_modificacion()', tabla);
                    END LOOP;
                END;
                $$;

                CREATE TRIGGER permitir_solo_cierre BEFORE UPDATE ON hce.recetas
                    FOR EACH ROW EXECUTE FUNCTION hce.permitir_solo_cierre('Dispensada', 'dispensada_en', 'dispensada_por');
                CREATE TRIGGER permitir_solo_cierre BEFORE UPDATE ON hce.ordenes
                    FOR EACH ROW EXECUTE FUNCTION hce.permitir_solo_cierre('Atendida', 'atendida_en', 'atendida_por');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS hce.bloquear_modificacion() CASCADE;
                DROP FUNCTION IF EXISTS hce.permitir_solo_cierre() CASCADE;
                """);

            migrationBuilder.DropTable(
                name: "antecedentes",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "atencion_diagnosticos",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "notas_correccion",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "orden_examenes",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "receta_items",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "resultados",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "recetas",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "ordenes",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "atenciones",
                schema: "hce");

            migrationBuilder.DropTable(
                name: "historias_clinicas",
                schema: "hce");

            migrationBuilder.DropSequence(
                name: "numero_historia",
                schema: "hce");
        }
    }
}
