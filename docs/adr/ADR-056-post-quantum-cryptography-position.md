# ADR-056: Post-Quantum Cryptography Position

## Status

Accepted. Describes the current posture; the TLS item under Decision is the only outstanding action and belongs to deployment configuration rather than application code.

## Context

Post-quantum cryptography (PQC) matters because Shor's algorithm breaks the classical *asymmetric* primitives (RSA, ECDSA, ECDH/X25519) once cryptographically relevant quantum computers exist, and because intercepted traffic can be stored now and decrypted later ("harvest now, decrypt later"). Symmetric primitives only suffer a quadratic speedup from Grover's algorithm, which a 256-bit key absorbs.

The application's actual cryptographic inventory is small and already symmetric-heavy:

| Use | Algorithm | PQC exposure |
|---|---|---|
| TOTP secrets at rest | AES-256-GCM via `AesSecretProtector` | Safe — Grover reduces AES-256 to ~128-bit effective security |
| JWT signing | HMAC-SHA256 (`SymmetricSecurityKey`) | Safe |
| Password storage | PBKDF2 (`Pbkdf2PasswordHasher`) | Safe |
| Refresh/login tokens at rest | SHA-256 hashes | Safe |
| Recovery codes | HMAC-SHA256 | Safe |
| Transport | HTTPS/TLS with classical ECDHE/X25519 key exchange | **Exposed** — vulnerable to harvest-now-decrypt-later |

.NET ships `System.Security.Cryptography.MLKem` (FIPS 203), `MLDsa` (FIPS 204) and `SlhDsa` (FIPS 205), so post-quantum algorithms are technically available to application code. However, the application performs no asymmetric operations of its own — no certificate signing, no public-key encryption, no key exchange between parties — so there is no call site where an ML-DSA or ML-KEM replacement would apply. ML-KEM in particular is a key-encapsulation mechanism for two-party key establishment; for single-party at-rest encryption, symmetric AES is the correct primitive.

## Decision

1. **At-rest and signing cryptography stays as is.** AES-256-GCM, HMAC-SHA256, PBKDF2 and SHA-256 are already quantum-resistant at their current sizes. No `MLKem`/`MLDsa`/`SlhDsa` types are introduced; there is no asymmetric primitive to replace.
2. **The TLS layer is the designated PQC upgrade path.** Hybrid key exchange (X25519 + ML-KEM-768) is negotiated at the platform level — Schannel on Windows 11 24H2+ / Windows Server 2025, or OpenSSL 3.5+ on Linux — and Kestrel inherits it without code changes. Deployments that want harvest-now-decrypt-later protection should host on a PQ-capable OS or terminate TLS at a reverse proxy offering hybrid key exchange.
3. **Revisit when a real asymmetric use case appears.** If the system later signs documents, issues publicly verifiable tokens (e.g. RS256 JWTs for third parties), or exchanges keys with external systems, that feature's ADR must evaluate ML-DSA/ML-KEM or hybrid classical+PQC schemes at that point.

## Consequences

- No application code changes; no new dependencies, key formats or migrations.
- Data already stored remains protected; nothing needs re-encryption for PQC reasons.
- TLS protection depends on deployment choices (OS version, reverse proxy) and is outside CI verification — an ops checklist item rather than a test.
- The position is cheap to reverse: `ISecretProtector` already versions its output (`v1.` prefix), so a future hybrid encryption scheme can be introduced as `v2.` without breaking existing ciphertexts.
