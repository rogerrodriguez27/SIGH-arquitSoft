import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { PRIORIDADES, TIPOS_INGRESO, listarCola, listarPendientesTriaje, type Ingreso, type Prioridad } from '../api/admision';
import { CATALOGOS, buscarCatalogo } from '../api/catalogos';
import { listarInventario, listarOrdenes, listarRecetas, type Pendiente } from '../api/farmacia';
import { listarNotificaciones } from '../api/notificaciones';
import { ESTADOS_ALERTA, listarAlertas } from '../api/reportes';
import { listarUsuarios, nombreRol } from '../api/usuarios';
import { useSesion } from '../auth/ContextoSesion';
import { URL_METABASE } from '../components/MenuPrincipal';

interface Fila {
  texto: string;
  detalle: string;
  prioridad?: Prioridad | null;
}

interface Resumen {
  total: number;
  unidad: string;
  filas: Fila[];
}

interface Panel {
  titulo: string;
  permiso: string | string[];
  ruta: string;
  accion: string;
  /** Qué se hace en esa pantalla; se muestra cuando el panel no tiene una lista. */
  texto: string;
  /** Lista fija de lo que contiene la pantalla. */
  temas?: string[];
  cargar?: () => Promise<Resumen>;
}

const hora = (fecha: string) => new Date(fecha).toLocaleTimeString('es-PE', { timeStyle: 'short' });
const fechaHora = (fecha: string) => new Date(fecha).toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' });

const deIngresos = (lista: Ingreso[], unidad: string): Resumen => ({
  total: lista.length,
  unidad,
  filas: lista.map((i) => ({
    texto: i.paciente,
    detalle: i.prioridad ? `${PRIORIDADES[i.prioridad]}, desde las ${hora(i.registradoEn)}` : `${TIPOS_INGRESO[i.tipo]}, desde las ${hora(i.registradoEn)}`,
    prioridad: i.prioridad,
  })),
});

const dePendientes = (lista: Pendiente[], unidad: string): Resumen => ({
  total: lista.length,
  unidad,
  filas: lista.map((p) => ({ texto: p.paciente, detalle: `${p.medico}, ${fechaHora(p.emitidaEn)}` })),
});

