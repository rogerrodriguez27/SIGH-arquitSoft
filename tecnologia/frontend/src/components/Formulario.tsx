import { useState, type FormEvent, type ReactNode } from 'react';
import { mensajeDe } from './BuscadorCatalogo';

interface Props {
  titulo: string;
  boton?: string;
  alEnviar: () => Promise<void>;
  alCancelar: () => void;
  children: ReactNode;
}

/** Formulario con su error. Se envía una sola vez aunque se haga doble clic: lo clínico no puede eliminarse (RN-04). */
export function Formulario({ titulo, boton = 'Guardar', alEnviar, alCancelar, children }: Props) {
  const [error, setError] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);

  const enviar = async (evento: FormEvent) => {
    evento.preventDefault();
    setEnviando(true);
    setError(null);
    try {
      await alEnviar();
    } catch (e) {
      setError(mensajeDe(e));
      setEnviando(false);
    }
  };

  return (
    <form onSubmit={enviar} className="panel" aria-label={titulo}>
      <h2>{titulo}</h2>
      {children}
      {error && <p role="alert" className="error">{error}</p>}
      <div className="acciones">
        <button type="submit" disabled={enviando}>{boton}</button>
        <button type="button" onClick={alCancelar}>Cancelar</button>
      </div>
    </form>
  );
}
