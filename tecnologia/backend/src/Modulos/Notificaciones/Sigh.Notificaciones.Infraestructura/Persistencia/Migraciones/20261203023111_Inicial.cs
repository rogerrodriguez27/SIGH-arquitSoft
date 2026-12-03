using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigh.Notificaciones.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "notificaciones");

            migrationBuilder.CreateTable(
                name: "notificaciones",
                schema: "notificaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    rol_destino = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    usuario_destino = table.Column<Guid>(type: "uuid", nullable: true),
                    enlace = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    creada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    push_procesada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificaciones", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "suscripciones",
                schema: "notificaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    endpoint = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    clave_p256dh = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    clave_auth = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    creada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suscripciones", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "lecturas",
                schema: "notificaciones",
                columns: table => new
                {
                    notificacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    leida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lecturas", x => new { x.notificacion_id, x.usuario_id });
                    table.ForeignKey(
                        name: "FK_lecturas_notificaciones_notificacion_id",
                        column: x => x.notificacion_id,
                        principalSchema: "notificaciones",
                        principalTable: "notificaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notificaciones_creada_en",
                schema: "notificaciones",
                table: "notificaciones",
                column: "creada_en");

            migrationBuilder.CreateIndex(
                name: "ix_notificaciones_pendientes",
                schema: "notificaciones",
                table: "notificaciones",
                column: "creada_en",
                filter: "push_procesada_en IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_suscripciones_usuario",
                schema: "notificaciones",
                table: "suscripciones",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_suscripciones_endpoint",
                schema: "notificaciones",
                table: "suscripciones",
                column: "endpoint",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lecturas",
                schema: "notificaciones");

            migrationBuilder.DropTable(
                name: "suscripciones",
                schema: "notificaciones");

            migrationBuilder.DropTable(
                name: "notificaciones",
                schema: "notificaciones");
        }
    }
}