/** Paneles del inicio. Cada usuario ve solo los de sus permisos y solo se piden esos datos. */
const PANELES: Panel[] = [
  {
    titulo: 'Cola de atención', permiso: ['triaje.registrar', 'hce.consultar'], ruta: '/cola', accion: 'Ver la cola',
    texto: 'No hay pacientes esperando atención.',
    cargar: async () => deIngresos(await listarCola(), 'en espera'),
  },
  {
    titulo: 'Pendientes de triaje', permiso: 'pacientes.registrar', ruta: '/triaje', accion: 'Ir a triaje',
    texto: 'Todos los pacientes ingresados ya tienen triaje.',
    cargar: async () => deIngresos(await listarPendientesTriaje(), 'sin triaje'),
  },
  {
    titulo: 'Recetas por dispensar', permiso: 'farmacia.dispensar', ruta: '/recetas', accion: 'Ver las recetas',
    texto: 'No hay recetas pendientes.',
    cargar: async () => dePendientes(await listarRecetas(), 'pendientes'),
  },
  {
    titulo: 'Medicamentos por revisar', permiso: 'farmacia.inventario', ruta: '/inventario', accion: 'Ver el inventario',
    texto: 'No hay medicamentos con stock bajo ni lotes por vencer.',
    cargar: async () => {
      const revisar = (await listarInventario()).filter((m) => m.stockBajo || m.lotes.some((l) => l.vencido || l.porVencer));
      return {
        total: revisar.length,
        unidad: 'por revisar',
        filas: revisar.map((m) => ({
          texto: m.descripcion,
          detalle: [m.stockBajo && `Stock bajo: ${m.stock} de ${m.stockMinimo}`, m.lotes.some((l) => l.vencido) && 'Tiene lotes vencidos',
            m.lotes.some((l) => l.porVencer) && 'Tiene lotes por vencer'].filter(Boolean).join('. '),
        })),
      };
    },
  },
  {
    titulo: 'Órdenes de laboratorio', permiso: 'laboratorio.resultados', ruta: '/laboratorio', accion: 'Ver las órdenes',
    texto: 'No hay órdenes pendientes.',
    cargar: async () => dePendientes(await listarOrdenes(), 'pendientes'),
  },
  {
    titulo: 'Alertas epidemiológicas', permiso: 'epidemiologia.reportes', ruta: '/alertas', accion: 'Revisar las alertas',
    texto: 'No hay alertas abiertas.',
    cargar: async () => {
      const abiertas = (await listarAlertas()).filter((a) => a.estado === 'Pendiente' || a.estado === 'EnRevision');
      return {
        total: abiertas.length,
        unidad: 'abiertas',
        filas: abiertas.map((a) => ({ texto: `${a.diagnostico} en ${a.distrito}`, detalle: `${a.casos} casos en 7 días. ${ESTADOS_ALERTA[a.estado]}` })),
      };
    },
  },
  {
    titulo: 'Usuarios', permiso: 'usuarios.gestionar', ruta: '/usuarios', accion: 'Gestionar los usuarios',
    texto: 'Todavía no hay usuarios.',
    cargar: async () => {
      const { total, elementos } = await listarUsuarios({ pagina: 1, tamano: 100 });
      return { total, unidad: 'registrados', filas: elementos.map((u) => ({ texto: u.nombreCompleto, detalle: u.roles.map(nombreRol).join(', ') })) };
    },
  },
  {
    titulo: 'Catálogos clínicos', permiso: 'catalogos.gestionar', ruta: '/catalogos', accion: 'Abrir los catálogos',
    texto: 'Los catálogos están vacíos.',
    cargar: async () => {
      const totales = await Promise.all(CATALOGOS.map((c) => buscarCatalogo(c.tipo, '', { tamano: 1 })));
      return {
        total: totales.reduce((suma, t) => suma + t.total, 0),
        unidad: 'elementos activos',
        filas: CATALOGOS.map((c, i) => ({ texto: c.nombre, detalle: `${totales[i]?.total ?? 0} activos` })),
      };
    },
  },
  {
    titulo: 'Avisos sin leer', permiso: 'notificaciones.recibir', ruta: '/notificaciones', accion: 'Abrir la bandeja',
    texto: 'Está al día: no tiene avisos sin leer.',
    cargar: async () => {
      const nuevas = (await listarNotificaciones()).filter((n) => !n.leida);
      return { total: nuevas.length, unidad: 'sin leer', filas: nuevas.map((n) => ({ texto: n.texto, detalle: fechaHora(n.creadaEn) })) };
    },
  },
  {
    titulo: 'Registro de pacientes', permiso: 'pacientes.registrar', ruta: '/pacientes', accion: 'Buscar o registrar',
    texto: 'Busque por documento, nombres o número de historia. Si el paciente es nuevo, valide su DNI o regístrelo a mano y luego ingréselo.',
  },
  {
    titulo: 'Historias clínicas', permiso: 'hce.consultar', ruta: '/pacientes', accion: 'Buscar una historia',
    texto: 'Consulte los antecedentes, atenciones, recetas y resultados de un paciente. Cada acceso queda en la bitácora.',
  },
  {
    titulo: 'Reportes de casos', permiso: 'epidemiologia.reportes', ruta: '/reportes', accion: 'Consultar los casos',
    texto: 'Casos por diagnóstico, distrito y periodo, con exportación a CSV.',
  },
  {
    titulo: 'Tableros de gestión', permiso: 'bi.dashboards', ruta: URL_METABASE, accion: 'Abrir Metabase',
    texto: 'Atenciones, diagnósticos y alertas en gráficos que se actualizan con cada carga de datos. Metabase pide su propio inicio de sesión.',
    // Gráficos que crea tecnologia/analitica/configurar_metabase.py
    temas: ['Casos por semana, distrito, edad y sexo', 'Diagnósticos más frecuentes', 'Ingresos por semana y tipo',
      'Espera por prioridad', 'Medicamentos y exámenes más usados'],
  },
  {
    titulo: 'Auditoría de accesos', permiso: 'bitacora.consultar', ruta: '/bitacora', accion: 'Consultar la bitácora',
    texto: 'Quién abrió cada historia clínica, cuándo y con qué resultado, incluidos los accesos denegados.',
  },
];

