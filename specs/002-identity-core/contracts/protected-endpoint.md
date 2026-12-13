# Contract: Protected endpoint on the platform API

**Feature**: 002-identity-core | Covers FR-014, FR-014a, FR-015, FR-040 | Provider: `Stepwise.Platform.Api`

This is the token *consumer* side of the feature, and the part that proves the gateway's output is
usable by something that was not written to know about it. Its configuration is deliberately
minimal: an authority and an audience. If it needed anything gateway-specific, the gateway would not
be standards-compliant.

## `GET /whoami`

**Requires**: `Authorization: Bearer <access token>` with scope `platform.api`.

### Success — `200 application/json`

```json
{ "clientId": "test-service", "scope": "platform.api" }
```

The response echoes what the token asserted. It is the smallest endpoint that proves the token was
not merely accepted but *read* — a bare `204` would pass the same test while telling the learner
nothing about why a token has claims.

### Refusals

| Condition | Status | `WWW-Authenticate` detail |
|---|---|---|
| No `Authorization` header | `401` | `Bearer` |
| Expired token | `401` | `error="invalid_token"`, `error_description` mentions expiry |
| Tampered payload or signature | `401` | `error="invalid_token"` |
| Signed by an unknown key | `401` | `error="invalid_token"` |
| `aud` is a different resource | `401` | `error="invalid_token"` |
| `iss` does not match the authority | `401` | `error="invalid_token"` |
| Valid token without scope `platform.api` | `403` | — |

No refusal returns any part of the protected payload. The `401`/`403` split is the standard one and
worth the chapter naming: *who are you* versus *you may not*.

---

## Configuration

| Setting | Value | Note |
|---|---|---|
| Authority | The gateway's issuer address | The API discovers the token endpoint, JWKS and issuer from it |
| Audience | `platform-api` | Matches the API resource name; this is what makes a wrong-audience token fail |
| Clock skew tolerance | 2 minutes (FR-015) | Set **explicitly**, not left at the handler's default |
| Require HTTPS metadata | True outside Development | False locally so a learner needs no certificate ceremony |

**On clock skew**: the framework default is five minutes, which silently extends every token's life
by that much — a one-hour token is really a sixty-five-minute token, and the expiry test either
sleeps for five minutes or quietly passes for the wrong reason. Two minutes is set deliberately,
stated in the chapter, and is what makes the expired-token test fast and honest.

**On startup independence** (FR-014a): the platform API must start and serve its health endpoints
when the gateway is unreachable. The JWKS is fetched lazily on first validation and retried, not
demanded at startup — otherwise the two deployables cannot be started in either order, and a learner
who starts them in the "wrong" one meets a crash loop instead of a lesson.

---

## What is deliberately absent

No other endpoint, no database, no persistence, no domain logic. The platform API gains exactly one
protected endpoint in this feature. Phase 6 gives it modules and data; adding anything here would
spend Phase 1's teaching budget on a service nobody has explained yet.
