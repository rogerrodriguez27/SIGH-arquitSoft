import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  CATALOGOS,
  buscarCatalogo,
  cambiarEstadoElemento,
  editarElemento,
  registrarElemento,
  type DatosElemento,
  type ElementoCatalogo,
  type TipoCatalogo,
} from '../api/catalogos';
import { ErrorApi } from '../api/cliente';
import type { Pagina } from '../api/usuarios';

type Campo = Exclude<keyof DatosElemento, 'descripcion'>;

/** Datos adicionales de cada catálogo (spec 002, FR-002). */
const CAMPOS: Record<TipoCatalogo, { campo: Campo; etiqueta: string; obligatorio: boolean }[]> = {
  cie10: [],
  medicamentos: [
    { campo: 'presentacion', etiqueta: 'Presentación', obligatorio: true },
    { campo: 'concentracion', etiqueta: 'Concentración', obligatorio: true },
  ],
  examenes: [
    { campo: 'unidad', etiqueta: 'Unidad', obligatorio: false },
    { campo: 'valoresReferencia', etiqueta: 'Valores de referencia', obligatorio: false },
  ],
};

const mensajeDe = (e: unknown) =>
  e instanceof ErrorApi ? (e.detalle ?? e.titulo) : 'No se pudo conectar con el sistema.';

