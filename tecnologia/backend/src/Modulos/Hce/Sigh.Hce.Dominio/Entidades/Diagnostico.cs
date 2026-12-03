namespace Sigh.Hce.Dominio.Entidades;

/// <summary>Código CIE-10 validado en el catálogo y su descripción vigente al firmar (FR-003).</summary>
public sealed record Diagnostico(string CodigoCie10, string Descripcion);
