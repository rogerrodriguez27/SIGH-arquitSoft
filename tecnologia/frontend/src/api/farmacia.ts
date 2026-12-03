// Llamadas de Farmacia y Laboratorio (spec 005, HU08 a HU10).
import { solicitar } from './cliente';

export interface Pendiente {
  id: string;
  paciente: string;
  numeroHistoria: string;
  medico: string;
  emitidaEn: string;
}

export interface Receta extends Pendiente {
  documento: string | null;
  dispensada: boolean;
  items: { codigoMedicamento: string; descripcion: string; dosis: string; frecuencia: string; duracionDias: number; cantidad: number; stock: number }[];
}

export interface Orden extends Pendiente {
  documento: string | null;
  atendida: boolean;
  examenes: { codigoExamen: string; descripcion: string; unidad: string | null; valoresReferencia: string | null }[];
}

export interface Medicamento {
  codigo: string;
  descripcion: string;
  stock: number;
  stockMinimo: number;
  stockBajo: boolean;
  lotes: { id: string; numero: string; vencimiento: string; disponible: number; vencido: boolean; porVencer: boolean }[];
}

const FARMACIA = '/api/v1/farmacia';
const LABORATORIO = '/api/v1/laboratorio/ordenes';

export const listarRecetas = () => solicitar<Pendiente[]>(`${FARMACIA}/recetas`);
export const consultarReceta = (id: string) => solicitar<Receta>(`${FARMACIA}/recetas/${id}`);
export const dispensarReceta = (id: string) => solicitar<void>(`${FARMACIA}/recetas/${id}/dispensar`, { metodo: 'POST' });

export const listarInventario = () => solicitar<Medicamento[]>(`${FARMACIA}/inventario`);
export const registrarLote = (lote: { codigoMedicamento: string; numero: string; vencimiento: string; cantidad: number }) =>
  solicitar<Medicamento>(`${FARMACIA}/inventario/lotes`, { metodo: 'POST', cuerpo: lote });
export const cambiarStockMinimo = (codigo: string, stockMinimo: number) =>
  solicitar<Medicamento>(`${FARMACIA}/inventario/${encodeURIComponent(codigo)}/stock-minimo`, { metodo: 'PUT', cuerpo: { stockMinimo } });

export const listarOrdenes = () => solicitar<Pendiente[]>(LABORATORIO);
export const consultarOrden = (id: string) => solicitar<Orden>(`${LABORATORIO}/${id}`);
export const registrarResultados = (id: string, resultados: { codigoExamen: string; valor: string; observacion: string | null }[]) =>
  solicitar<void>(`${LABORATORIO}/${id}/resultados`, { metodo: 'POST', cuerpo: { resultados } });
