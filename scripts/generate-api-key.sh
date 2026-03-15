#!/bin/bash
# ============================================================================
# generate-api-key.sh
# Generates a cryptographically random API key suitable for use as a
# Swagger API key or any other shared secret.
#
# Usage:
#   ./scripts/generate-api-key.sh          # default: 32 bytes (43 chars)
#   ./scripts/generate-api-key.sh 48       # custom: 48 bytes (64 chars)
# ============================================================================

BYTES="${1:-32}"
openssl rand -base64 "$BYTES" | tr -d '=\n'
echo
