import { NavLink, useNavigate } from 'react-router';
import { useSesion } from '../auth/ContextoSesion';
import { RUTA_CAMBIAR_CONTRASENA, RUTA_INICIAR_SESION } from '../auth/RutaProtegida';

interface OpcionMenu {
  ruta: string;
  etiqueta: string;
  /** Permiso necesario para ver la opción; sin permiso, la ven todos los usuarios con sesión. */
  permiso?: string | string[];
}

/** Opciones del menú. Cada historia agrega aquí sus pantallas con su permiso. */
const OPCIONES: OpcionMenu[] = [
  { ruta: '/', etiqueta: 'Inicio' },
  { ruta: '/pacientes', etiqueta: 'Pacientes', permiso: ['pacientes.registrar', 'hce.consultar'] },
  { ruta: '/triaje', etiqueta: 'Triaje', permiso: 'pacientes.registrar' },
  { ruta: '/cola', etiqueta: 'Cola de atención', permiso: ['triaje.registrar', 'hce.consultar'] },
  { ruta: '/recetas', etiqueta: 'Recetas', permiso: 'farmacia.dispensar' },
  { ruta: '/inventario', etiqueta: 'Inventario', permiso: 'farmacia.inventario' },
  { ruta: '/laboratorio', etiqueta: 'Laboratorio', permiso: 'laboratorio.resultados' },
  { ruta: '/reportes', etiqueta: 'Reportes', permiso: 'epidemiologia.reportes' },
  { ruta: '/alertas', etiqueta: 'Alertas', permiso: 'epidemiologia.reportes' },
  { ruta: '/usuarios', etiqueta: 'Usuarios', permiso: 'usuarios.gestionar' },
  { ruta: '/matriz-permisos', etiqueta: 'Matriz de permisos', permiso: 'usuarios.gestionar' },
  { ruta: '/catalogos', etiqueta: 'Catálogos', permiso: 'catalogos.gestionar' },
  { ruta: '/bitacora', etiqueta: 'Bitácora', permiso: 'bitacora.consultar' },
  { ruta: '/notificaciones', etiqueta: 'Notificaciones', permiso: 'notificaciones.recibir' },
];

/** Metabase tiene su propio inicio de sesión (ADR-011). */
const URL_METABASE: string = import.meta.env.VITE_METABASE_URL ?? 'http://localhost:3000';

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
      <strong className="marca">SIGH</strong>
      <nav aria-label="Menú principal">
        {OPCIONES.filter((o) => !o.permiso || tienePermiso(o.permiso)).map((o) => (
          <NavLink key={o.ruta} to={o.ruta} end>
            {o.etiqueta}
          </NavLink>
        ))}
        {tienePermiso('bi.dashboards') && (
          <a href={URL_METABASE} target="_blank" rel="noreferrer">
            Dashboards
          </a>
        )}
        <NavLink to={RUTA_CAMBIAR_CONTRASENA}>Cambiar contraseña</NavLink>
      </nav>
      <span className="usuario">{sesion.usuario.nombreCompleto}</span>
      <button type="button" onClick={salir}>
        Cerrar sesión
      </button>
    </header>
  );
}
