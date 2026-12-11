# healthri-basket-api

## Testing the API

To test the API:

1. Create your environment file from the template:
   ```bash
   cp .env.example .env
   ```
   Set `OPENID_AUTHORITY`, `OPENID_ISSUER` and `OPENID_AUDIENCE` in `.env`. All three are required, otherwise the API exits at startup. The API requires an HTTPS authority (`RequireHttpsMetadata` is enabled), so point them at an HTTPS Keycloak/IdP. The Keycloak in `docker-compose.yaml` only serves plain HTTP on `http://localhost:8080`. `OPENID_AUDIENCE` must match the `aud` claim of your access tokens.

2. Run the application:
   ```bash
   docker compose up -d
   ```

   | Service | URL |
   |---|---|
   | API / Swagger UI | `http://localhost:8081/swagger` |
   | Keycloak | `http://localhost:8080` |
   | pgweb (PostgreSQL browser) | `http://localhost:8082` |
   | PostgreSQL | `localhost:5432` |

3. User UUIDs follow the structure: `00000000-0000-0000-0000-000000000001`

## Creating a New Basket

To create a new basket, use the POST endpoint:

**Endpoint:** `POST /api/v1/baskets/{userUuid}`

The payload is just the name you want to give the basket.

**Example payload:**
```json
"My Sample Basket"
```

**Complete example:**
```bash
curl -X POST "http://localhost:8080/api/v1/baskets/00000000-0000-0000-0000-000000000001" \
  -H "Content-Type: application/json" \
  -d '"My Sample Basket"'
```

## Deployment

Deployment is handled through GitHub Actions and Azure Container Apps.

See [DEPLOYMENT.md](DEPLOYMENT.md) for the exact workflow, required secrets, and direct script invocation.
