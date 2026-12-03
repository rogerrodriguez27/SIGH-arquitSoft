# Procesos analíticos (ADR-004, ADR-005): una imagen y dos servicios, "etl" y "alerta".
FROM python:3.13-alpine
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
COPY *.py iniciar.sh ./
RUN chmod +x iniciar.sh
ENTRYPOINT ["./iniciar.sh"]
