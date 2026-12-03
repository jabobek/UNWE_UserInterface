FROM python:3.12-slim

WORKDIR /app

RUN pip install --no-cache-dir pymssql==2.3.1 bcrypt==4.2.1

COPY init_db.py /app/init_db.py

CMD ["python", "/app/init_db.py"]