/** Gestión de los catálogos clínicos (HU15, RF23). Los elementos no se eliminan: se desactivan. */
export function Catalogos() {
  const [tipo, setTipo] = useState<TipoCatalogo>('cie10');
  const [texto, setTexto] = useState('');
  const [consulta, setConsulta] = useState({ busqueda: '', pagina: 1 });
  const [resultado, setResultado] = useState<Pagina<ElementoCatalogo> | null>(null);
  const [edicion, setEdicion] = useState<ElementoCatalogo | 'nuevo' | null>(null);
  const [mensaje, setMensaje] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setResultado(await buscarCatalogo(tipo, consulta.busqueda, { incluirInactivos: true, pagina: consulta.pagina }));
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, [tipo, consulta]);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  const elegirTipo = (nuevo: TipoCatalogo) => {
    setTipo(nuevo);
    setTexto('');
    setEdicion(null);
    setMensaje(null);
    setConsulta({ busqueda: '', pagina: 1 });
  };

  const buscar = (evento: FormEvent) => {
    evento.preventDefault();
    setConsulta({ busqueda: texto, pagina: 1 });
  };

  const cambiarEstado = async (e: ElementoCatalogo) => {
    try {
      await cambiarEstadoElemento(tipo, e.codigo, !e.activo);
      setMensaje(`Se ${e.activo ? 'desactivó' : 'reactivó'} ${e.codigo}.`);
      await cargar();
    } catch (err) {
      setError(mensajeDe(err));
    }
  };

  const guardar = async (codigo: string, datos: DatosElemento) => {
    if (edicion === 'nuevo') await registrarElemento(tipo, codigo, datos);
    else await editarElemento(tipo, codigo, datos);
    setMensaje(`Se guardó ${codigo.trim().toUpperCase()}.`);
    setEdicion(null);
    await cargar();
  };

  const campos = CAMPOS[tipo];
  const totalPaginas = resultado ? Math.max(1, Math.ceil(resultado.total / resultado.tamano)) : 1;

  return (
    <main className="contenido">
      <h1>Catálogos</h1>
      <form onSubmit={buscar} className="filtros" aria-label="Filtros de catálogos">
        <label>
          Catálogo
          <select value={tipo} onChange={(e) => elegirTipo(e.target.value as TipoCatalogo)}>
            {CATALOGOS.map((c) => (
              <option key={c.tipo} value={c.tipo}>
                {c.nombre}
              </option>
            ))}
          </select>
        </label>
        <label>
          Buscar
          <input placeholder="Código o descripción" maxLength={100} value={texto} onChange={(e) => setTexto(e.target.value)} />
        </label>
        <button type="submit">Buscar</button>
        <button type="button" onClick={() => setEdicion('nuevo')}>
          Nuevo elemento
        </button>
      </form>

      {mensaje && <p role="status" className="aviso">{mensaje}</p>}
      {error && <p role="alert" className="error">{error}</p>}

      {edicion && (
        <FormularioElemento
          key={edicion === 'nuevo' ? `${tipo}-nuevo` : edicion.codigo}
          tipo={tipo}
          elemento={edicion === 'nuevo' ? undefined : edicion}
          alGuardar={guardar}
          alCancelar={() => setEdicion(null)}
        />
      )}

      <table>
        <thead>
          <tr>
            <th>Código</th>
            <th>Descripción</th>
            {campos.map((c) => <th key={c.campo}>{c.etiqueta}</th>)}
            <th>Estado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          {resultado?.elementos.map((e) => (
            <tr key={e.codigo}>
              <td>{e.codigo}</td>
              <td>{e.descripcion}</td>
              {campos.map((c) => <td key={c.campo}>{e[c.campo]}</td>)}
              <td>{e.activo ? 'Activo' : 'Desactivado'}</td>
              <td className="acciones">
                <button type="button" onClick={() => setEdicion(e)}>Editar</button>
                <button type="button" onClick={() => cambiarEstado(e)}>{e.activo ? 'Desactivar' : 'Reactivar'}</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {resultado?.total === 0 && <p className="vacio">No hay elementos con esa búsqueda.</p>}
      <nav aria-label="Paginación" className="paginacion">
        <button type="button" disabled={consulta.pagina <= 1} onClick={() => setConsulta((c) => ({ ...c, pagina: c.pagina - 1 }))}>
          Anterior
        </button>
        <span>Página {consulta.pagina} de {totalPaginas}</span>
        <button type="button" disabled={consulta.pagina >= totalPaginas} onClick={() => setConsulta((c) => ({ ...c, pagina: c.pagina + 1 }))}>
          Siguiente
        </button>
      </nav>
    </main>
  );
}

interface PropsFormulario {
  tipo: TipoCatalogo;
  elemento?: ElementoCatalogo;
  alGuardar: (codigo: string, datos: DatosElemento) => Promise<void>;
  alCancelar: () => void;
}

function FormularioElemento({ tipo, elemento, alGuardar, alCancelar }: PropsFormulario) {
  const [codigo, setCodigo] = useState(elemento?.codigo ?? '');
  const [datos, setDatos] = useState<DatosElemento>(() => ({
    descripcion: elemento?.descripcion ?? '',
    ...Object.fromEntries(CAMPOS[tipo].map((c) => [c.campo, elemento?.[c.campo] ?? ''])),
  }));
  const [error, setError] = useState<string | null>(null);

  const enviar = async (evento: FormEvent) => {
    evento.preventDefault();
    setError(null);
    try {
      await alGuardar(codigo, datos);
    } catch (e) {
      setError(mensajeDe(e));
    }
  };

  return (
    <form onSubmit={enviar} className="panel" aria-label="Elemento del catálogo">
      <h2>{elemento ? `Editar ${elemento.codigo}` : 'Nuevo elemento'}</h2>
      {!elemento && (
        <label>
          Código
          <input required maxLength={20} value={codigo} onChange={(e) => setCodigo(e.target.value)} />
        </label>
      )}
      <label>
        Descripción
        <input required minLength={3} maxLength={200} value={datos.descripcion} onChange={(e) => setDatos({ ...datos, descripcion: e.target.value })} />
      </label>
      {CAMPOS[tipo].map((c) => (
        <label key={c.campo}>
          {c.etiqueta}
          <input required={c.obligatorio} value={datos[c.campo] ?? ''} onChange={(e) => setDatos({ ...datos, [c.campo]: e.target.value })} />
        </label>
      ))}
      {error && <p role="alert" className="error">{error}</p>}
      <div className="acciones">
        <button type="submit">Guardar</button>
        <button type="button" onClick={alCancelar}>Cancelar</button>
      </div>
    </form>
  );
}
