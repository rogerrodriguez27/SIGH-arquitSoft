// Llamadas de Admisión y Triaje (spec 004, HU01 a HU03).
import { solicitar } from './cliente';

export const TIPOS_DOCUMENTO = { Dni: 'DNI', CarneExtranjeria: 'Carné de extranjería', Pasaporte: 'Pasaporte', SinDocumento: 'Sin documento' } as const;
export const SEXOS = { Femenino: 'Femenino', Masculino: 'Masculino', NoEspecificado: 'No especificado' } as const;
export const TIPOS_INGRESO = { ConsultaExterna: 'Consulta externa', Emergencia: 'Emergencia' } as const;
export const PRIORIDADES = { I: 'I – Emergencia', II: 'II – Urgencia mayor', III: 'III – Urgencia menor', IV: 'IV – No urgente' } as const;

export type TipoDocumento = keyof typeof TIPOS_DOCUMENTO;
export type TipoIngreso = keyof typeof TIPOS_INGRESO;
export type Prioridad = keyof typeof PRIORIDADES;

export interface DatosPaciente {
  tipoDocumento: TipoDocumento;
  numeroDocumento: string | null;
  nombres: string;
  apellidoPaterno: string;
  apellidoMaterno: string;
  sexo: keyof typeof SEXOS;
  fechaNacimiento: string | null;
  distrito: string;
  telefono: string | null;
}

export interface Paciente extends DatosPaciente {
  id: string;
  nombreCompleto: string;
  identidadVerificada: boolean;
  numeroHistoria: string;
}

export interface ConsultaIdentidad {
  estado: 'YaRegistrado' | 'Encontrado' | 'NoEncontrado' | 'NoDisponible';
  paciente: Paciente | null;
  identidad: { nombres: string; apellidoPaterno: string; apellidoMaterno: string } | null;
}

export interface Ingreso {
  id: string;
  pacienteId: string;
  paciente: string;
  numeroHistoria: string;
  tipo: TipoIngreso;
  prioridad: Prioridad | null;
  registradoEn: string;
}

export type SignosVitales = Partial<Record<
  'temperatura' | 'frecuenciaCardiaca' | 'frecuenciaRespiratoria' | 'presionSistolica' | 'presionDiastolica' | 'saturacionOxigeno' | 'peso' | 'talla',
  number | null
>>;

export interface Triaje {
  ingresoId: string;
  tipo: TipoIngreso;
  prioridad: Prioridad;
  motivo: string;
  signos: SignosVitales;
  enfermero: string;
  registradoEn: string;
}

const enviar = <T>(ruta: string, cuerpo?: unknown) => solicitar<T>(`/api/v1/${ruta}`, { metodo: 'POST', cuerpo });

// El DNI viaja en el cuerpo, nunca en la URL (FR-009).
export const buscarPacientes = (busqueda: string) => enviar<Paciente[]>('pacientes/buscar', { busqueda });
export const consultarIdentidad = (dni: string) => enviar<ConsultaIdentidad>('pacientes/consulta-identidad', { dni });
export const registrarPaciente = (datos: DatosPaciente, registroManual: boolean) =>
  enviar<Paciente>('pacientes', { ...datos, registroManual });
export const obtenerPaciente = (id: string) => solicitar<Paciente>(`/api/v1/pacientes/${id}`);
export const consultarTriajes = (pacienteId: string) => solicitar<Triaje[]>(`/api/v1/pacientes/${pacienteId}/triajes`);

export const registrarIngreso = (pacienteId: string, tipo: TipoIngreso) => enviar<Ingreso>(`pacientes/${pacienteId}/ingresos`, { tipo });
export const listarPendientesTriaje = () => solicitar<Ingreso[]>('/api/v1/ingresos/pendientes-triaje');
export const listarCola = () => solicitar<Ingreso[]>('/api/v1/ingresos/cola');
export const retirarIngreso = (id: string) => enviar<void>(`ingresos/${id}/retirar`);
export const atenderIngreso = (id: string) => enviar<{ pacienteId: string }>(`ingresos/${id}/atender`);
export const registrarTriaje = (id: string, datos: { signos: SignosVitales; motivo: string; prioridad: Prioridad }) =>
  enviar<void>(`ingresos/${id}/triaje`, datos);
