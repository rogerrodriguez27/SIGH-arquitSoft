// Llamadas de la historia clínica electrónica (spec 003, HU04 a HU07).
import { solicitar } from './cliente';

export interface ItemReceta {
  codigoMedicamento: string;
  descripcion: string;
  dosis: string;
  frecuencia: string;
  duracionDias: number;
  cantidad: number;
}

export interface Atencion {
  id: string;
  medicoId: string;
  medico: string;
  fechaFirma: string;
  evolucion: string;
  tratamiento: string;
  diagnosticos: { codigoCie10: string; descripcion: string }[];
  notas: { id: string; texto: string; autor: string; registradaEn: string }[];
  recetas: { id: string; estado: 'Pendiente' | 'Dispensada'; emitidaEn: string; items: ItemReceta[] }[];
  ordenes: {
    id: string;
    estado: 'Pendiente' | 'Atendida';
    emitidaEn: string;
    examenes: { codigoExamen: string; descripcion: string; unidad: string | null; valoresReferencia: string | null }[];
    resultados: { codigoExamen: string; valor: string; observacion: string | null }[];
  }[];
}

export interface Historia {
  id: string;
  pacienteId: string;
  numero: string;
  abiertaEn: string;
  antecedentes: { id: string; descripcion: string; autor: string; registradoEn: string }[];
  atenciones: Atencion[];
}

const crear = (ruta: string, cuerpo: unknown) => solicitar<{ id: string }>(`/api/v1/${ruta}`, { metodo: 'POST', cuerpo });

export const consultarHistoria = (pacienteId: string) => solicitar<Historia>(`/api/v1/pacientes/${pacienteId}/historia`);

export const agregarAntecedente = (pacienteId: string, descripcion: string) =>
  crear(`pacientes/${pacienteId}/antecedentes`, { descripcion });

export const registrarAtencion = (
  pacienteId: string,
  datos: { evolucion: string; codigosCie10: string[]; tratamiento: string },
) => crear(`pacientes/${pacienteId}/atenciones`, datos);

export const agregarNota = (atencionId: string, texto: string) => crear(`atenciones/${atencionId}/notas`, { texto });

export const emitirReceta = (atencionId: string, items: Omit<ItemReceta, 'descripcion'>[]) =>
  crear(`atenciones/${atencionId}/recetas`, { items });

export const solicitarExamenes = (atencionId: string, codigosExamen: string[]) =>
  crear(`atenciones/${atencionId}/ordenes`, { codigosExamen });
