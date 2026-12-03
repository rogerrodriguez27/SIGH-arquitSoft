# PostgreSQL 17 con pgBackRest (spec 008, D3). Misma base que postgres:17, compatible con los datos existentes.
FROM postgres:17
RUN apt-get update && apt-get install -y --no-install-recommends pgbackrest ca-certificates && rm -rf /var/lib/apt/lists/* \
    && install -d -o postgres -g postgres /var/lib/pgbackrest /var/spool/pgbackrest
COPY copias.sh /usr/local/bin/copias.sh
RUN chmod +x /usr/local/bin/copias.sh
