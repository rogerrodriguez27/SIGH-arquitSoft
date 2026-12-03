import { Navigate, Outlet, Route, Routes } from 'react-router';
import { RUTA_CAMBIAR_CONTRASENA, RUTA_INICIAR_SESION, RutaProtegida } from './auth/RutaProtegida';
import { MenuPrincipal } from './components/MenuPrincipal';
import { Bitacora } from './pages/Bitacora';
import { CambiarContrasena } from './pages/CambiarContrasena';
import { Catalogos } from './pages/Catalogos';
import { HistoriaClinica } from './pages/HistoriaClinica';
import { IniciarSesion } from './pages/IniciarSesion';
import { Inicio } from './pages/Inicio';
import { MatrizPermisos } from './pages/MatrizPermisos';
import { Usuarios } from './pages/Usuarios';

function Plantilla() {
  return (
    <>
      <MenuPrincipal />
      <Outlet />
    </>
  );
}

/** Rutas de la SPA. Cada historia agrega sus pantallas dentro de la plantilla protegida. */
export function App() {
  return (
    <Routes>
      <Route path={RUTA_INICIAR_SESION} element={<IniciarSesion />} />
      <Route
        element={
          <RutaProtegida>
            <Plantilla />
          </RutaProtegida>
        }
      >
        <Route index element={<Inicio />} />
        <Route path={RUTA_CAMBIAR_CONTRASENA} element={<CambiarContrasena />} />
        <Route
          path="/usuarios"
          element={
            <RutaProtegida permiso="usuarios.gestionar">
              <Usuarios />
            </RutaProtegida>
          }
        />
        <Route
          path="/matriz-permisos"
          element={
            <RutaProtegida permiso="usuarios.gestionar">
              <MatrizPermisos />
            </RutaProtegida>
          }
        />
        <Route
          path="/catalogos"
          element={
            <RutaProtegida permiso="catalogos.gestionar">
              <Catalogos />
            </RutaProtegida>
          }
        />
        <Route
          path="/pacientes/:pacienteId/historia"
          element={
            <RutaProtegida permiso="hce.consultar">
              <HistoriaClinica />
            </RutaProtegida>
          }
        />
        <Route
          path="/bitacora"
          element={
            <RutaProtegida permiso="bitacora.consultar">
              <Bitacora />
            </RutaProtegida>
          }
        />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
