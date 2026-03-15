#!/bin/bash
# ============================================================================
# set-local-secrets.sh
# Populates .NET User Secrets for local development of gc-dataexchange-api.
#
# These are the same values that live in Azure Key Vault for staging/production.
# User Secrets are stored at:
#   ~/.microsoft/usersecrets/43a4d008-90af-417d-8431-fff359439e54/secrets.json
#
# Usage:
#   ./scripts/set-local-secrets.sh              # interactive — prompts for each value
#   ./scripts/set-local-secrets.sh --defaults   # non-interactive — uses defaults below
# to list local secrets:  dotnet user-secrets list --project src/gc-dataexchange-api
# ============================================================================

PROJECT_DIR="$(cd "$(dirname "$0")/../src/gc-dataexchange-api" && pwd)"

# ---------- defaults (edit these to match your local/dev environment) ----------
# ---------- REMOVE values (not keys) before checking in to repo! ----------
DEFAULT_MRA_DB=""
DEFAULT_MRA_DB_READONLY=""
DEFAULT_AZURE_MONITOR=""
DEFAULT_JWT_AUTHORITY=""
DEFAULT_JWT_AUDIENCE=""
DEFAULT_AZUREMONITOR_APPID=""
DEFAULT_AZUREMONITOR_APIKEY=""
DEFAULT_SWAGGER_APIKEY=""
DEFAULT_AUTHDIAGNOSTICS_SECRET=""

# ---------- helpers ----------

prompt_or_default() {
  local label="$1"
  local default_val="$2"
  local result

  if [[ "$MODE" == "--defaults" ]]; then
    echo "$default_val"
    return
  fi

  echo "" >&2
  echo "  $label" >&2
  if [[ -n "$default_val" ]]; then
    echo "  [Enter to keep current default]" >&2
  else
    echo "  [Enter to skip — keeps existing secret]" >&2
  fi
  read -r -p "  > " result
  echo "${result:-$default_val}"
}

set_secret() {
  local key="$1"
  local value="$2"
  if [[ -z "$value" ]]; then
    echo "  Skipped: $key (no value — existing secret preserved)"
    return
  fi
  dotnet user-secrets set "$key" "$value" --project "$PROJECT_DIR" > /dev/null
  echo "  Set: $key"
}

# ---------- main ----------

MODE="${1:-}"

echo "========================================"
echo " gc-dataexchange-api — Local User Secrets Setup"
echo "========================================"

# Initialise user-secrets if not already done
dotnet user-secrets init --project "$PROJECT_DIR" 2>/dev/null

MRA_DB=$(prompt_or_default "ConnectionStrings:MraDb (SQL connection string — west write)" "$DEFAULT_MRA_DB")
MRA_DB_READONLY=$(prompt_or_default "ConnectionStrings:MraDbReadOnly (SQL connection string — east read replica)" "$DEFAULT_MRA_DB_READONLY")
AZURE_MONITOR=$(prompt_or_default "AzureMonitor:ConnectionString" "$DEFAULT_AZURE_MONITOR")
JWT_AUTHORITY=$(prompt_or_default "Jwt:Authority (gc-auth-svc base URL)" "$DEFAULT_JWT_AUTHORITY")
JWT_AUDIENCE=$(prompt_or_default "Jwt:Audience (expected audience claim)" "$DEFAULT_JWT_AUDIENCE")
AZUREMONITOR_APPID=$(prompt_or_default "AzureMonitor:AppId (Application Insights App ID)" "$DEFAULT_AZUREMONITOR_APPID")
AZUREMONITOR_APIKEY=$(prompt_or_default "AzureMonitor:ApiKey (Application Insights API Key)" "$DEFAULT_AZUREMONITOR_APIKEY")
SWAGGER_APIKEY=$(prompt_or_default "Swagger:ApiKey (API key for remote Swagger access)" "$DEFAULT_SWAGGER_APIKEY")
AUTHDIAGNOSTICS_SECRET=$(prompt_or_default "AuthDiagnostics:Secret (X-Debug-Auth header secret)" "$DEFAULT_AUTHDIAGNOSTICS_SECRET")

echo ""
echo "Setting secrets..."

set_secret "ConnectionStrings:MraDb" "$MRA_DB"
set_secret "ConnectionStrings:MraDbReadOnly" "$MRA_DB_READONLY"
set_secret "AzureMonitor:ConnectionString" "$AZURE_MONITOR"
set_secret "Jwt:Authority" "$JWT_AUTHORITY"
set_secret "Jwt:Audience" "$JWT_AUDIENCE"
set_secret "AzureMonitor:AppId" "$AZUREMONITOR_APPID"
set_secret "AzureMonitor:ApiKey" "$AZUREMONITOR_APIKEY"
set_secret "Swagger:ApiKey" "$SWAGGER_APIKEY"
set_secret "AuthDiagnostics:Secret" "$AUTHDIAGNOSTICS_SECRET"

echo ""
echo "========================================"
echo " Done. Secrets stored for UserSecretsId:"
echo " 43a4d008-90af-417d-8431-fff359439e54"
echo ""
echo " Verify with:"
echo "   dotnet user-secrets list --project $PROJECT_DIR"
echo "========================================"
