-- Datamart sigh_olap (ADR-004, spec 007 D2). Se puede ejecutar varias veces. Sin datos que identifiquen al paciente.
CREATE SCHEMA IF NOT EXISTS dw;

CREATE TABLE IF NOT EXISTS dw.dim_tiempo (
    fecha date PRIMARY KEY,
    anio smallint NOT NULL,
    trimestre smallint NOT NULL,
    mes smallint NOT NULL,
    semana_inicio date NOT NULL
);

CREATE TABLE IF NOT EXISTS dw.dim_diagnostico (
    codigo_cie10 varchar(20) PRIMARY KEY,
    descripcion varchar(200) NOT NULL,
    categoria varchar(3) NOT NULL
);

CREATE TABLE IF NOT EXISTS dw.dim_zona (
    distrito varchar(60) PRIMARY KEY
);

CREATE TABLE IF NOT EXISTS dw.hecho_diagnostico (
    fecha date NOT NULL REFERENCES dw.dim_tiempo,
    codigo_cie10 varchar(20) NOT NULL REFERENCES dw.dim_diagnostico,
    distrito varchar(60) NOT NULL REFERENCES dw.dim_zona,
    sexo varchar(20) NOT NULL,
    grupo_edad varchar(10) NOT NULL,
    casos integer NOT NULL CHECK (casos > 0),
    PRIMARY KEY (fecha, codigo_cie10, distrito, sexo, grupo_edad)
);

CREATE TABLE IF NOT EXISTS dw.hecho_ingreso (
    fecha date NOT NULL REFERENCES dw.dim_tiempo,
    tipo varchar(20) NOT NULL,
    prioridad smallint NOT NULL,            -- 0: sin triaje
    ingresos integer NOT NULL,
    atendidos integer NOT NULL,
    retirados integer NOT NULL,
    minutos_espera integer NOT NULL,        -- suma de los atendidos, desde el ingreso hasta la atención
    PRIMARY KEY (fecha, tipo, prioridad)
);

CREATE TABLE IF NOT EXISTS dw.hecho_medicamento (
    fecha date NOT NULL REFERENCES dw.dim_tiempo,
    codigo varchar(20) NOT NULL,
    descripcion varchar(400) NOT NULL,
    unidades integer NOT NULL,
    PRIMARY KEY (fecha, codigo)
);

CREATE TABLE IF NOT EXISTS dw.hecho_examen (
    fecha date NOT NULL REFERENCES dw.dim_tiempo,
    codigo varchar(20) NOT NULL,
    descripcion varchar(200) NOT NULL,
    solicitados integer NOT NULL,
    PRIMARY KEY (fecha, codigo)
);

CREATE TABLE IF NOT EXISTS dw.alertas (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    codigo_cie10 varchar(20) NOT NULL REFERENCES dw.dim_diagnostico,
    distrito varchar(60) NOT NULL REFERENCES dw.dim_zona,
    semana_inicio date NOT NULL,
    casos integer NOT NULL,
    promedio numeric(10, 2) NOT NULL,
    umbral numeric(10, 2) NOT NULL,
    detectada_en timestamptz NOT NULL DEFAULT now(),
    notificada_en timestamptz,
    UNIQUE (codigo_cie10, distrito, semana_inicio)
);

CREATE TABLE IF NOT EXISTS dw.control_etl (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    desde date NOT NULL,
    inicio timestamptz NOT NULL,
    fin timestamptz NOT NULL DEFAULT clock_timestamp(),
    filas integer NOT NULL
);

GRANT USAGE ON SCHEMA dw TO sigh_alerta, sigh_lectura;
GRANT SELECT ON ALL TABLES IN SCHEMA dw TO sigh_alerta, sigh_lectura;
GRANT INSERT ON dw.alertas TO sigh_alerta;
GRANT UPDATE (notificada_en) ON dw.alertas TO sigh_alerta;
