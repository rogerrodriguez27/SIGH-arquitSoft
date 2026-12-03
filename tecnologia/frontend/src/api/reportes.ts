// Reportes epidemiológicos y alertas (spec 007, HU11, HU12).
import { descargar, solicitar } from './cliente';

export const PERIODOS = { Dia: 'Día', Semana: 'Semana', Mes: 'Mes' } as const;
export const ESTADOS_ALERTA = { Pendiente: 'Pendiente', EnRevision: 'En revisión', Descartada: 'Descartada', Confirmada: 'Confirmada' } as const;

export type EstadoAlerta = keyof typeof ESTADOS_ALERTA;

export interface FiltroCasos {
  desde: string;
  hasta: string;
  periodo: keyof typeof PERIODOS;
  codigo: string;
  distrito: string;
}

export interface ReporteCasos {
  actualizadoEn: string | null;
  totalCasos: number;
  truncado: boolean;
  filas: { periodo: string; codigoCie10: string; diagnostico: string; distrito: string; casos: number }[];
}

export interface Alerta {
  id: string;
  codigoCie10: string;
  diagnostico: string;
  distrito: string;
  semanaInicio: string;
  casos: number;
  promedio: number;
  umbral: number;
  detectadaEn: string;
  estado: EstadoAlerta;
  revisiones: { estado: EstadoAlerta; comentario: string; usuario: string; registradaEn: string }[];
}

const consulta = (f: FiltroCasos) => new URLSearchParams(Object.entries(f).filter(([, v]) => v !== '')).toString();

export const consultarCasos = (f: FiltroCasos) => solicitar<ReporteCasos>(`/api/v1/reportes/casos?${consulta(f)}`);
export const exportarCasos = (f: FiltroCasos) => descargar(`/api/v1/reportes/casos/exportar?${consulta(f)}`, 'casos.csv');
export const listarAlertas = () => solicitar<Alerta[]>('/api/v1/alertas');
export const revisarAlerta = (id: string, estado: EstadoAlerta, comentario: string) =>
  solicitar<void>(`/api/v1/alertas/${id}/revisiones`, { metodo: 'POST', cuerpo: { estado, comentario } });
