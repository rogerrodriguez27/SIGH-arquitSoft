import { NavLink, useNavigate } from 'react-router';
import { useSesion } from '../auth/ContextoSesion';
import { RUTA_CAMBIAR_CONTRASENA, RUTA_INICIAR_SESION } from '../auth/RutaProtegida';

interface OpcionMenu {
  ruta: string;
  etiqueta: string;
  /** Permiso necesario para ver la opción; sin permiso, la ven todos los usuarios con sesión. */
  permiso?: string | string[];
}

/** Opciones del menú por área. Cada historia agrega aquí sus pantallas con su permiso. */
const GRUPOS: { nombre: string; opciones: OpcionMenu[] }[] = [
  {
    nombre: 'Atención',
    opciones: [
      { ruta: '/', etiqueta: 'Inicio' },
      { ruta: '/pacientes', etiqueta: 'Pacientes', permiso: ['pacientes.registrar', 'hce.consultar'] },
      { ruta: '/triaje', etiqueta: 'Triaje', permiso: 'pacientes.registrar' },
      { ruta: '/cola', etiqueta: 'Cola de atención', permiso: ['triaje.registrar', 'hce.consultar'] },
      { ruta: '/recetas', etiqueta: 'Recetas', permiso: 'farmacia.dispensar' },
      { ruta: '/inventario', etiqueta: 'Inventario', permiso: 'farmacia.inventario' },
      { ruta: '/laboratorio', etiqueta: 'Laboratorio', permiso: 'laboratorio.resultados' },
    ],
  },
  {
    nombre: 'Análisis',
    opciones: [
      { ruta: '/reportes', etiqueta: 'Reportes', permiso: 'epidemiologia.reportes' },
      { ruta: '/alertas', etiqueta: 'Alertas', permiso: 'epidemiologia.reportes' },
    ],
  },
  {
    nombre: 'Administración',
    opciones: [
      { ruta: '/usuarios', etiqueta: 'Usuarios', permiso: 'usuarios.gestionar' },
      { ruta: '/matriz-permisos', etiqueta: 'Matriz de permisos', permiso: 'usuarios.gestionar' },
      { ruta: '/catalogos', etiqueta: 'Catálogos', permiso: 'catalogos.gestionar' },
      { ruta: '/bitacora', etiqueta: 'Bitácora', permiso: 'bitacora.consultar' },
    ],
  },
  {
    nombre: 'Mi cuenta',
    opciones: [
      { ruta: '/notificaciones', etiqueta: 'Notificaciones', permiso: 'notificaciones.recibir' },
      { ruta: RUTA_CAMBIAR_CONTRASENA, etiqueta: 'Cambiar contraseña' },
    ],
  },
];

/** Metabase tiene su propio inicio de sesión (ADR-011). */
export const URL_METABASE: string = import.meta.env.VITE_METABASE_URL ?? 'http://localhost:3000';

export function MenuPrincipal() {
  const { sesion, tienePermiso, cerrarSesion } = useSesion();
  const navegar = useNavigate();

  if (!sesion) return null;

  const salir = async () => {
    await cerrarSesion();
    navegar(RUTA_INICIAR_SESION, { replace: true });
  };

  return (
    <header className="barra">
      <div className="marca">
        <img src="/icono-192.png" alt="" width="36" height="36" />
        <strong>SIGH</strong>
      </div>
      <nav aria-label="Menú principal">
        {GRUPOS.map((g) => {
          const opciones = g.opciones.filter((o) => !o.permiso || tienePermiso(o.permiso));
          const conTableros = g.nombre === 'Análisis' && tienePermiso('bi.dashboards');
          if (opciones.length === 0 && !conTableros) return null;
          return (
            <div key={g.nombre} className="grupo">
              <span>{g.nombre}</span>
              {opciones.map((o) => (
                <NavLink key={o.ruta} to={o.ruta} end>
                  {o.etiqueta}
                </NavLink>
              ))}
              {conTableros && (
                <a href={URL_METABASE} target="_blank" rel="noreferrer">
                  Dashboards
                </a>
              )}
            </div>
          );
        })}
      </nav>
      <div className="sesion">
        <span className="usuario">{sesion.usuario.nombreCompleto}</span>
        <button type="button" onClick={salir}>
          Cerrar sesión
        </button>
      </div>
    </header>
  );
}
