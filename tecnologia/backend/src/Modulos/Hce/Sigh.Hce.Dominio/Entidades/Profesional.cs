namespace Sigh.Hce.Dominio.Entidades;

/// <summary>Quién actúa. El nombre es una copia al momento del registro, para leer la historia sin joins.</summary>
public sealed record Profesional(Guid Id, string Nombre);
