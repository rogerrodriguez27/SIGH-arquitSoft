using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Aplicacion.Pacientes;

public sealed record PacienteDto(Guid Id, TipoDocumento TipoDocumento, string? NumeroDocumento, string Nombres,
    string ApellidoPaterno, string ApellidoMaterno, string NombreCompleto, Sexo Sexo, DateOnly? FechaNacimiento,
    string Distrito, string? Telefono, bool IdentidadVerificada, string NumeroHistoria, DateTimeOffset RegistradoEn)
{
    public static PacienteDto Desde(Paciente p) => new(p.Id, p.TipoDocumento, p.NumeroDocumento, p.Nombres, p.ApellidoPaterno,
        p.ApellidoMaterno, p.NombreCompleto, p.Sexo, p.FechaNacimiento, p.Distrito, p.Telefono, p.IdentidadVerificada,
        p.NumeroHistoria, p.RegistradoEn);
}
