-- Usuario del ETL en sigh_oltp: solo lee las columnas que necesita (spec 007, FR-002). Nunca nombres, documentos,
-- evolución, tratamiento, notas, motivos de consulta ni resultados.
GRANT USAGE ON SCHEMA hce, admision, farmacia TO sigh_etl;
GRANT SELECT (id, paciente_id) ON hce.historias_clinicas TO sigh_etl;
GRANT SELECT (id, historia_clinica_id, registrada_en) ON hce.atenciones TO sigh_etl;
GRANT SELECT (atencion_id, codigo_cie10, descripcion) ON hce.atencion_diagnosticos TO sigh_etl;
GRANT SELECT (id, emitida_en) ON hce.ordenes TO sigh_etl;
GRANT SELECT (orden_id, codigo_examen, descripcion) ON hce.orden_examenes TO sigh_etl;
GRANT SELECT (id, sexo, fecha_nacimiento, distrito) ON admision.pacientes TO sigh_etl;
GRANT SELECT (id, tipo, estado, prioridad, registrado_en, cerrado_en) ON admision.ingresos TO sigh_etl;
GRANT SELECT (id, registrada_en) ON farmacia.dispensaciones TO sigh_etl;
GRANT SELECT (dispensacion_id, codigo_medicamento, cantidad) ON farmacia.dispensacion_salidas TO sigh_etl;
GRANT SELECT (codigo, descripcion) ON farmacia.medicamentos TO sigh_etl;
ALTER ROLE sigh_etl SET default_transaction_read_only = on;
