import { useState } from 'react';
import { buscarCatalogo, type ElementoCatalogo, type TipoCatalogo } from '../api/catalogos';
import { ErrorApi } from '../api/cliente';

export const mensajeDe = (e: unknown) =>
  e instanceof ErrorApi ? (e.detalle ?? e.titulo) : 'No se pudo conectar con el sistema.';

interface Props {
  tipo: TipoCatalogo;
  etiqueta: string;
  alElegir: (elemento: ElementoCatalogo) => void;
}

/** Busca en un catálogo y entrega el elemento elegido. Solo muestra elementos activos. */
export function BuscadorCatalogo({ tipo, etiqueta, alElegir }: Props) {
  const [texto, setTexto] = useState('');
  const [opciones, setOpciones] = useState<ElementoCatalogo[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const buscar = async () => {
    try {
      setOpciones((await buscarCatalogo(tipo, texto, { tamano: 20 })).elementos);
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  };

  const elegir = (elemento: ElementoCatalogo) => {
    alElegir(elemento);
    setTexto('');
    setOpciones(null);
  };

  return (
    <div className="buscador">
      <label>
        {etiqueta}
        <input
          placeholder="Código o descripción"
          value={texto}
          maxLength={100}
          onChange={(e) => {
            setTexto(e.target.value);
            setOpciones(null);                         // los resultados eran del texto anterior
          }}
          onKeyDown={(e) => {
            if (e.key !== 'Enter') return;
            e.preventDefault();                       // Enter busca; no envía el formulario que lo contiene
            void buscar();
          }}
        />
      </label>
      <button type="button" onClick={buscar}>Buscar</button>
      {error && <p role="alert" className="error">{error}</p>}
      {opciones && (
        <ul aria-label={`Resultados de ${etiqueta}`}>
          {opciones.map((o) => (
            <li key={o.codigo}>
              <button type="button" onClick={() => elegir(o)}>
                {o.codigo} · {[o.descripcion, o.concentracion, o.presentacion].filter(Boolean).join(' ')}
              </button>
            </li>
          ))}
          {opciones.length === 0 && <li>Sin coincidencias. Pruebe con menos letras o con otra palabra.</li>}
        </ul>
      )}
    </div>
  );
}
