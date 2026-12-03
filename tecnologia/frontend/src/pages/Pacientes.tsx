import { useState, type FormEvent } from 'react';
import { Link } from 'react-router';
import {
  SEXOS,
  TIPOS_DOCUMENTO,
  TIPOS_INGRESO,
  buscarPacientes,
  consultarIdentidad,
  registrarIngreso,
  registrarPaciente,
  type DatosPaciente,
  type Paciente,
  type TipoDocumento,
  type TipoIngreso,
} from '../api/admision';
import { useSesion } from '../auth/ContextoSesion';
import { mensajeDe } from '../components/BuscadorCatalogo';
import { Formulario } from '../components/Formulario';

/** Búsqueda, registro e ingreso de pacientes (HU01, HU02). */
export function Pacientes() {
  const { tienePermiso } = useSesion();
  const puedeRegistrar = tienePermiso('pacientes.registrar');
  const [busqueda, setBusqueda] = useState('');
  const [lista, setLista] = useState<Paciente[] | null>(null);
  const [registrando, setRegistrando] = useState(false);
  const [mensaje, setMensaje] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const intentar = async (operacion: () => Promise<void>) => {
    setError(null);
    setMensaje(null);
    try {
      await operacion();
    } catch (e) {
      setError(mensajeDe(e));
    }
  };

  const buscar = (evento: FormEvent) => {
    evento.preventDefault();
    void intentar(async () => setLista(await buscarPacientes(busqueda)));
  };

  const ingresar = (p: Paciente, tipo: TipoIngreso) =>
    intentar(async () => {
      await registrarIngreso(p.id, tipo);
      setMensaje(`Se registró el ingreso de ${p.nombreCompleto} a ${TIPOS_INGRESO[tipo].toLowerCase()}.`);
    });

  const mostrar = (p: Paciente, aviso: string) => {
    setLista([p]);
    setRegistrando(false);
    setMensaje(aviso);
  };

  return (
    <main className="contenido">
      <h1>Pacientes</h1>
      <form onSubmit={buscar} className="filtros" aria-label="Buscar pacientes">
        <label>
          Buscar
          <input required minLength={3} maxLength={100} placeholder="Documento, nombres o historia" value={busqueda} onChange={(e) => setBusqueda(e.target.value)} />
        </label>
        <button type="submit">Buscar</button>
        {puedeRegistrar && <button type="button" onClick={() => setRegistrando(true)}>Registrar paciente</button>}
      </form>
      {mensaje && <p role="status" className="aviso">{mensaje}</p>}
      {error && <p role="alert" className="error">{error}</p>}
      {registrando && <FormularioPaciente alTerminar={mostrar} alCancelar={() => setRegistrando(false)} />}

      {!lista && !registrando && (
        <p className="vacio">Busque al paciente por su documento, nombres o número de historia. Los resultados aparecerán aquí.</p>
      )}
      {lista && (
        <table>
          <thead>
            <tr><th>Historia</th><th>Paciente</th><th>Documento</th><th>Identidad</th><th>Distrito</th><th>Acciones</th></tr>
          </thead>
          <tbody>
            {lista.map((p) => (
              <tr key={p.id}>
                <td>{p.numeroHistoria}</td>
                <td>{p.nombreCompleto}</td>
                <td>{TIPOS_DOCUMENTO[p.tipoDocumento]} {p.numeroDocumento}</td>
                <td>{p.identidadVerificada ? 'Verificada' : 'Sin verificar'}</td>
                <td>{p.distrito}</td>
                <td className="acciones">
                  {puedeRegistrar && (Object.keys(TIPOS_INGRESO) as TipoIngreso[]).map((t) => (
                    <button key={t} type="button" onClick={() => ingresar(p, t)}>Ingresar a {TIPOS_INGRESO[t].toLowerCase()}</button>
                  ))}
                  {tienePermiso('hce.consultar') && <Link to={`/pacientes/${p.id}/historia`}>Historia clínica</Link>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {lista?.length === 0 && <p className="vacio">No hay pacientes con esa búsqueda.</p>}
    </main>
  );
}

const VACIO: DatosPaciente = {
  tipoDocumento: 'Dni', numeroDocumento: '', nombres: '', apellidoPaterno: '', apellidoMaterno: '',
  sexo: 'NoEspecificado', fechaNacimiento: null, distrito: '', telefono: null,
};

const AVISOS = {
  Encontrado: 'Identidad verificada. Complete los demás datos.',
  NoEncontrado: 'El servicio no encontró ese DNI. Revise el número o complete el registro manual.',
  NoDisponible: 'El servicio de identidad no está disponible. Continúe con el registro manual.',
};

/** Con DNI se valida primero; si el servicio falla, se continúa con registro manual (RF02). */
function FormularioPaciente({ alTerminar, alCancelar }: {
  alTerminar: (p: Paciente, aviso: string) => void;
  alCancelar: () => void;
}) {
  const [datos, setDatos] = useState(VACIO);
  const [validacion, setValidacion] = useState<keyof typeof AVISOS | null>(null);
  const [validando, setValidando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const cambiar = (cambio: Partial<DatosPaciente>) => setDatos({ ...datos, ...cambio });
  const verificada = validacion === 'Encontrado';
  const conDni = datos.tipoDocumento === 'Dni';
  const sinDocumento = datos.tipoDocumento === 'SinDocumento';

  const validar = async () => {
    setValidando(true);
    setError(null);
    try {
      const r = await consultarIdentidad(datos.numeroDocumento ?? '');
      if (r.estado === 'YaRegistrado' && r.paciente) {
        alTerminar(r.paciente, 'El paciente ya está registrado.');
        return;
      }
      setValidacion(r.estado as keyof typeof AVISOS);
      if (r.identidad) cambiar(r.identidad);
    } catch (e) {
      setError(mensajeDe(e));
    }
    setValidando(false);
  };

  const guardar = async () => {
    const limpio = {
      ...datos,
      numeroDocumento: sinDocumento ? null : datos.numeroDocumento,
      fechaNacimiento: datos.fechaNacimiento || null,
      telefono: datos.telefono || null,
    };
    const p = await registrarPaciente(limpio, !verificada);
    alTerminar(p, `Se registró a ${p.nombreCompleto} con la historia ${p.numeroHistoria}.`);
  };

  return (
    <Formulario titulo="Registrar paciente" boton="Registrar" alEnviar={guardar} alCancelar={alCancelar}>
      <label>
        Tipo de documento
        <select value={datos.tipoDocumento} onChange={(e) => {
          cambiar({ tipoDocumento: e.target.value as TipoDocumento });
          setValidacion(null);
        }}>
          {Object.entries(TIPOS_DOCUMENTO).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
        </select>
      </label>
      {!sinDocumento && (
        <label>
          Número de documento
          <input required maxLength={15} value={datos.numeroDocumento ?? ''} onChange={(e) => {
            cambiar({ numeroDocumento: e.target.value });
            setValidacion(null);
          }} />
        </label>
      )}
      {conDni && (
        <button type="button" disabled={validando || (datos.numeroDocumento ?? '').length !== 8} onClick={validar}>
          {validando ? 'Validando…' : 'Validar DNI'}
        </button>
      )}
      {error && <p role="alert" className="error">{error}</p>}
      {validacion && <p role="status" className="aviso">{AVISOS[validacion]}</p>}
      <label>Nombres<input required maxLength={80} readOnly={verificada} value={datos.nombres} onChange={(e) => cambiar({ nombres: e.target.value })} /></label>
      <label>Apellido paterno<input required={!sinDocumento} maxLength={80} readOnly={verificada} value={datos.apellidoPaterno} onChange={(e) => cambiar({ apellidoPaterno: e.target.value })} /></label>
      <label>Apellido materno<input maxLength={80} readOnly={verificada} value={datos.apellidoMaterno} onChange={(e) => cambiar({ apellidoMaterno: e.target.value })} /></label>
      <label>
        Sexo
        <select value={datos.sexo} onChange={(e) => cambiar({ sexo: e.target.value as DatosPaciente['sexo'] })}>
          {Object.entries(SEXOS).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
        </select>
      </label>
      <label>Fecha de nacimiento<input type="date" value={datos.fechaNacimiento ?? ''} onChange={(e) => cambiar({ fechaNacimiento: e.target.value })} /></label>
      <label>Distrito<input maxLength={60} value={datos.distrito} onChange={(e) => cambiar({ distrito: e.target.value })} /></label>
      <label>Teléfono<input maxLength={15} value={datos.telefono ?? ''} onChange={(e) => cambiar({ telefono: e.target.value })} /></label>
    </Formulario>
  );
}
