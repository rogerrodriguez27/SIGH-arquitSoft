import { useState } from 'react';
import { consultarOrden, listarOrdenes, registrarResultados, type Orden } from '../api/farmacia';
import { Formulario } from '../components/Formulario';
import { ListaPendientes } from '../components/ListaPendientes';

/** Órdenes de laboratorio y registro de resultados (HU10, RF15). */
export function Laboratorio() {
  return (
    <ListaPendientes<Orden>
      titulo="Órdenes de laboratorio" vacio="No hay órdenes pendientes." accion="Abrir orden"
      listar={listarOrdenes} consultar={consultarOrden}
      detalle={(o, alTerminar, alCerrar) => <FormularioResultados key={o.id} orden={o} alTerminar={alTerminar} alCerrar={alCerrar} />}
    />
  );
}

function FormularioResultados({ orden, alTerminar, alCerrar }: {
  orden: Orden;
  alTerminar: (aviso: string) => Promise<void>;
  alCerrar: () => void;
}) {
  const [valores, setValores] = useState<Record<string, { valor: string; observacion: string }>>({});
  const de = (codigo: string) => valores[codigo] ?? { valor: '', observacion: '' };
  const cambiar = (codigo: string, cambio: Partial<{ valor: string; observacion: string }>) =>
    setValores({ ...valores, [codigo]: { ...de(codigo), ...cambio } });

  return (
    <Formulario
      titulo={`Orden de ${orden.paciente}`} boton="Registrar resultados" alCancelar={alCerrar}
      alEnviar={async () => {
        await registrarResultados(orden.id, orden.examenes.map((e) => ({
          codigoExamen: e.codigoExamen, valor: de(e.codigoExamen).valor, observacion: de(e.codigoExamen).observacion || null,
        })));
        await alTerminar('Los resultados quedaron en la historia clínica.');
      }}
    >
      <p>{orden.numeroHistoria}{orden.documento && ` · Documento ${orden.documento}`} · {orden.medico}</p>
      <p>Después de registrarlos, los resultados no pueden modificarse.</p>
      {orden.examenes.map((e) => (
        <fieldset key={e.codigoExamen}>
          <legend>{e.descripcion}{e.valoresReferencia && ` (referencia: ${e.valoresReferencia})`}</legend>
          <label>
            Resultado{e.unidad && ` (${e.unidad})`}
            <input required maxLength={500} value={de(e.codigoExamen).valor} onChange={(x) => cambiar(e.codigoExamen, { valor: x.target.value })} />
          </label>
          <label>
            Observación
            <input maxLength={1000} value={de(e.codigoExamen).observacion} onChange={(x) => cambiar(e.codigoExamen, { observacion: x.target.value })} />
          </label>
        </fieldset>
      ))}
    </Formulario>
  );
}
