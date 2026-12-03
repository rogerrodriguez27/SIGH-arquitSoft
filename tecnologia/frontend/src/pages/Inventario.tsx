import { useCallback, useEffect, useState } from 'react';
import type { ElementoCatalogo } from '../api/catalogos';
import { cambiarStockMinimo, listarInventario, registrarLote, type Medicamento } from '../api/farmacia';
import { BuscadorCatalogo, mensajeDe } from '../components/BuscadorCatalogo';
import { Formulario } from '../components/Formulario';

/** Inventario de medicamentos: lotes, stock mínimo y vencimientos (HU08, RF12, RF13). */
export function Inventario() {
  const [lista, setLista] = useState<Medicamento[]>([]);
  const [formulario, setFormulario] = useState<Medicamento | 'lote' | null>(null);
  const [mensaje, setMensaje] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setLista(await listarInventario());
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, []);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  const terminar = async (aviso: string) => {
    setMensaje(aviso);
    setFormulario(null);
    await cargar();
  };

  return (
    <main className="contenido">
      <h1>Inventario de medicamentos</h1>
      {mensaje && <p role="status" className="aviso">{mensaje}</p>}
      {error && <p role="alert" className="error">{error}</p>}
      <button type="button" onClick={() => setFormulario('lote')}>Registrar lote</button>
      {formulario === 'lote' && <FormularioLote alTerminar={terminar} alCancelar={() => setFormulario(null)} />}
      {formulario && formulario !== 'lote' && (
        <FormularioMinimo key={formulario.codigo} medicamento={formulario} alTerminar={terminar} alCancelar={() => setFormulario(null)} />
      )}
      <table>
        <thead><tr><th>Código</th><th>Medicamento</th><th>Stock</th><th>Mínimo</th><th>Lotes</th><th>Acciones</th></tr></thead>
        <tbody>
          {lista.map((m) => (
            <tr key={m.codigo}>
              <td>{m.codigo}</td>
              <td>{m.descripcion}</td>
              <td>{m.stock}{m.stockBajo && <strong className="error"> Stock bajo</strong>}</td>
              <td>{m.stockMinimo}</td>
              <td>
                {m.lotes.map((l) => (
                  <div key={l.id}>
                    {l.numero}: {l.disponible} · vence {l.vencimiento}
                    {(l.vencido || l.porVencer) && <strong className="error"> {l.vencido ? 'Vencido' : 'Por vencer'}</strong>}
                  </div>
                ))}
              </td>
              <td><button type="button" onClick={() => setFormulario(m)}>Cambiar mínimo</button></td>
            </tr>
          ))}
        </tbody>
      </table>
      {lista.length === 0 && <p className="vacio">El inventario está vacío.</p>}
    </main>
  );
}

interface Props {
  alTerminar: (aviso: string) => Promise<void>;
  alCancelar: () => void;
}

function FormularioLote({ alTerminar, alCancelar }: Props) {
  const [medicamento, setMedicamento] = useState<ElementoCatalogo | null>(null);
  const [numero, setNumero] = useState('');
  const [vencimiento, setVencimiento] = useState('');
  const [cantidad, setCantidad] = useState(1);

  return (
    <Formulario
      titulo="Registrar lote" alCancelar={alCancelar}
      alEnviar={async () => {
        await registrarLote({ codigoMedicamento: medicamento?.codigo ?? '', numero, vencimiento, cantidad });
        await alTerminar('Se registró el lote.');
      }}
    >
      <BuscadorCatalogo tipo="medicamentos" etiqueta="Medicamento" alElegir={setMedicamento} />
      <p>{medicamento ? `${medicamento.codigo} ${medicamento.descripcion}` : 'Busque y elija el medicamento.'}</p>
      <label>Número de lote<input required maxLength={40} value={numero} onChange={(e) => setNumero(e.target.value)} /></label>
      <label>Vencimiento<input required type="date" value={vencimiento} onChange={(e) => setVencimiento(e.target.value)} /></label>
      <label>Cantidad<input required type="number" min={1} max={1000000} value={cantidad} onChange={(e) => setCantidad(Number(e.target.value))} /></label>
    </Formulario>
  );
}

function FormularioMinimo({ medicamento, alTerminar, alCancelar }: Props & { medicamento: Medicamento }) {
  const [minimo, setMinimo] = useState(medicamento.stockMinimo);
  return (
    <Formulario
      titulo={`Stock mínimo de ${medicamento.descripcion}`} alCancelar={alCancelar}
      alEnviar={async () => {
        await cambiarStockMinimo(medicamento.codigo, minimo);
        await alTerminar('Se cambió el stock mínimo.');
      }}
    >
      <label>Stock mínimo<input required type="number" min={0} max={100000} value={minimo} onChange={(e) => setMinimo(Number(e.target.value))} /></label>
    </Formulario>
  );
}
