# healthri-basket-api

## Testing the API

To test the API:

1. Create your environment file from the template:
   ```bash
   cp .env.example .env
   ```
   `GSS Encryption Mode=Disable` in `DB_CONNECTION_STRING` stops the PostgreSQL driver from probing for Kerberos (GSS) encryption. The runtime image has no `libgssapi` on purpose (smaller, and the API does not use Kerberos), so without this option the log shows `Cannot load library libgssapi_krb5.so.2`. That message is harmless and can be ignored if you leave the option out.

   Set `OPENID_AUTHORITY`, `OPENID_ISSUER` and `OPENID_AUDIENCE` in `.env`. All three are required, otherwise the API exits at startup. `OPENID_AUDIENCE` must match the `aud` claim of your access tokens, and `OPENID_ISSUER` the `iss` claim.

   `OPENID_REQUIRE_HTTPS_METADATA` (default `true`) makes the API insist on an HTTPS authority. The Keycloak in `docker-compose.yaml` only serves plain HTTP, so for it set `OPENID_REQUIRE_HTTPS_METADATA=false` together with:

   ```
   OPENID_AUTHORITY=http://keycloak:8080/realms/health-ri
   OPENID_ISSUER=http://localhost:8080/realms/health-ri
   OPENID_AUDIENCE=basket-api
   ```

   The authority is the address the API container uses (`keycloak` is the compose service); the issuer is what appears in tokens fetched from your host (`localhost`). Never set it to `false` against a deployed environment.

   The compose Keycloak imports a local `health-ri` realm (`keycloak/health-ri-realm.json`) with the same clients as the deployed environments: `basket-api` (token audience) and `catalogue-vue` (its tokens carry `aud=basket-api`). It also has a test user `basket-tester` / `basket-tester` whose `sub` is a GUID. Get a token with:

   ```bash
   curl -s -X POST http://localhost:8080/realms/health-ri/protocol/openid-connect/token \
     -d grant_type=password -d client_id=catalogue-vue -d username=basket-tester -d password=basket-tester
   ```

2. Run the application:
   ```bash
   docker compose up -d
   ```

   The first start on an empty database takes about 2.5 minutes: Keycloak imports the local realm and compose only starts the API once Keycloak and PostgreSQL are healthy (on Apple Silicon Keycloak also runs emulated). Later starts take under a minute. Check progress with `docker compose ps`.

   | Service | URL |
   |---|---|
   | API / Swagger UI | `http://localhost:8081/swagger` |
   | OpenAPI spec (JSON) | `http://localhost:8081/swagger/v1/swagger.json` |
   | Keycloak | `http://localhost:8080` |
   | pgweb (PostgreSQL browser) | `http://localhost:8082` |
   | PostgreSQL | `localhost:5432` |

   > **Already have a local database from the older compose file?** It keeps working: the stack still uses PostgreSQL 18 and the same `pg18data` volume, so your baskets are kept. The new `keycloak` database is only created when the volume is empty, so on an existing volume create it once, then start the stack again:
   >
   > ```bash
   > docker compose exec -T db psql -U test -d postgres -c "CREATE DATABASE keycloak;"
   > docker compose up -d
   > ```

3. The API identifies the user from the `sub` claim of the access token, which must be a GUID (the local test user `basket-tester` has `00000000-0000-0000-0000-000000000001`). There is no user id in the URL.

4. Run the Bruno tests ([`bruno/`](bruno/README.md)) for a quick end-to-end check. Wait until `docker compose ps` shows Keycloak as healthy, then from the repository root:
   ```bash
   npm install -g @usebruno/cli      # once
   cd bruno
   TOKEN=$(curl -s -X POST http://localhost:8080/realms/health-ri/protocol/openid-connect/token \
     -d grant_type=password -d client_id=catalogue-vue -d username=basket-tester -d password=basket-tester \
     | sed -E 's/.*"access_token":"([^"]+)".*/\1/')
   bru run public baskets frontend-flow --env local --env-var token="$TOKEN"
   ```
   All requests should pass (28 requests). Tokens expire after about 5 minutes, so fetch a new one for each run. The `frontend-flow` folder calls the public discovery API, so it needs internet access. To use the Bruno app instead of the CLI, see [`bruno/README.md`](bruno/README.md).

