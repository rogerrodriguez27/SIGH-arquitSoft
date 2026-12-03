#!/bin/sh
# Copias de sigh_oltp: una completa al día; los cambios los archiva PostgreSQL de forma continua (EQ-07).
set -u
until pg_isready -q; do sleep 2; done
pgbackrest stanza-create || exit 1
while true; do
    # Si la última copia completa tiene menos de un día, espera: un reinicio del contenedor no repite la copia.
    ultima=$(pgbackrest info --output=json | sed -n 's/.*"timestamp":{"start":[0-9]*,"stop":\([0-9]*\)}.*/\1/p')
    if [ -z "$ultima" ] || [ $(($(date +%s) - ultima)) -ge 86400 ]; then
        if pgbackrest --type=full backup; then echo "Copia completa terminada"; else echo "ERROR: falló la copia"; sleep 300; continue; fi
    fi
    sleep 900
done
