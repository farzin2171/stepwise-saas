# Contract: Discovery and signing keys

**Feature**: 002-identity-core | Covers FR-001 – FR-006 | Consumer: any standards-compliant OIDC client

These two endpoints are the public contract of the gateway. Everything else a consumer needs is
reachable from them, which is the point: an API developer configures an address and nothing else.

---

## `GET /.well-known/openid-configuration`

Unauthenticated. Served by IdentityServer; this feature configures its contents rather than writing
the endpoint.

**Response** `200 application/json`. Fields this feature guarantees and tests:

| Field | Value | Note |
|---|---|---|
| `issuer` | Exactly `Identity:Issuer` | Character-for-character identical to the `iss` claim of every token (FR-005). No trailing slash — startup validation guarantees it. |
| `token_endpoint` | `{issuer}/connect/token` | |
| `jwks_uri` | `{issuer}/.well-known/openid-configuration/jwks` | |
| `grant_types_supported` | Includes `client_credentials` | Must **not** include `authorization_code`, `implicit`, `password` or `refresh_token` (FR-007) |
| `scopes_supported` | Includes `platform.api` | |
| `token_endpoint_auth_methods_supported` | Includes `client_secret_basic` and `client_secret_post` | |
| `id_token_signing_alg_values_supported` | Includes `RS256` | |

**Not asserted**: the full field set. IdentityServer emits more than this and may emit more again
after an upgrade; asserting the whole document would turn every package bump into a test failure
that teaches nothing. The tests assert the fields above and the absence of the forbidden grant
types.

---

## `GET /.well-known/openid-configuration/jwks`

Unauthenticated.

**Response** `200 application/json`:

```json
{ "keys": [ { "kty": "RSA", "use": "sig", "kid": "…", "alg": "RS256", "n": "…", "e": "…" } ] }
```

| Rule | Why |
|---|---|
| At least one key (FR-003) | A key set that is syntactically valid and empty passes a careless test and fails every consumer. |
| Every key carries `kid` and `alg` | Validators select by `kid`; without it, key rollover in feature 004 breaks silently. |
| No `d`, `p`, `q`, `dp`, `dq`, `qi` field on any key (FR-004) | Those are private RSA components. Their presence would be a key disclosure, so the test asserts their absence explicitly rather than trusting the library. |

---

## Issuer validation (startup, not an endpoint)

The gateway refuses to serve traffic when `Identity:Issuer` is not an absolute URI with a lowercase
scheme and host, no trailing slash, no query and no fragment (FR-006).

| Input | Result |
|---|---|
| `https://localhost:5001` | Accepted |
| `https://localhost:5001/` | **Refused** — trailing slash |
| `https://LocalHost:5001` | **Refused** — non-lowercase host |
| `HTTPS://localhost:5001` | **Refused** — non-lowercase scheme |
| `https://localhost:5001?x=1` | **Refused** — query |
| `localhost:5001` | **Refused** — not absolute |
| missing or empty | **Refused** — required |

The failure message names the setting (`Identity:Issuer`), the offending value and the rule broken.
A refusal is fatal: the process does not start serving. This is the deliberate counterpart to an
unreachable database, which is *not* fatal — see [health.md](health.md).

**A valid issuer that simply does not match the address callers use is not detectable here** and the
gateway does not try. It publishes what it was told; the mismatch appears as a validation failure in
the calling API. The chapter shows that failure on purpose.
