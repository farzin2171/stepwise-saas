# Contract: Token endpoint

**Feature**: 002-identity-core | Covers FR-007 – FR-013 | Consumer: a machine client

## `POST /connect/token`

`Content-Type: application/x-www-form-urlencoded`. Implemented by IdentityServer; this feature
configures it and asserts its behaviour.

**Request**

| Parameter | Value |
|---|---|
| `grant_type` | `client_credentials` — the only grant enabled |
| `scope` | `platform.api` |
| `client_id` / `client_secret` | Either as form fields (`client_secret_post`) or as HTTP Basic credentials (`client_secret_basic`) |

---

## Success — `200 application/json`

```json
{
  "access_token": "eyJhbGciOiJSUzI1NiIsImtpZCI6...",
  "expires_in": 3600,
  "token_type": "Bearer",
  "scope": "platform.api"
}
```

**Decoded access token** — claims this feature guarantees (FR-009):

| Claim | Value | Asserted |
|---|---|---|
| `iss` | `Identity:Issuer`, verbatim | Equal to the discovery document's `issuer`, as a string comparison |
| `aud` | `platform-api` | Comes from the API resource owning the granted scope, **not** from a static audience |
| `scope` | `platform.api` | |
| `client_id` | `test-service` | |
| `jti` | A unique identifier | Present and distinct across two successive requests |
| `iat`, `nbf`, `exp` | `exp - iat` equals the configured lifetime | Within one second, to tolerate the clock reading between issuance and assertion |
| `sub` | **absent** | There is no user. A `sub` claim here would be a defect, and the test asserts its absence — client credentials is not a user flow and a token that pretends otherwise misleads every consumer downstream. |

Header: `alg` is `RS256` and `kid` matches a key published in the JWKS.

---

## Refusals

Every refusal returns no token, no partial grant and no internal detail — no stack trace, no store
or query information (FR-012).

| Condition | Status | `error` | Note |
|---|---|---|---|
| Unknown `client_id` | `400` | `invalid_client` | Must be indistinguishable in body and timing-insensitive detail from a wrong secret: a different error would turn the endpoint into a client-id oracle |
| Wrong `client_secret` | `400` | `invalid_client` | As above |
| Missing credentials | `400` | `invalid_client` | |
| Scope the client does not hold | `400` | `invalid_scope` | |
| Scope that does not exist | `400` | `invalid_scope` | |
| Unsupported `grant_type` (e.g. `password`, `authorization_code`) | `400` | `unsupported_grant_type` | Proves no other grant is enabled |
| Missing `grant_type` | `400` | `unsupported_grant_type` | |

### Multiple scopes

A request may name several scopes. The rule is all-or-nothing (FR-011): every named scope the client
holds ⇒ a token for exactly those scopes; **any** named scope the client does not hold ⇒
`invalid_scope` and no token. Partial grants are never issued, because a caller that receives fewer
scopes than it asked for and does not check will fail later, somewhere else, for a reason that no
longer points here.

### Omitted scope

A request with no `scope` parameter is refused with `invalid_scope`. With exactly one scope in
existence, granting it implicitly would be convenient and would teach the wrong default.

---

## Observability of a token request

Each request — success or failure — produces exactly one of each (FR-030, FR-031a):

| Signal | Carries | Never carries |
|---|---|---|
| Log entry (structured) | `client_id`, `grant_type`, outcome, `error` on failure | the secret, the token, any key |
| Trace span | the same, as span attributes | the same prohibitions |
| Counter increment + duration | `client_id`, `grant_type`, outcome | the same prohibitions |

**Cardinality rule**: an unsubmitted or unrecognised `client_id` is recorded in *metric dimensions*
as the single value `unknown`. Logs and spans may record the submitted value — they are not
pre-aggregated and do not create a series per value. Without this, anyone who can reach the token
endpoint can create unbounded metric series by guessing client names.