## Debugging against a deployed Keycloak (test / acc)

The API only needs `OPENID_AUTHORITY`, `OPENID_ISSUER` and `OPENID_AUDIENCE` to find its identity provider, so you can run it locally against the Keycloak of a deployed environment instead of the compose one. A deployed authority is HTTPS, which also avoids the `RequireHttpsMetadata` limit of the compose Keycloak.

| Environment | `OPENID_AUTHORITY` and `OPENID_ISSUER` | `OPENID_AUDIENCE` |
|---|---|---|
| test | `https://keycloak-test.healthdata.nl/realms/health-ri` | `basket-api` |
| acc | `https://keycloak-acc.healthdata.nl/realms/health-ri` | `basket-api` |

(Values from `healthri-infra-as-code`. For acc, the deployed API's `OPENID_ISSUER` is currently `https://keycloak-acc.healthdata.nl/realms/`, without the realm. That is a known inconsistency there; locally use the full realm URL above, because it is what the token's `iss` claim contains.)

1. Create an env file per target. `.env.*` files are git-ignored (except `.env.example`), so they are never committed:

   ```bash
   cp .env.example .env.acc    # then set the three OPENID_* values from the table
   ```

   Keep `DB_CONNECTION_STRING` pointing at the local `db` container.

2. Start only the API and its database, with that env file, and skip the local Keycloak:

   ```bash
   ENV_FILE=.env.acc docker compose up -d --wait db
   ENV_FILE=.env.acc docker compose up -d --no-deps healthri-basket-api
   ```

   The first command waits until the database is healthy. Using `--no-deps` alone would skip that wait, and the API would exit if it started before PostgreSQL accepts connections.

   Without `ENV_FILE` the default `.env` is used. Switch back to the local Keycloak with a plain `docker compose up -d`.

3. Get an access token from that environment and paste it into Swagger (Authorize) or the Bruno `token` variable. The token must come from the `catalogue-vue` client (its tokens carry `aud=basket-api`), and its `iss` must equal `OPENID_ISSUER`.
   - The real `catalogue-vue` client has no password login and its redirect URIs do not include `localhost`: test allows `https://healthricatalogue.acceptance.betawerk.eu/*`, acc allows `https://healthricatalogue.staging.betawerk.eu/*` and `https://healthri-catalogue.dev.bw:8443/*`. A browser login started from `localhost` is therefore rejected.
   - Practical option: log in to the catalogue frontend of that environment and copy the access token from the browser developer tools. Allowing `localhost` as a redirect URI would need a change in `healthri-infra-as-code`.
   - Access tokens are short-lived, so refresh the token when you get 401.

Use test or acc only. Do not point local development at production: tokens there belong to real users.

## Creating a New Basket

All endpoints under `/api/v1/baskets` require a bearer token.

**Endpoint:** `POST /api/v1/baskets`

**Example payload:** `name` is required; `isDefault` and `slug` are optional.
```json
{ "name": "My Sample Basket", "isDefault": false }
```

**Complete example** (with `$TOKEN` from the token command above):
```bash
curl -X POST "http://localhost:8081/api/v1/baskets" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"name": "My Sample Basket", "isDefault": false}'
```

## Adding datasets to a basket

The items are dataset ids: the `id` field of a result from the discovery API, for example `POST https://api.healthdata.nl/discovery/api/v1/datasets/search` with `{ "query": "", "start": 0, "rows": 3, "facets": [] }`. The basket API does not check that the ids exist.

**Endpoint:** `POST /api/v1/baskets/{slug}/items`

**Example payload:**
```json
{
  "itemIds": [
    "8ed04784-9301-452f-9f74-527afa3b2453",
    "61f466e6-831f-4ad2-82a0-7357d8495411"
  ]
}
```

