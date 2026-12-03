import { useCallback, useEffect, useState, type ReactNode } from 'react';
import type { Pendiente } from '../api/farmacia';
import { mensajeDe } from './BuscadorCatalogo';

interface Props<T> {
  titulo: string;
  vacio: string;
  accion: string;
  listar: () => Promise<Pendiente[]>;
  consultar: (id: string) => Promise<T>;
  /** Detalle del registro abierto; alTerminar muestra el aviso y actualiza la lista. */
  detalle: (elemento: T, alTerminar: (aviso: string) => Promise<void>, alCerrar: () => void) => ReactNode;
}

/** Lista de trabajo común de Farmacia y Laboratorio. Abrir un registro queda en la bitácora. */
export function ListaPendientes<T>({ titulo, vacio, accion, listar, consultar, detalle }: Props<T>) {
  const [lista, setLista] = useState<Pendiente[]>([]);
  const [abierto, setAbierto] = useState<T | null>(null);
  const [mensaje, setMensaje] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setLista(await listar());
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, [listar]);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  const abrir = async (id: string) => {
    setMensaje(null);
    try {
      setAbierto(await consultar(id));
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  };

  const terminar = async (aviso: string) => {
    setMensaje(aviso);
    setAbierto(null);
    await cargar();
  };

  return (
    <main className="contenido">
      <h1>{titulo}</h1>
      {mensaje && <p role="status" className="aviso">{mensaje}</p>}
      {error && <p role="alert" className="error">{error}</p>}
      <button type="button" onClick={cargar}>Actualizar</button>
      {abierto && detalle(abierto, terminar, () => setAbierto(null))}
      <table>
        <thead><tr><th>Emitida</th><th>Historia</th><th>Paciente</th><th>Médico</th><th>Acciones</th></tr></thead>
        <tbody>
          {lista.map((p) => (
            <tr key={p.id}>
              <td>{new Date(p.emitidaEn).toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' })}</td>
              <td>{p.numeroHistoria}</td>
              <td>{p.paciente}</td>
              <td>{p.medico}</td>
              <td><button type="button" onClick={() => abrir(p.id)}>{accion}</button></td>
            </tr>
          ))}
        </tbody>
      </table>
      {lista.length === 0 && <p className="vacio">{vacio}</p>}
    </main>
  );
}
