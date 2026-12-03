// Llamadas a /api/v1/catalogos (spec 002, HU15).
import { solicitar } from './cliente';
import type { Pagina } from './usuarios';

export const CATALOGOS = [
  { tipo: 'cie10', nombre: 'Diagnósticos CIE-10' },
  { tipo: 'medicamentos', nombre: 'Medicamentos' },
  { tipo: 'examenes', nombre: 'Exámenes de laboratorio' },
] as const;

export type TipoCatalogo = (typeof CATALOGOS)[number]['tipo'];

export interface DatosElemento {
  descripcion: string;
  presentacion?: string | null;
  concentracion?: string | null;
  unidad?: string | null;
  valoresReferencia?: string | null;
}

export interface ElementoCatalogo extends DatosElemento {
  codigo: string;
  activo: boolean;
}

const ruta = (tipo: TipoCatalogo, codigo?: string) =>
  `/api/v1/catalogos/${tipo}${codigo ? `/${encodeURIComponent(codigo)}` : ''}`;

export function buscarCatalogo(
  tipo: TipoCatalogo,
  busqueda = '',
  { incluirInactivos = false, pagina = 1, tamano = 20 } = {},
): Promise<Pagina<ElementoCatalogo>> {
  const parametros = new URLSearchParams({
    incluirInactivos: String(incluirInactivos),
    pagina: String(pagina),
    tamano: String(tamano),
  });
  if (busqueda.trim()) parametros.set('busqueda', busqueda.trim());
  return solicitar(`${ruta(tipo)}?${parametros}`);
}

export const registrarElemento = (tipo: TipoCatalogo, codigo: string, datos: DatosElemento) =>
  solicitar<ElementoCatalogo>(ruta(tipo), { metodo: 'POST', cuerpo: { codigo, ...datos } });

export const editarElemento = (tipo: TipoCatalogo, codigo: string, datos: DatosElemento) =>
  solicitar<ElementoCatalogo>(ruta(tipo, codigo), { metodo: 'PUT', cuerpo: datos });

export const cambiarEstadoElemento = (tipo: TipoCatalogo, codigo: string, activo: boolean) =>
  solicitar<void>(`${ruta(tipo, codigo)}/${activo ? 'reactivar' : 'desactivar'}`, { metodo: 'POST' });
