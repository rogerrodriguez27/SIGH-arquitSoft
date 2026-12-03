import { Navigate, Outlet, Route, Routes } from 'react-router';
import { RUTA_CAMBIAR_CONTRASENA, RUTA_INICIAR_SESION, RutaProtegida } from './auth/RutaProtegida';
import { MenuPrincipal } from './components/MenuPrincipal';
import { Alertas } from './pages/Alertas';
import { Bitacora } from './pages/Bitacora';
import { CambiarContrasena } from './pages/CambiarContrasena';
import { Catalogos } from './pages/Catalogos';
import { ColaAtencion } from './pages/ColaAtencion';
import { HistoriaClinica } from './pages/HistoriaClinica';
import { IniciarSesion } from './pages/IniciarSesion';
import { Inicio } from './pages/Inicio';
import { Inventario } from './pages/Inventario';
import { Laboratorio } from './pages/Laboratorio';
import { MatrizPermisos } from './pages/MatrizPermisos';
import { Notificaciones } from './pages/Notificaciones';
import { Pacientes } from './pages/Pacientes';
import { Recetas } from './pages/Recetas';
import { Reportes } from './pages/Reportes';
import { Triaje } from './pages/Triaje';
import { Usuarios } from './pages/Usuarios';

function Plantilla() {
  return (
    <div className="aplicacion">
      <MenuPrincipal />
      <Outlet />
    </div>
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
          path="/pacientes"
          element={
            <RutaProtegida permiso={['pacientes.registrar', 'hce.consultar']}>
              <Pacientes />
            </RutaProtegida>
          }
        />
        <Route
          path="/triaje"
          element={
            <RutaProtegida permiso="pacientes.registrar">
              <Triaje />
            </RutaProtegida>
          }
        />
        <Route
          path="/cola"
          element={
            <RutaProtegida permiso={['triaje.registrar', 'hce.consultar']}>
              <ColaAtencion />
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
          path="/recetas"
          element={
            <RutaProtegida permiso="farmacia.dispensar">
              <Recetas />
            </RutaProtegida>
          }
        />
        <Route
          path="/inventario"
          element={
            <RutaProtegida permiso="farmacia.inventario">
              <Inventario />
            </RutaProtegida>
          }
        />
        <Route
          path="/laboratorio"
          element={
            <RutaProtegida permiso="laboratorio.resultados">
              <Laboratorio />
            </RutaProtegida>
          }
        />
        <Route
          path="/notificaciones"
          element={
            <RutaProtegida permiso="notificaciones.recibir">
              <Notificaciones />
            </RutaProtegida>
          }
        />
        <Route
          path="/reportes"
          element={
            <RutaProtegida permiso="epidemiologia.reportes">
              <Reportes />
            </RutaProtegida>
          }
        />
        <Route
          path="/alertas"
          element={
            <RutaProtegida permiso="epidemiologia.reportes">
              <Alertas />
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
