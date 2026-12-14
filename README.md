# healthri-basket-api

## Testing the API

To test the API:

1. Run the application:
   ```bash
   docker compose up -d
   ```

2. Access the Swagger UI at: `http://localhost:8080/swagger`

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

## Dependency updates

Dependabot opens one grouped pull request per week for minor and patch updates (see `.github/dependabot.yml`).

The project stays on the .NET 10 LTS release. Major-version updates of the packages that follow the .NET version (`Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore*`, `Microsoft.Bcl.*` and `Npgsql.EntityFrameworkCore.PostgreSQL`) are ignored in `dependabot.yml`.

When moving to the next LTS release (.NET 12), remove those `ignore` rules, change `TargetFramework` and the Docker and CI .NET versions, then update the packages together.

GitHub's documentation says options marked for security updates, including `ignore`, also change how Dependabot creates security update pull requests. A security fix that exists only in a new major version might therefore not get a pull request. The Dependabot alerts in the repository's Security tab are still raised, so check them when upgrading packages.
