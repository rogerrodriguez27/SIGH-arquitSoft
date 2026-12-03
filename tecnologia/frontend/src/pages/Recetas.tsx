import { consultarReceta, dispensarReceta, listarRecetas, type Receta } from '../api/farmacia';
import { Formulario } from '../components/Formulario';
import { ListaPendientes } from '../components/ListaPendientes';

/** Recetas pendientes y dispensación (HU09, RF14). */
export function Recetas() {
  return (
    <ListaPendientes<Receta>
      titulo="Recetas pendientes" vacio="No hay recetas pendientes." accion="Abrir receta"
      listar={listarRecetas} consultar={consultarReceta}
      detalle={(r, alTerminar, alCerrar) => (
        <Formulario
          titulo={`Receta de ${r.paciente}`} boton="Dispensar" alCancelar={alCerrar}
          alEnviar={async () => {
            await dispensarReceta(r.id);
            await alTerminar(`Se dispensó la receta de ${r.paciente}.`);
          }}
        >
          <p>{r.numeroHistoria}{r.documento && ` · Documento ${r.documento}`} · {r.medico}</p>
          <ul>
            {r.items.map((i) => (
              <li key={i.codigoMedicamento}>
                <strong>{i.descripcion}</strong>: {i.cantidad} unidades · {i.dosis}, {i.frecuencia}, {i.duracionDias} días ·{' '}
                <span className={i.stock < i.cantidad ? 'error' : undefined}>Stock: {i.stock}</span>
              </li>
            ))}
          </ul>
        </Formulario>
      )}
    />
  );
}
