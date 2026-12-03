import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router';
import { PRIORIDADES, TIPOS_INGRESO, atenderIngreso, listarCola, type Ingreso } from '../api/admision';
import { useSesion } from '../auth/ContextoSesion';
import { mensajeDe } from '../components/BuscadorCatalogo';

/** Cola por prioridad I a IV y orden de llegada (RF06). El médico toma al paciente y abre su historia. */
export function ColaAtencion() {
  const { tienePermiso } = useSesion();
  const navegar = useNavigate();
  const [lista, setLista] = useState<Ingreso[]>([]);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setLista(await listarCola());
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, []);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  const atender = async (i: Ingreso) => {
    try {
      navegar(`/pacientes/${(await atenderIngreso(i.id)).pacienteId}/historia`);
    } catch (e) {
      await cargar();
      setError(mensajeDe(e));
    }
  };

  return (
    <main className="contenido">
      <h1>Cola de atención</h1>
      {error && <p role="alert" className="error">{error}</p>}
      <button type="button" onClick={() => { setError(null); void cargar(); }}>Actualizar</button>
      <table>
        <thead><tr><th>Prioridad</th><th>Llegada</th><th>Historia</th><th>Paciente</th><th>Tipo</th><th>Acciones</th></tr></thead>
        <tbody>
          {lista.map((i) => (
            <tr key={i.id} className={`franja franja-${i.prioridad}`}>
              <td><span className={`prioridad prioridad-${i.prioridad}`}>{i.prioridad && PRIORIDADES[i.prioridad]}</span></td>
              <td>{new Date(i.registradoEn).toLocaleTimeString('es-PE', { timeStyle: 'short' })}</td>
              <td>{i.numeroHistoria}</td>
              <td>{i.paciente}</td>
              <td>{TIPOS_INGRESO[i.tipo]}</td>
              <td>{tienePermiso('hce.registrar_atencion') && <button type="button" onClick={() => atender(i)}>Atender</button>}</td>
            </tr>
          ))}
        </tbody>
      </table>
      {lista.length === 0 && <p className="vacio">No hay pacientes en la cola.</p>}
    </main>
  );
}
