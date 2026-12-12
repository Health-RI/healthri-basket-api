# Bruno collection: healthri-basket-api

Smoke and flow tests for a running Basket API. Open this folder in [Bruno](https://www.usebruno.com/)
(Open Collection) and select the `local` environment (`baseUrl` = `http://localhost:8081`).

```bash
docker compose up -d        # start the API (see the root README)
```

## `public/` (no token)

| Request | Expects |
|---|---|
| Swagger spec is served | 200 and the basket paths are listed (API is up) |
| Request without token is rejected | 401 |
| Request with invalid token is rejected | 401 |

The two 401 checks only pass when the API can reach and trust its OpenID authority.
If the API returns **500** for every authenticated route, the OIDC configuration is wrong
(for example an `http://` `OPENID_AUTHORITY` while `OPENID_REQUIRE_HTTPS_METADATA` is `true`).
For the compose Keycloak, see the root README.

## `baskets/` (needs a token)

Create, get, list, add and remove items, clear, rename, archive, restore, delete and a 404
check, run in order (run the folder, do not run requests out of order). The flow creates
its own basket and deletes it at the end.

1. Get an access token for a user whose `sub` claim is a GUID, issued by the authority the API
   is configured with, with `aud` equal to `OPENID_AUDIENCE`. For the compose stack use the
   token command in the root README (user `basket-tester`).
2. In the `local` environment, paste it into the secret variable `token`.
   Without a token the whole folder is skipped.

## `frontend-flow/` (needs a token)

Replays what the catalogue frontend sends: it asks the public discovery API
(`discoveryUrl` in the `local` environment, read-only, no token) for a real dataset id, creates a
basket with `name` and `slug`, adds the dataset with `{ "itemIds": [...] }`, removes it, and deletes
the basket. It uses a fresh slug per run (`catalogue-basket-<timestamp>`) because the API
soft-deletes baskets and keeps their slug reserved. The frontend itself always uses `catalogue-basket`.
Needs internet access for the discovery call.

CLI (optional, needs `@usebruno/cli`), run from this folder:
`bru run public baskets frontend-flow --env local --env-var token=<jwt>`
