# Bruno collection: healthri-basket-api

Smoke and flow tests for a running Basket API: `public/` (no token), `baskets/` (all endpoints) and
`frontend-flow/` (the calls the catalogue frontend makes). Needs the stack from the root README
(`docker compose up -d`, wait until Keycloak is healthy).

## How to run

**Bruno CLI** (`npm install -g @usebruno/cli`), from this folder:

```bash
TOKEN=$(curl -s -X POST http://localhost:8080/realms/health-ri/protocol/openid-connect/token \
  -d grant_type=password -d client_id=catalogue-vue -d username=basket-tester -d password=basket-tester \
  | sed -E 's/.*"access_token":"([^"]+)".*/\1/')
bru run public baskets frontend-flow --env local --env-var token="$TOKEN"
```

Run one folder only by naming just that folder, for example `bru run public --env local`
(`public` needs no token).

**Bruno app:**
1. Open Bruno, choose *Open Collection* and select this `bruno/` folder.
2. Select the `local` environment (`baseUrl` = `http://localhost:8081`).
3. Get a token with the `curl` command above (without the `sed` part, copy the `access_token` value)
   and paste it into the secret variable `token` of the `local` environment.
4. Right-click a folder and choose *Run*. Run whole folders; the requests depend on each other.

Tokens expire after about 5 minutes; fetch a new one when you get 401.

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

Needs a token for a user whose `sub` claim is a GUID, issued by the authority the API is
configured with, with `aud` equal to `OPENID_AUDIENCE` (see *How to run*; the compose Keycloak user is
`basket-tester`). Without a token the whole folder is skipped.

## `frontend-flow/` (needs a token)

Replays what the catalogue frontend sends: it asks the public discovery API
(`discoveryUrl` in the `local` environment, read-only, no token) for a real dataset id, creates a
basket with `name` and `slug`, adds the dataset, removes it, and deletes the basket. The add request body
is the same as the one in the root README, with the id taken from the search:

```json
{ "itemIds": ["8ed04784-9301-452f-9f74-527afa3b2453"] }
```

It uses a fresh slug per run (`catalogue-basket-<timestamp>`) because the API
soft-deletes baskets and keeps their slug reserved. The frontend itself always uses `catalogue-basket`.
Needs internet access for the discovery call.