/** Recorrido del paciente por el SIGH. Se marca la etapa en la que trabaja el usuario. */
const ETAPAS: { nombre: string; permiso: string; texto: string }[] = [
  { nombre: 'Admisión', permiso: 'pacientes.registrar', texto: 'Se identifica al paciente y se abre su historia.' },
  { nombre: 'Triaje', permiso: 'triaje.registrar', texto: 'Se toman los signos vitales y se asigna la prioridad.' },
  { nombre: 'Consulta', permiso: 'hce.registrar_atencion', texto: 'El médico firma la atención y emite recetas y órdenes.' },
  { nombre: 'Farmacia', permiso: 'farmacia.dispensar', texto: 'Se dispensa la receta y se descuenta el stock.' },
  { nombre: 'Laboratorio', permiso: 'laboratorio.resultados', texto: 'Los resultados vuelven a la historia clínica.' },
  { nombre: 'Epidemiología', permiso: 'epidemiologia.reportes', texto: 'Los casos se agrupan y se detectan brotes.' },
];

/** Pantalla principal después de iniciar sesión: el trabajo pendiente según los permisos (SC-004). */
export function Inicio() {
  const { sesion, tienePermiso } = useSesion();
  if (!sesion) return null;

  return (
    <main className="contenido">
      <header className="saludo">
        <h1>Bienvenido(a), {sesion.usuario.nombreCompleto}</h1>
        <p>
          {sesion.usuario.roles.map(nombreRol).join(', ')}. Hoy es{' '}
          {new Date().toLocaleDateString('es-PE', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })}.
        </p>
      </header>
      <div className="tablero">
        {PANELES.filter((p) => tienePermiso(p.permiso)).map((p) => <PanelInicio key={p.titulo} panel={p} />)}
      </div>
      <section className="recorrido" aria-label="Recorrido del paciente">
        <h2>Recorrido del paciente</h2>
        <ol>
          {ETAPAS.map((e) => (
            <li key={e.nombre} aria-current={tienePermiso(e.permiso) ? 'step' : undefined}>
              <strong>{e.nombre}</strong>
              <span>{e.texto}</span>
              {tienePermiso(e.permiso) && <em>Su etapa</em>}
            </li>
          ))}
        </ol>
      </section>
    </main>
  );
}

const FILAS_VISIBLES = 5;

function PanelInicio({ panel: p }: { panel: Panel }) {
  const [resumen, setResumen] = useState<Resumen | null>(null);
  const [fallo, setFallo] = useState(false);

  useEffect(() => {
    let vigente = true;
    p.cargar?.().then(
      (r) => vigente && setResumen(r),
      () => vigente && setFallo(true),                                // un panel que falla no afecta a los demás
    );
    return () => {
      vigente = false;
    };
  }, [p]);

  const resto = (resumen?.filas.length ?? 0) - FILAS_VISIBLES;
  return (
    <section className="modulo" aria-label={p.titulo}>
      <h2>{p.titulo}</h2>
      {resumen && <p className="cifra"><strong>{resumen.total}</strong> {resumen.unidad}</p>}
      {fallo && <p className="error">No se pudo cargar este dato. Abra la pantalla para verlo.</p>}
      {p.cargar && !resumen && !fallo && <p className="suave">Cargando…</p>}
      {(!p.cargar || resumen?.total === 0) && <p className="suave">{p.texto}</p>}
      {p.temas && <ul>{p.temas.map((t) => <li key={t}>{t}</li>)}</ul>}
      {resumen && resumen.filas.length > 0 && (
        <ul>
          {resumen.filas.slice(0, FILAS_VISIBLES).map((f, i) => (
            <li key={i} className={f.prioridad ? `franja franja-${f.prioridad}` : undefined}>
              {f.texto}
              <small>{f.detalle}</small>
            </li>
          ))}
          {resto > 0 && <li className="suave">y {resto} más</li>}
        </ul>
      )}
      {p.ruta.startsWith('/') ? (
        <Link className="enlace-boton" to={p.ruta}>{p.accion}</Link>
      ) : (
        <a className="enlace-boton" href={p.ruta} target="_blank" rel="noreferrer">{p.accion}</a>
      )}
    </section>
  );
}