**Complete example** (basket slug `my-sample-basket`, `$TOKEN` as above):
```bash
curl -X POST "http://localhost:8081/api/v1/baskets/my-sample-basket/items" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"itemIds": ["8ed04784-9301-452f-9f74-527afa3b2453", "61f466e6-831f-4ad2-82a0-7357d8495411"]}'
```

Remove one item with `DELETE /api/v1/baskets/my-sample-basket/items/8ed04784-9301-452f-9f74-527afa3b2453`, or all items with `DELETE /api/v1/baskets/my-sample-basket/items`.

## Reading, renaming, archiving and deleting baskets

Set up once (`$TOKEN` as above). The examples use the basket `my-sample-basket` and one of the dataset ids from the previous section:

```bash
BASKETS=http://localhost:8081/api/v1/baskets
AUTH="Authorization: Bearer $TOKEN"
```

| Operation | Request | Success |
|---|---|---|
| List my baskets | `curl "$BASKETS/users" -H "$AUTH"` | 200 |
| Get one basket | `curl "$BASKETS/my-sample-basket" -H "$AUTH"` | 200 (404 if unknown) |
| Rename | `curl -X PUT "$BASKETS/my-sample-basket/rename" -H "$AUTH" -H "Content-Type: application/json" -d '"Renamed basket"'` | 200 |
| Archive | `curl -X POST "$BASKETS/my-sample-basket/archive" -H "$AUTH"` | 200 |
| Restore | `curl -X POST "$BASKETS/my-sample-basket/restore" -H "$AUTH"` | 200 |
| Remove one item | `curl -X DELETE "$BASKETS/my-sample-basket/items/8ed04784-9301-452f-9f74-527afa3b2453" -H "$AUTH"` | 200 |
| Clear all items | `curl -X DELETE "$BASKETS/my-sample-basket/items" -H "$AUTH"` | 200 |
| Delete the basket | `curl -X DELETE "$BASKETS/my-sample-basket" -H "$AUTH"` | 204 |

Things to know:
- The rename body is a bare JSON string (`'"Renamed basket"'`), not an object.
- **Rename changes the slug.** It is derived from the new name (`renamed-basket`), and the old slug then returns 404. Read the new slug from `GET $BASKETS/users`.
- A basket has a `status`: `0` active, `1` archived, `2` deleted.
- Deleting is a soft delete. The basket stays in the list and in `GET` with `status` 2, and its slug stays reserved, so creating another basket with the same name gives a slug with a suffix (`my-sample-basket-1`).
- The default basket (`isDefault: true`) cannot be deleted.
- **Swagger UI** (`http://localhost:8081/swagger`) lists every endpoint with its schemas and response codes, and you can try calls there: click *Authorize*, paste the access token, then use *Try it out*.
- **OpenAPI document** (`http://localhost:8081/swagger/v1/swagger.json`) is the machine-readable spec, for importing into tools or generating clients. It is generated from the code and needs no token. API Management imports the deployed API from the same path (`/swagger/v1/swagger.json`).

## Deployment

Deployment is handled through GitHub Actions and Azure Container Apps.

See [DEPLOYMENT.md](DEPLOYMENT.md) for the exact workflow, required secrets, and direct script invocation.

## Dependency updates

Dependabot opens one grouped pull request per week for minor and patch updates (see `.github/dependabot.yml`).

The project stays on the .NET 10 LTS release. Major-version updates of the packages that follow the .NET version (`Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore*`, `Microsoft.Bcl.*` and `Npgsql.EntityFrameworkCore.PostgreSQL`) are ignored in `dependabot.yml`.

When moving to the next LTS release (.NET 12), remove those `ignore` rules, change `TargetFramework` and the Docker and CI .NET versions, then update the packages together.

GitHub's documentation says options marked for security updates, including `ignore`, also change how Dependabot creates security update pull requests. A security fix that exists only in a new major version might therefore not get a pull request. The Dependabot alerts in the repository's Security tab are still raised, so check them when upgrading packages.
