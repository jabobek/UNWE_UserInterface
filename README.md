# Bill of Materials


## Start

1. Copy the environment template:

   ```bash
   cp .env.example .env
   ```

2. Build and start all containers:

   ```bash
   docker compose up --build
   ```

3. Open the application:
   - **Frontend**: `http://localhost:3000`
   - **API Gateway**: `http://localhost:8080` (configured by `GATEWAY_PORT` in `.env`)

## Default Accounts

- **Administrator**: `admin@bom.local` / `12345678`
- **User**: `user@bom.local` / `12345678`
