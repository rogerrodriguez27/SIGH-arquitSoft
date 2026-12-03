namespace Sigh.Hce.Dominio.Contratos;

/// <summary>
/// Puerto de auditoría de la HCE (RN-06). La bitácora pertenece a Administración. El acceso permitido se
/// registra en la misma transacción que la operación.
/// </summary>
public interface IBitacoraAuditoria
{
    Task RegistrarAccesoAsync(Guid usuarioId, string rol, string accion, Guid historiaId, string moduloOrigen = "Hce",
        CancellationToken ct = default);

    Task RegistrarIntentoDenegadoAsync(Guid usuarioId, string rol, string accion, Guid historiaId,
        CancellationToken ct = default);
}
