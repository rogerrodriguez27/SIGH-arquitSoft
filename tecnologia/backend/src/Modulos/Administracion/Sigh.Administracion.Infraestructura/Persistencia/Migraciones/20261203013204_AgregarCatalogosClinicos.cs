using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigh.Administracion.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarCatalogosClinicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "catalogo_elementos",
                schema: "administracion",
                columns: table => new
                {
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    presentacion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    concentracion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    unidad = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    valores_referencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    texto_busqueda = table.Column<string>(type: "character varying(230)", maxLength: 230, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalogo_elementos", x => new { x.tipo, x.codigo });
                    table.CheckConstraint("ck_catalogo_elementos_tipo", "tipo IN ('Cie10','Medicamento','Examen')");
                });

            migrationBuilder.InsertData(
                schema: "administracion",
                table: "permisos",
                columns: new[] { "codigo", "descripcion" },
                values: new object[] { "catalogos.gestionar", "Gestionar los catálogos clínicos" });

            migrationBuilder.InsertData(
                schema: "administracion",
                table: "rol_permisos",
                columns: new[] { "permiso", "rol" },
                values: new object[] { "catalogos.gestionar", "Administrador" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalogo_elementos",
                schema: "administracion");

            migrationBuilder.DeleteData(
                schema: "administracion",
                table: "rol_permisos",
                keyColumns: new[] { "permiso", "rol" },
                keyValues: new object[] { "catalogos.gestionar", "Administrador" });

            migrationBuilder.DeleteData(
                schema: "administracion",
                table: "permisos",
                keyColumn: "codigo",
                keyValue: "catalogos.gestionar");
        }
    }
}
