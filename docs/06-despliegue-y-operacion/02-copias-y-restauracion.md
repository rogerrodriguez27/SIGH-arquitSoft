# Copias de seguridad y restauración (EQ-07)

## Qué se copia

| Base | Método | Destino |
|---|---|---|
| `sigh_oltp` | pgBackRest: copia completa diaria y archivo continuo del WAL (cada 5 minutos como máximo, `archive_timeout=300`) | S3 en AWS; volumen `copias-postgres` en local |
| `sigh_olap` (hechos y dimensiones) | No se copia: el ETL la reconstruye desde `sigh_oltp` | — |

Se conservan 7 copias completas. Las alertas detectadas y la configuración de Metabase viven en la instancia analítica:
si se pierde, el ETL y el análisis generan de nuevo las alertas vigentes y `configurar-metabase` recrea el tablero, pero
no las alertas antiguas.

## Ver el estado de las copias

Los comandos de esta página se ejecutan en `/opt/sigh/tecnologia`. En local se quita `-f docker-compose.produccion.yml`.

```bash
alias dc='docker compose -f docker-compose.yml -f docker-compose.produccion.yml --env-file ../.env'
```

```bash
dc exec copias pgbackrest info
```

## Restaurar

1. Detener lo que usa la base:

   ```bash
   dc stop api etl alerta copias postgres
   ```

2. Apartar los datos dañados y dejar la carpeta vacía. **Elimina los datos actuales:** hazlo solo si la copia existe
   (paso anterior, `pgbackrest info`).

   ```bash
   dc run --rm --no-deps --user root --entrypoint sh copias -c 'find /var/lib/postgresql/data -mindepth 1 -delete'
   ```

3. Restaurar el último estado disponible:

   ```bash
   dc run --rm --no-deps --entrypoint pgbackrest copias restore
   ```

   Para volver a un momento anterior a un error, agrega `--type=time --target="2026-12-02 10:30:00-05"
   --target-action=promote`.

4. Arrancar. PostgreSQL aplica el WAL y la API queda lista:

   ```bash
   dc up -d
   ```

En un servidor nuevo: crear la pila de AWS, copiar el mismo `.env` con el `S3_BUCKET` anterior, dar a la instancia
permiso sobre ese bucket y empezar en el paso 3. Si el bucket es de una pila anterior, cambia su nombre en la política
del rol.

## Simulacro

```bash
bash tecnologia/operacion/simulacros/restauracion.sh
```

Crea un proyecto Docker aparte, escribe un registro por segundo, apaga PostgreSQL de golpe, borra sus datos, restaura y
compara. Nunca toca los datos del entorno normal.

En el servidor, este otro restaura la última copia de S3 en un contenedor temporal y compara sus datos con los reales. No
interrumpe producción ni escribe en el bucket. Si se registra algo mientras corre, puede informar diferencias: repítelo.

```bash
sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/simulacros/restauracion-s3.sh
```

El resultado medido está en
[05-evidencias-sprint-3.md](../05-validacion-y-evidencias/05-evidencias-sprint-3.md).
